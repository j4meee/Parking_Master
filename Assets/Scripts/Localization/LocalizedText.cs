using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public class LocalizedText : MonoBehaviour
{
    [SerializeField] private string translationKey = "play";
    private LanguageManager manager;
    private Label englishLabel;
    private Label khmerLabel;

    private void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        englishLabel = root?.Q<Label>("EnglishLabel");
        khmerLabel = root?.Q<Label>("KhmerLabel");
        manager = LanguageManager.Instance;
        if (manager == null || englishLabel == null || khmerLabel == null)
        {
            Debug.LogError("Check LanguageManager and the two labels in LocalizedTest.uxml.", this);
            return;
        }
        manager.OnLanguageChanged += UpdateText;
        UpdateText();
    }

    private void OnDisable()
    {
        if (manager != null)
            manager.OnLanguageChanged -= UpdateText;
    }

    private void UpdateText()
    {
        bool khmer = manager.CurrentLanguage == LanguageManager.Language.Khmer;
        englishLabel.style.display = khmer ? DisplayStyle.None : DisplayStyle.Flex;
        khmerLabel.style.display = khmer ? DisplayStyle.Flex : DisplayStyle.None;
        Label activeLabel = khmer ? khmerLabel : englishLabel;
        activeLabel.text = manager.GetText(translationKey);
    }

    [ContextMenu("Refresh Translation")]
    private void RefreshTranslation()
    {
        if (Application.isPlaying && isActiveAndEnabled && manager != null &&
            englishLabel != null && khmerLabel != null)
            UpdateText();
    }
}
