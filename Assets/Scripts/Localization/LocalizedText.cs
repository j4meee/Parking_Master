using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public class LocalizedText : MonoBehaviour
{
    private LanguageManager manager;
    private List<Label> labels;
    private Button englishButton;
    private Button khmerButton;

    private void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        manager = LanguageManager.Instance;
        if (root == null || manager == null)
        {
            Debug.LogError("Enable the UI Document and LanguageManager first.", this);
            return;
        }

        labels = root.Query<Label>(className: "localized").ToList();
        englishButton = root.Q<Button>("EnglishButton");
        khmerButton = root.Q<Button>("KhmerButton");
        if (labels.Count == 0 || englishButton == null || khmerButton == null)
        {
            Debug.LogError("Check the labels and language buttons in LocalizedTest.uxml.", this);
            return;
        }

        englishButton.clicked += manager.SetEnglish;
        khmerButton.clicked += manager.SetKhmer;
        manager.OnLanguageChanged += UpdateText;
        UpdateText();
    }

    private void UpdateText()
    {
        bool khmer = manager.CurrentLanguage == LanguageManager.Language.Khmer;
        englishButton.EnableInClassList("selected", !khmer);
        khmerButton.EnableInClassList("selected", khmer);

        // Each label's UXML name matches a key in translations.json.
        foreach (Label label in labels)
        {
            label.EnableInClassList("khmer", khmer);
            label.text = manager.GetText(label.name);
        }
    }

    private void OnDisable()
    {
        if (manager == null) return;
        manager.OnLanguageChanged -= UpdateText;
        if (englishButton != null) englishButton.clicked -= manager.SetEnglish;
        if (khmerButton != null) khmerButton.clicked -= manager.SetKhmer;
    }
}
