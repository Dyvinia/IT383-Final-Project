using System;
using UnityEngine;

public class ModProject : MonoBehaviour {
    public enum Stage {
        Desktop,
        Editing,
        Debugging,
        Fixed,
        Failed,
        Ready,
        Published
    }

    public const int PassCount = 2;
    const int MaxBugs = 7;

    public float FirstPassHeatPerSecond = 0.047f;
    public float SecondPassHeatPerSecond = 0.059f;
    public float CoolingPerSecond = 0.42f;
    public float CoolingPerBug = 0.15f;

    public int SprayDuration = 2;
    public float SpraySlowdown = 0.75f;

    public Light TowerGlow;
    public Light WallGlow;

    public event Action? StageChanged;

    public Stage CurrentStage { get; private set; }
    public string ProjectName { get; private set; } = "";
    public int Pass { get; private set; }
    public int BugsInPass => Pass == 1 ? 5 : MaxBugs;
    public int BugsRemaining { get; private set; }
    public float Heat { get; private set; }

    public bool SprayUsed => sprayedAt.HasValue;
    public int SpraySecondsLeft => sprayedAt is float start ? Mathf.Max(0, Mathf.CeilToInt(start + SprayDuration - Time.time)) : 0;
    public float BugTime => sprayedAt is float start ? Time.time - Mathf.Min(Time.time - start, SprayDuration) * SpraySlowdown : Time.time;

    readonly bool[] fixedBugs = new bool[MaxBugs];
    float? sprayedAt;
    float towerIntensity;
    float wallIntensity;

    float HeatPerSecond => Pass == 1 ? FirstPassHeatPerSecond : SecondPassHeatPerSecond;

    void Awake() {
        towerIntensity = TowerGlow.N?.intensity ?? 0f;
        wallIntensity = WallGlow.N?.intensity ?? 0f;
    }

    void Update() {
        if (CurrentStage == Stage.Debugging && BugsRemaining > 0) {
            Heat = Mathf.Min(1f, Heat + HeatPerSecond * Time.deltaTime);
            if (Heat >= 1f)
                SetStage(Stage.Failed);
        }
        else
            Heat = Mathf.MoveTowards(Heat, 0f, CoolingPerSecond * Time.deltaTime);

        float pulse = Mathf.SmoothStep(0.02f, 1f, Heat) * Mathf.Lerp(0.3f, 1.25f, Mathf.PerlinNoise(Time.time * 14f, 0.36f));

        void UpdateGlow(Light glow, float intensity) {
            if (!glow)
                return;

            glow.enabled = Heat > 0.01f;
            glow.intensity = intensity * pulse;
        }

        UpdateGlow(TowerGlow, towerIntensity);
        UpdateGlow(WallGlow, wallIntensity);
    }

    public void CreateProject(string name) {
        if (CurrentStage != Stage.Desktop || string.IsNullOrWhiteSpace(name))
            return;

        ProjectName = name.Trim();
        SetStage(Stage.Editing);
    }

    public void Compile() {
        if (CurrentStage is not (Stage.Editing or Stage.Fixed))
            return;
        if (Pass == PassCount) {
            SetStage(Stage.Ready);
            return;
        }

        Pass++;
        Array.Clear(fixedBugs);
        BugsRemaining = BugsInPass;
        Heat = 0.14f;
        SetStage(Stage.Debugging);
    }

    public void SprayBugs() => sprayedAt ??= Time.time;

    public bool IsBugFixed(int bug) => fixedBugs[bug];

    public void FixBug(int bug) {
        if (CurrentStage != Stage.Debugging || bug < 0 || bug >= BugsInPass || fixedBugs[bug])
            return;

        fixedBugs[bug] = true;
        BugsRemaining--;
        Heat = Mathf.Max(0f, Heat - CoolingPerBug);
    }

    public void FinishDebugging() {
        if (CurrentStage == Stage.Debugging && BugsRemaining == 0)
            SetStage(Stage.Fixed);
    }

    public void Publish() {
        if (CurrentStage == Stage.Ready)
            SetStage(Stage.Published);
    }

    public void StartOver() {
        if (CurrentStage != Stage.Failed)
            return;

        ProjectName = "";
        Pass = 0;
        sprayedAt = null;
        BugsRemaining = 0;
        Heat = 0f;
        Array.Clear(fixedBugs);
        SetStage(Stage.Desktop);
    }

    void OnDisable() {
        TowerGlow.N?.enabled = false;
        WallGlow.N?.enabled = false;
    }

    void SetStage(Stage stage) {
        CurrentStage = stage;
        StageChanged?.Invoke();
    }
}
