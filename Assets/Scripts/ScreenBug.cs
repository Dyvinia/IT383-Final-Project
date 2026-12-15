using System;
using UnityEngine;
using UnityEngine.UIElements;

public class ScreenBug : VisualElement {
    const int Size = 14;
    const float FadeDuration = 2.4f;

    readonly int index;
    readonly float speed;

    float hitTime = -1;

    public ScreenBug(int i, int pass, Action<int> clicked) {
        index = i;
        speed = 0.9f + i * 0.11f + pass * 0.35f;

        name = $"bug-{i + 1}";
        style.position = Position.Absolute;
        style.width = Size;
        style.height = Size;
        AddToClassList("screen-bug");

        RegisterCallback<PointerDownEvent>(e => {
            if (e.button != 0 || hitTime >= 0)
                return;

            e.StopPropagation();
            hitTime = Time.time;
            pickingMode = PickingMode.Ignore;
            style.rotate = new Rotate(new Angle(0));
            RemoveFromClassList("bug-step");
            AddToClassList("bug-splat");
            clicked(index);
        });
    }

    public bool UpdateBug(float bugTime, Vector2 area) {
        if (hitTime >= 0) {
            float age = Time.time - hitTime;
            style.opacity = 1f - Mathf.InverseLerp(0.35f, FadeDuration, age);
            return age < FadeDuration;
        }
        if (area.x <= Size || area.y <= Size)
            return true;

        float phase = bugTime * speed + index * 2.4f;
        style.left = Mathf.Round((0.5f + 0.45f * Mathf.Sin(phase)) * (area.x - Size));
        style.top = Mathf.Round((0.5f + 0.42f * Mathf.Sin(phase * 1.37f + index)) * (area.y - Size));
        style.rotate = new Rotate(new Angle(Mathf.Cos(phase) >= 0 ? 90 : -90));
        EnableInClassList("bug-step", Mathf.FloorToInt(bugTime * 12) % 2 != 0);
        return true;
    }
}
