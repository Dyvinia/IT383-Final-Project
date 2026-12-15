using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

[RequireComponent(typeof(Camera))]
public class DeskCamera : MonoBehaviour {
    public Transform Screen;

    public float FocusedFov = 40;
    public float RoomFov = 70;

    public float FocusedSensitivity = 0.025f;
    public float RoomSensitivity = 0.05f;

    public float FocusAngle = 15;
    public float RoomAngle = 40;

    public float RightClickZoomAmount = 2;

    [Range(0, 1)] public float EdgeSensitivity = 0.2f;
    [Range(0, 0.5f)] public float EdgeZone = 0.05f;
    [Min(0)] public float ReleaseStretch = 0.15f;

    Camera view;

    MeshCollider screenCollider;
    PanelRenderer screenPanel;
    PanelSettings panelSettings;

    VisualElement? pointer;

    Quaternion neutralRotation;
    Vector2 look;
    Vector2 pointerPosition = new(float.NaN, float.NaN);

    bool pullingFromScreen;
    bool releasedFromScreen;
    float edgeResistance;
    float currentZoom;


    float RoomLookAmount {
        get {
            if (pullingFromScreen)
                return 0f;
            if (releasedFromScreen)
                return 1f;

            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(FocusAngle, RoomAngle, Vector3.Angle(transform.forward, Screen.position - transform.position)));
        }
    }

    void Awake() {
        if (!Screen || !Screen.parent) {
            Console.WriteLine("Screen missing and parent missing");
            return;
        }

        view = GetComponent<Camera>();
        screenCollider = Screen.GetComponent<MeshCollider>();
        screenPanel = Screen.parent.GetComponentInChildren<PanelRenderer>();
    }

    void OnEnable() {
        look = Vector2.zero;
        edgeResistance = 0;
        pullingFromScreen = false;
        releasedFromScreen = false;
        neutralRotation = Quaternion.LookRotation(Screen.position - transform.position);
        transform.rotation = neutralRotation;
        currentZoom = 1;
        view.fieldOfView = FocusedFov;
        CaptureMouse();

        if (screenPanel && screenPanel.panelSettings) {
            panelSettings = screenPanel.panelSettings;
            screenPanel.RegisterUIReloadCallback(GetPointer);
            panelSettings.SetScreenToPanelSpaceFunction(_ => pointerPosition);
        }
    }

    void OnDisable() {
        if (panelSettings)
            panelSettings.SetScreenToPanelSpaceFunction(null);
        if (screenPanel)
            screenPanel.UnregisterUIReloadCallback(GetPointer);
        pointer?.style.display = DisplayStyle.None;
        pointer = null;
        pointerPosition = new(float.NaN, float.NaN);
        ReleaseMouse();
    }

    void Update() {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            ReleaseMouse();
        else if (Application.isFocused && UnityEngine.Cursor.lockState != CursorLockMode.Locked && Mouse.current?.leftButton.wasPressedThisFrame == true)
            CaptureMouse();

        pointerPosition = new(float.NaN, float.NaN);
        if (!Application.isFocused || UnityEngine.Cursor.lockState != CursorLockMode.Locked) {
            pullingFromScreen = false;
            return;
        }

        Vector2 delta = Mouse.current?.delta.ReadValue() ?? Vector2.zero;
        float sensitivity = Mathf.Lerp(FocusedSensitivity, RoomSensitivity, RoomLookAmount) * currentZoom;
        if (pullingFromScreen)
            sensitivity *= Mathf.Lerp(1, EdgeSensitivity, edgeResistance);
        look.x = Mathf.Clamp(look.x + delta.x * sensitivity, -100, 170);
        look.y = Mathf.Clamp(look.y - delta.y * sensitivity, -75, 75);
        transform.rotation = neutralRotation * Quaternion.Euler(look.y, look.x, 0f);

        UpdateScreenPointer();
        float targetFov = Mathf.Lerp(FocusedFov, RoomFov, RoomLookAmount);
        float targetZoom = Mouse.current?.rightButton.isPressed == true ? 1 / RightClickZoomAmount : 1;
        float blend = 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime);
        currentZoom = Mathf.Lerp(currentZoom, targetZoom, blend);
        view.fieldOfView = Mathf.Lerp(view.fieldOfView, targetFov * targetZoom, blend);
    }

    private void UpdateScreenPointer() {
        if (!screenCollider || !panelSettings || !panelSettings.targetTexture)
            return;

        Ray ray = view.ViewportPointToRay(new Vector3(0.5f, 0.5f));
        Vector2 uv;
        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == screenCollider) {
            uv = hit.textureCoord;
            pullingFromScreen = true;
            releasedFromScreen = false;
            float edgeDistance = Mathf.Min(Mathf.Min(uv.x, 1 - uv.x), Mathf.Min(uv.y, 1 - uv.y));
            edgeResistance = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(0, EdgeZone, edgeDistance));
        }
        else if (pullingFromScreen && TryStretchAtEdge(ray, out uv)) {
            edgeResistance = 1;
            uv.x = Mathf.Clamp01(uv.x);
            uv.y = Mathf.Clamp01(uv.y);
        }
        else {
            releasedFromScreen |= pullingFromScreen;
            pullingFromScreen = false;
            return;
        }

        RenderTexture texture = panelSettings.targetTexture;
        pointerPosition = new Vector2(Mathf.Min(uv.x * texture.width, texture.width - 1),
            Mathf.Min((1f - uv.y) * texture.height, texture.height - 1));
    }

    private bool TryStretchAtEdge(Ray ray, out Vector2 uv) {
        uv = default;
        Plane screenPlane = new(Screen.forward, Screen.position);
        if (!screenPlane.Raycast(ray, out float distance))
            return false;

        Vector3 local = Screen.InverseTransformPoint(ray.GetPoint(distance));
        uv = new Vector2(local.x + 0.5f, local.y + 0.5f);
        Vector2 overshoot = uv - new Vector2(Mathf.Clamp01(uv.x), Mathf.Clamp01(uv.y));
        return overshoot != Vector2.zero && overshoot.magnitude < ReleaseStretch;
    }

    void LateUpdate() {
        if (pointer is null)
            return;

        bool onScreen = !float.IsNaN(pointerPosition.x);
        pointer.style.display = onScreen ? DisplayStyle.Flex : DisplayStyle.None;
        if (onScreen) {
            Vector2 localPosition = pointer.parent.WorldToLocal(pointerPosition);
            pointer.style.left = Mathf.Floor(localPosition.x);
            pointer.style.top = Mathf.Floor(localPosition.y);
        }
    }

    void OnGUI() {
        if (Event.current.type != EventType.Repaint || !float.IsNaN(pointerPosition.x) || !Application.isFocused || UnityEngine.Cursor.lockState != CursorLockMode.Locked)
            return;

        GUI.DrawTexture(new Rect(UnityEngine.Screen.width * 0.5f - 2, UnityEngine.Screen.height * 0.5f - 2, 4, 4), Texture2D.whiteTexture);
    }

    void GetPointer(PanelRenderer panel, VisualElement root, int version) {
        pointer = root.Q<Image>("monitor-pointer");
    }

    static void CaptureMouse() {
        UnityEngine.Cursor.lockState = CursorLockMode.Locked;
        UnityEngine.Cursor.visible = false;
    }

    static void ReleaseMouse() {
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;
    }
}
