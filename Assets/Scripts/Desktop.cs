using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(DeskCamera))]
public class Desktop : MonoBehaviour {
    public VisualTreeAsset DebugWindow;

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
        startMenu.Displayed = false;
        screen.SetEnabled(true);
        if (desktop == screen)
            return;

        desktop = screen;
        VisualElement modDeveloper = desktop.Q("mod-developer");
        desktop.Q<Button>("start").clicked += () => {
            startMenu.Displayed = !startMenu.Displayed;
        };

        startMenu.Q<Button>("open-modding").clicked += () => {
            startMenu.Displayed = false;
            modDeveloper.Displayed = true;
        };

        modDeveloper.Q<Button>("window-close").clicked += () => {
            modDeveloper.Displayed = false;
        };

        VisualElement project = modDeveloper.Q("project");
        modDeveloper.Q<Button>("create-project").clicked += () => {
            string name = modDeveloper.Q<TextField>("project-name").value.Trim();
            if (name.Length == 0)
                return;

            modDeveloper.Q("new-project").Displayed = false;
            project.Q<Label>("mod-name").text = name;
            project.Displayed = true;
        };

        Button compile = project.Q<Button>("compile");
        Label status = project.Q<Label>("project-status");
        TemplateContainer? debug = DebugWindow.N?.Instantiate();
        VisualElement? bugArea = debug?.Q("bug-area");
        Label? bugCount = debug?.Q<Label>("bug-count");
        if (debug is null || bugArea is null || bugCount is null) {
            compile.SetEnabled(false);
            status.text = "Debug window unavailable.";
            Debug.LogError("Check Desktop's Debug Window and the bug-area and bug-count elements in Debug.uxml.", this);
            return;
        }

        compile.clicked += () => {
            compile.Displayed = false;
            modDeveloper.AddToClassList("wide-window");
            project.Displayed = false;
            modDeveloper.Add(debug);

            int bugsLeft = 5;
            bugCount.text = $"Click bugs ({bugsLeft} left)";
            for (int i = 0; i < bugsLeft; i++) {
                bugArea.Add(new ScreenBug(i, () => {
                    bugsLeft--;
                    bugCount.text = bugsLeft == 0 ? "All bugs cleared." : $"Click bugs ({bugsLeft} left)";
                }));
            }
        };

        bugArea.schedule.Execute(() => {
            if (!isActiveAndEnabled || bugArea.childCount == 0 || !modDeveloper.Displayed)
                return;

            for (int i = bugArea.childCount - 1; i >= 0; i--) {
                if (bugArea[i] is ScreenBug bug && !bug.UpdateBug(Time.time, bugArea.contentRect.size))
                    bug.RemoveFromHierarchy();
            }

            if (bugArea.childCount == 0) {
                modDeveloper.RemoveFromClassList("wide-window");
                debug.RemoveFromHierarchy();
                status.text = "";
                project.Displayed = true;
            }
        }).Every(16);
    }
}
