using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

[RequireComponent(typeof(Camera))]
public sealed class CreditsController : MonoBehaviour
{
    [SerializeField] private Transform car;
    [SerializeField] private PanelSettings panel;
    [SerializeField] private TextAsset translations;
    [SerializeField] private UnityEngine.TextCore.Text.FontAsset khmerFont;
    [SerializeField] private AudioClip music;
    private const float Duration = 32f;
    private static readonly Color Gold = new Color32(255, 204, 100, 255);
    private static readonly Color Light = new Color32(207, 224, 240, 255);
    private LanguageManager language;
    private VisualElement root, column, window, roll, line, fade;
    private Button skip;
    private float elapsed;
    private bool leaving;
    private Camera lens;

    public static void Open()
    {
        if (!Application.CanStreamedLevelBeLoaded("Credits"))
        {
            Debug.LogError("Add Credits to the build scene list.");
            return;
        }
        Time.timeScale = 1f;
        SceneManager.LoadScene("Credits");
    }

    private void Start()
    {
        Time.timeScale = 1f;
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;
        language = LanguageManager.ForGameplay(translations);
        lens = GetComponent<Camera>();
        lens.fieldOfView = 40;
        lens.nearClipPlane = 0.1f;
        FrameCar(0);
        var ui = new GameObject("Credits UI");
        ui.SetActive(false);
        ui.transform.SetParent(transform, false);
        var doc = ui.AddComponent<UIDocument>();
        doc.panelSettings = panel;
        ui.SetActive(true);
        root = doc.rootVisualElement;
        BuildRoll();
        if (music)
        {
            var audio = gameObject.AddComponent<AudioSource>();
            audio.clip = music;
            audio.spatialBlend = 0;
            audio.volume = 0.42f;
            audio.Play();
        }
    }

    private void Shape(TextElement text)
    {
        if (language.CurrentLanguage != LanguageManager.Language.Khmer) return;
        text.style.unityFontDefinition = FontDefinition.FromSDFFont(khmerFont);
        text.style.unityTextGenerator = TextGeneratorType.Advanced;
    }

    private Label Add(VisualElement parent, string text, int size, Color color, int gap, bool localized = false)
    {
        var item = new Label(localized ? language.GetText(text) : text);
        if (localized) Shape(item);
        item.style.fontSize = size;
        item.style.color = color;
        item.style.marginTop = gap;
        item.style.whiteSpace = WhiteSpace.Normal;
        item.style.flexShrink = 0;
        item.style.unityTextAlign = TextAnchor.MiddleLeft;
        parent.Add(item);
        return item;
    }

    private void Heading(string key) => Add(roll, key, 26, Gold, 70, true);
    private void Pair(string name, string description)
    {
        Add(roll, name, 36, Color.white, 26);
        Add(roll, description, 27, Light, 5, true);
    }

    private void BuildRoll()
    {
        root.style.backgroundColor = new Color(0.02f, 0.05f, 0.10f, 0.28f);
        column = new VisualElement();
        root.Add(column);
        column.style.width = Length.Percent(48);
        column.style.height = Length.Percent(100);
        column.style.backgroundColor = new Color(0.025f, 0.06f, 0.105f, 0.91f);
        column.style.paddingLeft = Length.Percent(4);
        column.style.paddingRight = Length.Percent(3);
        var title = Add(column, "PARKING MASTER", 42, Color.white, 42);
        title.style.unityFontStyleAndWeight = FontStyle.Bold;
        title.style.letterSpacing = 3;
        Add(column, "credits", 25, Gold, 4, true);
        var track = new VisualElement();
        column.Add(track);
        track.style.height = 4;
        track.style.marginTop = 22;
        track.style.marginBottom = 18;
        track.style.backgroundColor = new Color(1, 1, 1, 0.16f);
        line = new VisualElement();
        track.Add(line);
        line.style.height = 4;
        line.style.width = 0;
        line.style.backgroundColor = Gold;

        window = new VisualElement();
        column.Add(window);
        window.style.flexGrow = 1;
        window.style.overflow = Overflow.Hidden;
        window.style.marginBottom = 42;
        roll = new VisualElement();
        window.Add(roll);
        roll.style.position = Position.Absolute;
        roll.style.left = 0;
        roll.style.right = 0;
        roll.style.top = 0;

        Add(roll, "inspiration", 26, Gold, 10, true);
        Pair("Car Parking Multiplayer", "inspiration_detail");
        Heading("team_heading");
        Pair("Kim Sambath", "role_vehicle");
        Pair("Samnang Rithybot", "role_parking");
        Pair("Hem Eamsocheat", "role_world");
        Pair("Eng Vathana", "role_game");
        Heading("resources_heading");
        Pair("Kenney", "kenney_use");
        Pair("jcomp / Magnific", "art_use");
        Pair("Noto Sans Khmer", "font_use");
        Pair("Unity & TextMesh Pro", "engine_use");
        Pair("After Hours", "music_use");
        Heading("thanks_heading");
        Add(roll, "Cambodia Academy of Digital Technology", 32, Color.white, 22);
        Add(roll, "thanks_detail", 27, Light, 10, true);
        Add(roll, "thank_player", 42, Gold, 95, true);

        skip = new Button(ReturnHome) { text = language.GetText("skip_credits") };
        Shape(skip);
        root.Add(skip);
        var s = skip.style;
        s.position = Position.Absolute;
        s.right = 40;
        s.bottom = 36;
        s.height = 64;
        s.width = 204;
        s.fontSize = 25;
        s.backgroundImage = StyleKeyword.None;
        s.backgroundColor = Gold;
        s.color = (Color)new Color32(24, 36, 52, 255);
        s.borderTopLeftRadius = s.borderTopRightRadius = 12;
        s.borderBottomLeftRadius = s.borderBottomRightRadius = 12;
        skip.RegisterCallback<PointerEnterEvent>(_ => skip.style.backgroundColor = Color.white);
        skip.RegisterCallback<PointerLeaveEvent>(_ => skip.style.backgroundColor = Gold);

        fade = new VisualElement { pickingMode = PickingMode.Ignore };
        root.Add(fade);
        fade.style.position = Position.Absolute;
        fade.style.left = fade.style.top = fade.style.bottom = fade.style.right = 0;
        fade.style.backgroundColor = Color.black;
    }

    private void FrameCar(float t)
    {
        var focus = car.position + Vector3.up * 0.76f;
        float angle = Mathf.Lerp(-32, 32, t) * Mathf.Deg2Rad;
        var offset = new Vector3(-Mathf.Cos(angle), 0, Mathf.Sin(angle));
        transform.position = focus + offset * Mathf.Max(7.7f, 13.6f / lens.aspect)
            + Vector3.up * Mathf.Lerp(2.25f, 1.1f, t);
        transform.LookAt(focus);
        // Shift the car into the uncovered right half of the frame.
        transform.Rotate(0, -Mathf.Atan(0.46f * lens.aspect * Mathf.Tan(20 * Mathf.Deg2Rad)) * Mathf.Rad2Deg, 0);
    }

    private void Update()
    {
        if (leaving) return;
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) { ReturnHome(); return; }
        elapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(elapsed / Duration);
        FrameCar(t);
        line.style.width = Length.Percent(100 * t);
        float height = window.layout.height;
        if (height > 0 && roll.layout.height > 0)
        {
            float distance = Mathf.Max(0, roll.layout.height - height * 0.55f);
            float progress = Mathf.InverseLerp(2.5f, Duration - 3f, elapsed);
            roll.style.top = -distance * progress;
        }
        fade.style.opacity = Mathf.Max(1 - Mathf.Clamp01(elapsed / 0.7f),
            Mathf.InverseLerp(Duration - 1, Duration, elapsed));
        if (elapsed >= Duration) ReturnHome();
    }

    private void ReturnHome()
    {
        if (leaving) return;
        leaving = true;
        Time.timeScale = 1;
        SceneManager.LoadScene("MainMenu");
    }
}
