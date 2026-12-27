using UnityEngine;
using UnityEngine.UIElements;

// One instance per label. Measure only after UI Toolkit has resolved the new font size.
internal sealed class KhmerTextFit
{
    private string previous;
    private float requested, available, applied;
    private bool pending;

    public void SetSize(Label label, float target, float width)
    {
        if (width <= 0 || target <= 0) return;
        if (previous != label.text || Mathf.Abs(width - available) > 0.5f ||
            Mathf.Abs(target - requested) > 0.1f)
        {
            previous = label.text;
            requested = target;
            available = width;
            applied = target;
            pending = true;
            label.style.fontSize = applied;
            return;
        }

        if (!pending || label.panel == null ||
            Mathf.Abs(label.resolvedStyle.fontSize - applied) > 0.1f) return;

        var size = label.MeasureTextSize(label.text, 0, VisualElement.MeasureMode.Undefined,
            0, VisualElement.MeasureMode.Undefined);
        if (!(size.x > 0)) return;
        pending = false;
        if (size.x > available - 4)
        {
            applied = Mathf.Max(1f, applied * (available - 4) / size.x);
            label.style.fontSize = applied;
        }
    }
}
