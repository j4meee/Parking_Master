using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UIElements;

// Keep the existing uGUI buttons, sounds and navigation. Only the Khmer lettering
// uses UI Toolkit's advanced shaping. The menu canvas is Screen Space Overlay.
[RequireComponent(typeof(UIDocument))]
[DefaultExecutionOrder(100)]
public sealed class MenuLanguage : MonoBehaviour
{
    [SerializeField] private MainMenuController menu;
    [SerializeField] private AudioClip click;
    private LanguageManager manager;
    private VisualElement root;
    private Button english, khmer;
    private bool showKhmer;
    private readonly Vector3[] corners = new Vector3[4];
    private readonly List<Row> rows = new List<Row>();

    private class Row
    {
        public TMP_Text source;
        public Label label;
        public int highScoreLevel;
        public readonly KhmerTextFit fit = new KhmerTextFit();
        public RectTransform viewport;
        public VisualElement clip;
    }

    private void OnEnable()
    {
        manager = LanguageManager.Instance;
        root = GetComponent<UIDocument>().rootVisualElement;
        english = root?.Q<Button>("EnglishButton");
        khmer = root?.Q<Button>("KhmerButton");
        if (!manager || !menu || english == null || khmer == null)
        {
            Debug.LogError("Check MainMenu language references.", this);
            return;
        }

        root.pickingMode = PickingMode.Ignore;
        foreach (var source in menu.GetComponentsInChildren<TMP_Text>(true))
        {
            if (!source.enabled) continue;
            int highScoreLevel = menu.GetHighScoreLevel(source);
            string key = highScoreLevel > 0 ? "best_score" : KeyFor(source);
            if (key == null) continue;
            var row = new Row
            {
                source = source,
                highScoreLevel = highScoreLevel,
                label = new Label { pickingMode = PickingMode.Ignore }
            };
            row.label.AddToClassList("khmer");
            row.label.style.position = Position.Absolute;
            row.label.style.color = source.color;
            row.label.style.unityTextAlign = source.name.EndsWith("Body") ? TextAnchor.UpperLeft :
                source.name.EndsWith("Heading") ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            row.label.style.whiteSpace = WhiteSpace.Normal;
            row.label.name = key;
            var scroll = source.GetComponentInParent<UnityEngine.UI.ScrollRect>(true);
            if (scroll && scroll.viewport)
            {
                row.viewport = scroll.viewport;
                row.clip = new VisualElement { pickingMode = PickingMode.Ignore };
                row.clip.style.position = Position.Absolute;
                row.clip.style.overflow = Overflow.Hidden;
                root.Insert(0, row.clip);
                row.clip.Add(row.label);
            }
            else root.Insert(0, row.label);
            rows.Add(row);
        }
        english.clicked += ChooseEnglish;
        khmer.clicked += ChooseKhmer;
        manager.OnLanguageChanged += Refresh;
        menu.LevelSelectOpened += Refresh;
        Refresh();
    }

    private static string KeyFor(TMP_Text text)
    {
        if (text.name == "ControlsBody") return "controls_body";
        if (text.name == "RulesBody") return "rules_body";
        switch (text.text.Trim())
        {
            case "PLAY": return "play";
            case "SELECT LEVEL": return "select_level";
            case "HOW TO PLAY": return "how_to_play";
            case "CREDITS": return "credits";
            case "QUIT": return "quit";
            case "BACK": return "back";
            case "NEXT": return "next";
            case "MENU": return "main_menu";
            case "CONTROLS": return "controls";
            case "PARKING RULES": return "parking_rules";
            case "3D PRECISION PARKING CHALLENGE": return "subtitle";
            case "LEVEL 01": return "level_1";
            case "LEVEL 02": return "level_2";
            case "LEVEL 03": return "level_3";
            case "BEGINNER LOT": return "beginner_lot";
            case "TIGHT ALLEY": return "tight_alley";
            case "THE GAUNTLET": return "gauntlet";
            case "EASY  |  60s": return "easy_60";
            case "MEDIUM  |  45s": return "medium_45";
            case "HARD  |  40s": return "hard_40";
            default: return null;
        }
    }

    private void ChooseEnglish() { UISoundPlayer.Play(click, 0.85f); manager.SetEnglish(); }
    private void ChooseKhmer() { UISoundPlayer.Play(click, 0.85f); manager.SetKhmer(); }

    private void Refresh()
    {
        showKhmer = manager.CurrentLanguage == LanguageManager.Language.Khmer;
        english.EnableInClassList("selected", !showKhmer);
        khmer.EnableInClassList("selected", showKhmer);
        foreach (var row in rows)
        {
            string value = showKhmer ? manager.GetText(row.label.name) : null;
            bool translated = showKhmer && !string.IsNullOrEmpty(value) && value != row.label.name;
            row.source.enabled = !translated;
            row.label.text = translated ? value : "";
            if (translated && row.highScoreLevel > 0)
                row.label.text = $"{value}: {LevelHighScores.Get(row.highScoreLevel):N0}";
            else if (translated && row.source.name.EndsWith("Body"))
                row.label.text = value.Replace("\n\n", "\n");
            row.label.style.display = DisplayStyle.None;
        }
    }

    private Rect PanelRect(RectTransform rect)
    {
        rect.GetWorldCorners(corners);
        var a = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(corners[1].x, Screen.height - corners[1].y));
        var b = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(corners[3].x, Screen.height - corners[3].y));
        return new Rect(a, b - a);
    }

    private static void Place(VisualElement element, Rect bounds)
    {
        element.style.left = bounds.x;
        element.style.top = bounds.y;
        element.style.width = bounds.width;
        element.style.height = bounds.height;
    }

    private void LateUpdate()
    {
        if (!showKhmer || root.panel == null) return;
        foreach (var row in rows)
        {
            bool visible = row.source && row.source.gameObject.activeInHierarchy && !row.source.enabled;
            row.label.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible) continue;
            var rect = row.source.rectTransform;
            Rect bounds = PanelRect(rect);
            if (row.viewport)
            {
                Rect viewport = PanelRect(row.viewport);
                Place(row.clip, viewport);
                bounds.position -= viewport.position;
            }
            float scale = bounds.width / Mathf.Max(1, rect.rect.width);
            float size = row.source.fontSize;
            switch (row.source.name)
            {
                case "Label": size += 5; break;
                case "GameSubtitle": size = 22; break;
                case "LevelTitle": size = 23; break;
                case "Difficulty": size = 20; break;
                case "ControlsHeading": case "RulesHeading": size = 30; break;
            }
            if (row.source.name.EndsWith("Body"))
                row.label.style.fontSize = 23 * scale;
            else
                row.fit.SetSize(row.label, size * scale, bounds.width);
            Place(row.label, bounds);
        }
    }

    private void OnDisable()
    {
        if (english != null) english.clicked -= ChooseEnglish;
        if (khmer != null) khmer.clicked -= ChooseKhmer;
        if (manager) manager.OnLanguageChanged -= Refresh;
        if (menu) menu.LevelSelectOpened -= Refresh;
        foreach (var row in rows)
        {
            if (row.source) row.source.enabled = true;
            (row.clip ?? row.label).RemoveFromHierarchy();
        }
        rows.Clear();
    }
}
