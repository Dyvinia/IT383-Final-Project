using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(DeskCamera))]
[RequireComponent(typeof(ModProject))]
public class Desktop : MonoBehaviour {
    public VisualTreeAsset DebugWindow;

    PanelRenderer screenPanel;
    VisualElement? desktop;
    ModProject modProject;
    VisualElement currentWindow;
    TemplateContainer? debug;
    string? typedProjectName;

    void Awake() {
        screenPanel = GetComponent<DeskCamera>().Screen.parent.GetComponentInChildren<PanelRenderer>();
        modProject = GetComponent<ModProject>();
    }

    void OnEnable() {
        screenPanel.RegisterUIReloadCallback(SetupDesktop);
        modProject.StageChanged += UpdateWindow;
    }

    void OnDisable() {
        screenPanel.UnregisterUIReloadCallback(SetupDesktop);
        modProject.StageChanged -= UpdateWindow;
        if (desktop?.panel != null)
            desktop.SetEnabled(false);
    }

    void SetupDesktop(PanelRenderer panel, VisualElement root, int version) {
        VisualElement screen = root.Q("desktop");
        VisualElement startMenu = screen.Q("start-menu");
        startMenu.Displayed = false;
        screen.SetEnabled(true);
        if (desktop == screen) {
            UpdateWindow();
            return;
        }

        desktop = screen;
        VisualElement modDeveloper = desktop.Q("mod-developer");
        desktop.Q<Button>("start").clicked += () => {
            startMenu.Displayed = !startMenu.Displayed;
        };

        TextField projectNameInput = modDeveloper.Q<TextField>("project-name");
        startMenu.Q<Button>("open-modding").clicked += () => {
            startMenu.Displayed = false;
            modDeveloper.Displayed = true;
            if (modProject.CurrentStage == ModProject.Stage.Desktop) {
                projectNameInput.schedule.Execute(() => {
                    projectNameInput.Focus();
                    projectNameInput.SelectAll();
                });
            }
        };

        modDeveloper.Q<Button>("window-close").clicked += () => {
            modDeveloper.Displayed = false;
        };

        VisualElement project = modDeveloper.Q("project");
        currentWindow = modDeveloper.Q("new-project");
        string defaultProjectName = projectNameInput.value;
        Button createButton = modDeveloper.Q<Button>("create-project");
        projectNameInput.SetValueWithoutNotify(typedProjectName ?? defaultProjectName);
        createButton.SetEnabled(!string.IsNullOrWhiteSpace(projectNameInput.value));
        projectNameInput.RegisterValueChangedCallback(e => {
            typedProjectName = e.newValue;
            createButton.SetEnabled(!string.IsNullOrWhiteSpace(e.newValue));
        });

        createButton.clicked += () => modProject.CreateProject(projectNameInput.value);
        modDeveloper.Q<Button>("start-over").clicked += () => {
            projectNameInput.value = defaultProjectName;
            modProject.StartOver();
            projectNameInput.schedule.Execute(() => {
                projectNameInput.Focus();
                projectNameInput.SelectAll();
            });
        };

        modDeveloper.Q<Button>("compile-release").clicked += () => modProject.Compile();
        modDeveloper.Q<Button>("publish").clicked += () => modProject.Publish();

        Button compile = project.Q<Button>("compile");
        Label status = project.Q<Label>("project-status");
        debug = DebugWindow.N?.Instantiate();
        VisualElement? bugArea = debug?.Q("bug-area");
        Label? bugCount = debug?.Q<Label>("bug-count");
        if (debug is null || bugArea is null || bugCount is null) {
            debug = null;
            compile.SetEnabled(false);
            status.text = "Debug window unavailable.";
            Debug.LogError("Check Desktop's Debug Window and the bug-area and bug-count elements in Debug.uxml.", this);
            UpdateWindow();
            return;
        }

        compile.clicked += () => modProject.Compile();
        modDeveloper.Q<Button>("scan-again").clicked += () => modProject.Compile();

        Button spray = debug.Q<Button>("bug-spray");
        spray.text = $"Bug spray ({modProject.SprayDuration}s, 1 per run)";
        spray.clicked += () => {
            modProject.SprayBugs();
            spray.Displayed = false;
        };

        Label sprayTimer = debug.Q<Label>("spray-timer");
        int secondsLeft = 0;
        VisualElement heatBar = debug.Q("heat-level");
        bugArea.schedule.Execute(() => {
            if (!isActiveAndEnabled || !modDeveloper.Displayed || modProject.CurrentStage != ModProject.Stage.Debugging)
                return;

            if (secondsLeft != modProject.SpraySecondsLeft) {
                secondsLeft = modProject.SpraySecondsLeft;
                sprayTimer.Displayed = secondsLeft > 0;
                sprayTimer.text = $"Slowed {secondsLeft}s";
            }

            heatBar.style.width = Mathf.Round(modProject.Heat * heatBar.parent.contentRect.width);
            heatBar.EnableInClassList("hot", modProject.Heat >= 0.7f);

            for (int i = bugArea.childCount - 1; i >= 0; i--) {
                if (bugArea[i] is ScreenBug bug && !bug.UpdateBug(modProject.BugTime, bugArea.contentRect.size))
                    bug.RemoveFromHierarchy();
            }

            if (bugArea.childCount == 0)
                modProject.FinishDebugging();
        }).Every(16);

        UpdateWindow();
    }

    void UpdateWindow() {
        if (desktop is null)
            return;

        VisualElement modDeveloper = desktop.Q("mod-developer");
        ModProject.Stage stage = modProject.CurrentStage;
        currentWindow.Displayed = false;
        if (currentWindow == debug)
            debug.RemoveFromHierarchy();

        currentWindow = stage switch {
            ModProject.Stage.Editing => modDeveloper.Q("project"),
            ModProject.Stage.Debugging => debug ?? modDeveloper.Q("project"),
            ModProject.Stage.Fixed => modDeveloper.Q(modProject.Pass < ModProject.PassCount ? "first-pass-clear" : "debug-clear"),
            ModProject.Stage.Failed => modDeveloper.Q("build-failed"),
            ModProject.Stage.Ready => modDeveloper.Q("release-ready"),
            ModProject.Stage.Published => modDeveloper.Q("published"),
            _ => modDeveloper.Q("new-project")
        };
        currentWindow.Displayed = true;

        modDeveloper.EnableInClassList("wide-window", currentWindow == debug);
        modDeveloper.EnableInClassList("failed-window", stage == ModProject.Stage.Failed);
        desktop.Q<Button>("open-modding").text = stage == ModProject.Stage.Published ? "Published mod" : "Mod Developer";
        modDeveloper.Q<Label>("window-title").text = stage switch {
            ModProject.Stage.Failed => "Build failed",
            ModProject.Stage.Published => "Mod Website",
            _ => "Mod Developer"
        };

        if (stage == ModProject.Stage.Editing)
            currentWindow.Q<Label>("mod-name").text = modProject.ProjectName;
        if (stage == ModProject.Stage.Published)
            currentWindow.Q<Label>("listing-name").text = modProject.ProjectName;
        if (stage != ModProject.Stage.Debugging || debug is null)
            return;

        modDeveloper.Add(debug);
        debug.Q<Button>("bug-spray").Displayed = !modProject.SprayUsed;
        debug.Q<Label>("pass-number").text = $"PASS {modProject.Pass}/{ModProject.PassCount}";
        Label bugCount = debug.Q<Label>("bug-count");
        VisualElement bugArea = debug.Q("bug-area");

        void UpdateBugCount(int bugsLeft) => bugCount.text = bugsLeft == 0 ? "All bugs cleared." : $"Click bugs ({bugsLeft} left)";

        UpdateBugCount(modProject.BugsRemaining);
        bugArea.Clear();
        for (int i = 0; i < modProject.BugsInPass; i++) {
            if (modProject.IsBugFixed(i))
                continue;

            bugArea.Add(new ScreenBug(i, modProject.Pass, bugIndex => {
                modProject.FixBug(bugIndex);
                UpdateBugCount(modProject.BugsRemaining);
            }));
        }
    }
}
