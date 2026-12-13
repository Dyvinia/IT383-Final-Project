using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(DeskCamera))]
public class Desktop : MonoBehaviour {
    PanelRenderer screenPanel;
    VisualElement? desktop;

    void Awake() {
        screenPanel = GetComponent<DeskCamera>().Screen.parent.GetComponentInChildren<PanelRenderer>();
    }

    void OnEnable() {
        screenPanel.RegisterUIReloadCallback(SetupDesktop);
    }

    void OnDisable() {
        screenPanel.UnregisterUIReloadCallback(SetupDesktop);
        if (desktop?.panel != null)
            desktop.SetEnabled(false);
    }

    void SetupDesktop(PanelRenderer panel, VisualElement root, int version) {
        VisualElement screen = root.Q("desktop");
        VisualElement startMenu = screen.Q("start-menu");
        startMenu.style.display = DisplayStyle.None;
        screen.SetEnabled(true);
        if (desktop == screen)
            return;

        desktop = screen;
        VisualElement modDeveloper = desktop.Q("mod-developer");
        desktop.Q<Button>("start").clicked += () => {
            startMenu.style.display = startMenu.style.display == DisplayStyle.None ? DisplayStyle.Flex : DisplayStyle.None;
        };

        startMenu.Q<Button>("open-modding").clicked += () => {
            startMenu.style.display = DisplayStyle.None;
            modDeveloper.style.display = DisplayStyle.Flex;
        };

        modDeveloper.Q<Button>("window-close").clicked += () => {
            modDeveloper.style.display = DisplayStyle.None;
        };

        modDeveloper.Q<Button>("create-project").clicked += () => {
            string name = modDeveloper.Q<TextField>("project-name").value.Trim();
            if (name.Length == 0)
                return;

            modDeveloper.Q("new-project").style.display = DisplayStyle.None;
            modDeveloper.Q<Label>("mod-name").text = name;
            modDeveloper.Q("project").style.display = DisplayStyle.Flex;
        };
    }
}
