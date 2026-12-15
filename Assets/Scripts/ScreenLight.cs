using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Light))]
public class ScreenLight : MonoBehaviour {
    public RenderTexture ScreenDisplay;

    public float MaxIntensity = 8;
    public float RefreshRate = 4;
    public float Smoothing = 12;
    public float Saturation = 1.25f;

    Light screenLight;

    Coroutine refreshColor;

    Color current = Color.black;
    Color target = Color.black;

    void Start() {
        screenLight = GetComponent<Light>();
        screenLight.useColorTemperature = false;

        refreshColor = StartCoroutine(RefreshColor());
    }

    void OnDestroy() {
        if (refreshColor != null)
            StopCoroutine(refreshColor);
    }

    void Update() {
        current = Color.Lerp(current, target, Smoothing * Time.deltaTime);

        screenLight.color = target.maxColorComponent > 0.00001f ? (current / target.maxColorComponent).gamma : Color.black;
        screenLight.intensity = target.maxColorComponent * MaxIntensity;

        screenLight.color = new(screenLight.color.r * 0.95f, screenLight.color.g * 1, screenLight.color.b * 1.05f);

        Color.RGBToHSV(screenLight.color, out float h, out float s, out float v);
        s = Mathf.Clamp01(s * Saturation);
        screenLight.color = Color.HSVToRGB(h, s, v);
    }

    IEnumerator RefreshColor() {
        while (true) {
            if (ScreenDisplay.IsCreated()) {
                ScreenDisplay.GenerateMips();

                AsyncGPUReadbackRequest request = AsyncGPUReadback.Request(ScreenDisplay, ScreenDisplay.mipmapCount - 1);

                while (!request.done)
                    yield return null;

                if (!request.hasError) {
                    var pixels = request.GetData<Color32>();
                    Color sum = Color.clear;

                    foreach (Color pixel in pixels)
                        sum += pixel.linear;

                    target = sum / pixels.Length;
                }
            }

            yield return new WaitForSeconds(1 / RefreshRate);
        }
    }
}
