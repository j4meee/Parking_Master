using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Main menu screen controller for Parking Master.
/// Handles Play / Level Select / How To Play / Quit, keeps the cursor visible and the game
/// un-paused, and loads level scenes by configurable name from Build Settings.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [Header("Level Scene Names (configurable for LevelManager / GameManager)")]
    [SerializeField] private string level1SceneName = "Level1";
    [SerializeField] private string level2SceneName = "Level2";
    [SerializeField] private string level3SceneName = "Level3";

    [Header("Panels")]
    [SerializeField] private GameObject levelSelectPanel;
    [SerializeField] private GameObject howToPlayPanel;

    [Header("Title Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button selectLevelButton;
    [SerializeField] private Button howToPlayButton;
    [SerializeField] private Button quitButton;

    [Header("Sub-Panel Buttons")]
    [SerializeField] private Button level1Button;
    [SerializeField] private Button level2Button;
    [SerializeField] private Button level3Button;
    [SerializeField] private Button levelSelectBackButton;
    [SerializeField] private Button howToPlayBackButton;

    [Header("Feedback")]
    [SerializeField] private TMP_Text statusText;

    /// <summary>Raised before loading a level (1..3). Subscribe to take over level loading.</summary>
    public event Action<int> OnLevelRequested;

    public string Level1SceneName
    {
        get => level1SceneName;
        set => level1SceneName = value;
    }

    public string Level2SceneName
    {
        get => level2SceneName;
        set => level2SceneName = value;
    }

    public string Level3SceneName
    {
        get => level3SceneName;
        set => level3SceneName = value;
    }

    public bool IsSubPanelOpen =>
        (levelSelectPanel != null && levelSelectPanel.activeSelf) ||
        (howToPlayPanel != null && howToPlayPanel.activeSelf);

    private int lastOpenedSubPanel; // 0 = none, 1 = level select, 2 = how to play

    private void Awake()
    {
        WireButton(playButton, PlayLevel1);
        WireButton(selectLevelButton, OpenLevelSelect);
        WireButton(howToPlayButton, OpenHowToPlay);
        WireButton(quitButton, QuitGame);
        WireButton(level1Button, PlayLevel1);
        WireButton(level2Button, PlayLevel2);
        WireButton(level3Button, PlayLevel3);
        WireButton(levelSelectBackButton, CloseSubPanels);
        WireButton(howToPlayBackButton, CloseSubPanels);
    }

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        EnsureEventSystem();
        CloseSubPanelsImmediate();
        ClearStatus();
        SelectButton(playButton);
    }

    private void OnDestroy()
    {
        if (playButton != null) playButton.onClick.RemoveListener(PlayLevel1);
        if (selectLevelButton != null) selectLevelButton.onClick.RemoveListener(OpenLevelSelect);
        if (howToPlayButton != null) howToPlayButton.onClick.RemoveListener(OpenHowToPlay);
        if (quitButton != null) quitButton.onClick.RemoveListener(QuitGame);
        if (level1Button != null) level1Button.onClick.RemoveListener(PlayLevel1);
        if (level2Button != null) level2Button.onClick.RemoveListener(PlayLevel2);
        if (level3Button != null) level3Button.onClick.RemoveListener(PlayLevel3);
        if (levelSelectBackButton != null) levelSelectBackButton.onClick.RemoveListener(CloseSubPanels);
        if (howToPlayBackButton != null) howToPlayBackButton.onClick.RemoveListener(CloseSubPanels);
    }

    private void Update()
    {
        // The main menu must always be interactive with a visible cursor.
        if (Cursor.lockState != CursorLockMode.None)
            Cursor.lockState = CursorLockMode.None;
        if (!Cursor.visible)
            Cursor.visible = true;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey != null && keyboard.escapeKey.wasPressedThisFrame && IsSubPanelOpen)
            CloseSubPanels();
    }

    public void PlayLevel1()
    {
        LoadLevel(1, level1SceneName);
    }

    public void PlayLevel2()
    {
        LoadLevel(2, level2SceneName);
    }

    public void PlayLevel3()
    {
        LoadLevel(3, level3SceneName);
    }

    public void PlayLevel(int levelNumber)
    {
        switch (levelNumber)
        {
            case 2:
                PlayLevel2();
                break;
            case 3:
                PlayLevel3();
                break;
            default:
                PlayLevel1();
                break;
        }
    }

    public void OpenLevelSelect()
    {
        SetSubPanel(levelSelectPanel, howToPlayPanel);
        lastOpenedSubPanel = 1;
        ClearStatus();
        SelectButton(level1Button != null ? level1Button : levelSelectBackButton);
    }

    public void OpenHowToPlay()
    {
        SetSubPanel(howToPlayPanel, levelSelectPanel);
        lastOpenedSubPanel = 2;
        ClearStatus();
        SelectButton(howToPlayBackButton);
    }

    public void CloseSubPanels()
    {
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);

        ClearStatus();

        if (lastOpenedSubPanel == 2)
            SelectButton(howToPlayButton);
        else if (lastOpenedSubPanel == 1)
            SelectButton(selectLevelButton);
        else
            SelectButton(playButton);

        lastOpenedSubPanel = 0;
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void LoadLevel(int levelNumber, string sceneName)
    {
        if (OnLevelRequested != null)
        {
            OnLevelRequested.Invoke(levelNumber);
            return;
        }

        if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            ShowStatus($"LEVEL {levelNumber:00} SCENE '{sceneName}' IS NOT IN BUILD SETTINGS YET");
            Debug.LogWarning($"[MainMenuController] Scene '{sceneName}' for level {levelNumber} is not in Build Settings.");
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    private void SetSubPanel(GameObject show, GameObject hide)
    {
        if (hide != null) hide.SetActive(false);
        if (show != null) show.SetActive(true);
    }

    private void CloseSubPanelsImmediate()
    {
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
    }

    private void ShowStatus(string message)
    {
        if (statusText == null)
            return;
        statusText.text = message;
        statusText.gameObject.SetActive(!string.IsNullOrEmpty(message));
    }

    private void ClearStatus()
    {
        if (statusText == null)
            return;
        statusText.text = string.Empty;
        statusText.gameObject.SetActive(false);
    }

    private static void EnsureEventSystem()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
            eventSystem = FindFirstObjectByType<EventSystem>();

        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystem = eventSystemObject.AddComponent<EventSystem>();
            InputSystemUIInputModule module = eventSystemObject.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
            return;
        }

        if (eventSystem.GetComponent<BaseInputModule>() == null)
        {
            InputSystemUIInputModule module = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }
    }

    private static void SelectButton(Button button)
    {
        if (button == null || EventSystem.current == null)
            return;

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    private static void WireButton(Button button, UnityEngine.Events.UnityAction callback)
    {
        if (button == null)
            return;
        button.onClick.AddListener(callback);
    }
}
