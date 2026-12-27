using System;
using UnityEngine;

public class LanguageManager : MonoBehaviour
{
    public static LanguageManager Instance { get; private set; }

    public enum Language
    {
        English,
        Khmer
    }

    public Language CurrentLanguage { get; private set; }

    public event Action OnLanguageChanged;

    private const string LanguageKey = "SelectedLanguage";

    [Header("Translation Data")]
    [SerializeField] private TextAsset translationFile;

    private TranslationDatabase database;

    [Serializable]
    public class Translation
    {
        public string key;
        public string english;
        public string khmer;
    }

    [Serializable]
    public class TranslationDatabase
    {
        public Translation[] translations;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadTranslations();
        LoadLanguage();
    }

    private void LoadTranslations()
    {
        if (translationFile == null)
        {
            Debug.LogError("Translation file is missing!");
            return;
        }

        database = JsonUtility.FromJson<TranslationDatabase>(
            translationFile.text
        );

        if (database == null || database.translations == null)
        {
            Debug.LogError("Invalid translation data!");
            return;
        }

        Debug.Log("Translations loaded: " +
                  database.translations.Length);
    }

    public string GetText(string key)
    {
        if (database == null || database.translations == null)
        {
            return key;
        }

        foreach (Translation item in database.translations)
        {
            if (item.key == key)
            {
                if (CurrentLanguage == Language.Khmer)
                {
                    return item.khmer;
                }

                return item.english;
            }
        }

        Debug.LogWarning("Translation not found: " + key);
        return key;
    }

    // Entering a level directly in the Editor skips the main menu.
    public static LanguageManager ForGameplay(TextAsset file)
    {
        if (Instance != null) return Instance;
        var host = new GameObject("LanguageManager");
        host.SetActive(false);
        var manager = host.AddComponent<LanguageManager>();
        manager.translationFile = file;
        host.SetActive(true);
        return manager;
    }

    // Match the actual HUD messages, keeping the formatted score intact.
    public string KhmerForHud(string message)
    {
        if (string.IsNullOrEmpty(message) || database?.translations == null) return null;
        if (message.StartsWith("SCORE ", StringComparison.Ordinal))
            return GetText("score") + message.Substring(5);
        foreach (var entry in database.translations)
            if (entry.english == message) return entry.khmer;
        return null;
    }


    private void LoadLanguage()
    {
        int savedLanguage = PlayerPrefs.GetInt(LanguageKey, 0);

        CurrentLanguage = savedLanguage == 1
            ? Language.Khmer
            : Language.English;

        Debug.Log("Loaded language: " + CurrentLanguage);
    }

    public void SetLanguage(Language language)
    {
        CurrentLanguage = language;

        PlayerPrefs.SetInt(LanguageKey, (int)language);
        PlayerPrefs.Save();

        OnLanguageChanged?.Invoke();

        Debug.Log("Language changed to: " + CurrentLanguage);
    }

    [ContextMenu("Switch to English")]
    public void SetEnglish()
    {
        SetLanguage(Language.English);
    }

    [ContextMenu("Switch to Khmer")]
    public void SetKhmer()
    {
        SetLanguage(Language.Khmer);
    }

    [ContextMenu("Test Translation")]
    public void TestTranslation()
    {
        Debug.Log(GetText("play"));
        Debug.Log(GetText("settings"));
        Debug.Log(GetText("quit"));
    }
}