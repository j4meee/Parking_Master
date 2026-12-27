using TMPro;
using UnityEngine;
using UnityEngine.UIElements;

// UIManager still owns the game state. Render Khmer above its existing labels
// so that parking checks, button events and numeric counters stay unchanged.
[DefaultExecutionOrder(150)]
[DisallowMultipleComponent]
public sealed class GameplayLanguage : MonoBehaviour
{
    [SerializeField] private PanelSettings panel;
    [SerializeField] private UnityEngine.TextCore.Text.FontAsset khmerFont;
    [SerializeField] private TextAsset translations;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject resultPanel;

    private LanguageManager manager;
    private UIDocument document;
    private readonly Vector3[] corners = new Vector3[4];
    private readonly System.Collections.Generic.List<Row> rows = new();

    private class Row
    {
        public TMP_Text source;
        public Label label;
        public readonly KhmerTextFit fit = new KhmerTextFit();
        public string previous;
        public bool onPause, onResult, replaced;
    }

    private void OnEnable()
    {
        if (!panel || !khmerFont || !translations || !pausePanel || !resultPanel)
        {
            Debug.LogError("GameplayLanguage is missing an asset or panel.", this);
            return;
        }
        manager = LanguageManager.ForGameplay(translations);
        manager.OnLanguageChanged += Refresh;
        Refresh();
    }

    private void Refresh()
    {
        ClearLabels();
        if (manager.CurrentLanguage != LanguageManager.Language.Khmer) return;

        var host = new GameObject("Khmer HUD");
        host.SetActive(false);
        host.transform.SetParent(transform, false);
        document = host.AddComponent<UIDocument>();
        document.panelSettings = panel;
        host.SetActive(true);
        var root = document.rootVisualElement;
        root.pickingMode = PickingMode.Ignore;


        foreach (var source in GetComponentsInChildren<TMP_Text>(true))
        {
            if (!source.enabled) continue;
            switch (source.name)
            {
                case "TimerText": case "LivesCountText": case "GearValueText":
                case "SpeedValueText": case "PercentText": continue;
            }
            var label = new Label { pickingMode = PickingMode.Ignore, enableRichText = false };
            label.style.unityFontDefinition = FontDefinition.FromSDFFont(khmerFont);
            label.style.unityTextGenerator = TextGeneratorType.Advanced;
            label.style.position = Position.Absolute;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.unityTextAlign = source.horizontalAlignment == HorizontalAlignmentOptions.Left
                ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            root.Add(label);
            rows.Add(new Row {
                source = source, label = label,
                onPause = source.transform.IsChildOf(pausePanel.transform),
                onResult = source.transform.IsChildOf(resultPanel.transform)
            });
        }
    }

    private void LateUpdate()
    {
        if (!document || document.rootVisualElement?.panel == null) return;
        var target = document.rootVisualElement.panel;
        bool paused = pausePanel.activeInHierarchy;
        bool finished = resultPanel.activeInHierarchy;
        foreach (var row in rows)
        {
            var source = row.source;
            if (!source) continue;
            if (source.text != row.previous)
            {
                row.previous = source.text;
                string value = manager.KhmerForHud(source.text);
                row.replaced = !string.IsNullOrEmpty(value);
                source.enabled = !row.replaced;
                row.label.text = value ?? "";
            }

            // The overlay is above the Canvas. Do not draw the driving HUD over a dialog.
            bool visible = row.replaced && source.gameObject.activeInHierarchy &&
                (finished ? row.onResult : paused ? row.onPause : !row.onPause && !row.onResult);
            var style = row.label.style;
            style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible) continue;

            var rect = source.rectTransform;
            rect.GetWorldCorners(corners);
            var a = RuntimePanelUtils.ScreenToPanel(target, new Vector2(corners[1].x, Screen.height - corners[1].y));
            var b = RuntimePanelUtils.ScreenToPanel(target, new Vector2(corners[3].x, Screen.height - corners[3].y));
            float scale = (b.x - a.x) / Mathf.Max(1, rect.rect.width);
            // Match the 1920 x 1080 reference layout. Leave room for stacked marks.
            float size = source.fontSize;
            switch (source.name)
            {
                case "LevelBadgeText": size = 23; a.y -= 2 * scale; b.y -= 2 * scale; break;
                case "LevelSubtitleText": size = 18; a.y += 3 * scale; b.y += 3 * scale; break;
                case "StatusText": size = 22; break;
                case "SpeedUnitText": size = 18; break;
                case "Label": size = 29; break;
                case "ResultTitleText": size = row.label.text.Contains("\n") ? 24 : 38; break;
                case "ResultDetailText": size = 31; break;
                case "ResultTipText": size = 19; break;
            }
            if (source.name == "ResultTipText")
                style.fontSize = size * scale; // Allow the tip to wrap.
            else
                row.fit.SetSize(row.label, size * scale, b.x - a.x);
            style.color = source.color;
            style.left = a.x;
            style.top = a.y;
            style.width = b.x - a.x;
            style.height = b.y - a.y;
        }
    }

    private void ClearLabels()
    {
        foreach (var row in rows)
            if (row.source && row.replaced) row.source.enabled = true;
        rows.Clear();
        if (!document) return;
        document.gameObject.SetActive(false);
        Destroy(document.gameObject);
        document = null;
    }

    private void OnDisable()
    {
        if (manager) manager.OnLanguageChanged -= Refresh;
        ClearLabels();
    }
}
