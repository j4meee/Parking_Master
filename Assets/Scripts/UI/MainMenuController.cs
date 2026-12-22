using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Pure Main Menu UI controller (Hem Eamsocheat — Environment & UI).
/// Handles showing/hiding the Title, Level Select, and How To Play panels and exposes
/// C# events so LevelManager / GameManager controls scene loading.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject titlePanel;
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

    public event Action<int> OnLevelRequested;
    public event Action OnQuitRequested;

    private void Awake()
    {
        WireButton(playButton, SelectLevel1);
        WireButton(selectLevelButton, OpenLevelSelect);
        WireButton(howToPlayButton, OpenHowToPlay);
        WireButton(quitButton, HandleQuitClicked);
        WireButton(level1Button, SelectLevel1);
        WireButton(level2Button, SelectLevel2);
        WireButton(level3Button, SelectLevel3);
        WireButton(levelSelectBackButton, ShowTitlePanel);
        WireButton(howToPlayBackButton, ShowTitlePanel);
    }

    private void Start()
    {
        ShowTitlePanel();
        ClearStatus();
    }

    private void OnDestroy()
    {
        if (playButton != null) playButton.onClick.RemoveListener(SelectLevel1);
        if (selectLevelButton != null) selectLevelButton.onClick.RemoveListener(OpenLevelSelect);
        if (howToPlayButton != null) howToPlayButton.onClick.RemoveListener(OpenHowToPlay);
        if (quitButton != null) quitButton.onClick.RemoveListener(HandleQuitClicked);
        if (level1Button != null) level1Button.onClick.RemoveListener(SelectLevel1);
        if (level2Button != null) level2Button.onClick.RemoveListener(SelectLevel2);
        if (level3Button != null) level3Button.onClick.RemoveListener(SelectLevel3);
        if (levelSelectBackButton != null) levelSelectBackButton.onClick.RemoveListener(ShowTitlePanel);
        if (howToPlayBackButton != null) howToPlayBackButton.onClick.RemoveListener(ShowTitlePanel);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            if ((levelSelectPanel != null && levelSelectPanel.activeSelf) ||
                (howToPlayPanel != null && howToPlayPanel.activeSelf))
            {
                ShowTitlePanel();
            }
        }
    }

    public void SelectLevel1() => RequestLevel(1);
    public void SelectLevel2() => RequestLevel(2);
    public void SelectLevel3() => RequestLevel(3);

    public void ShowTitlePanel()
    {
        if (titlePanel != null) titlePanel.SetActive(true);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        ClearStatus();
        SelectButton(playButton);
    }

    public void OpenLevelSelect()
    {
        if (titlePanel != null) titlePanel.SetActive(false);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(true);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        ClearStatus();
        SelectButton(level1Button != null ? level1Button : levelSelectBackButton);
    }

    public void OpenHowToPlay()
    {
        if (titlePanel != null) titlePanel.SetActive(false);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(true);
        ClearStatus();
        SelectButton(howToPlayBackButton);
    }

    public void ShowStatus(string message)
    {
        if (statusText == null) return;
        statusText.text = message;
        statusText.gameObject.SetActive(!string.IsNullOrEmpty(message));
    }

    public void ClearStatus()
    {
        if (statusText == null) return;
        statusText.text = string.Empty;
        statusText.gameObject.SetActive(false);
    }

    private void RequestLevel(int levelNumber)
    {
        if (OnLevelRequested != null)
        {
            OnLevelRequested.Invoke(levelNumber);
            return;
        }

        ShowStatus($"LEVEL {levelNumber:00} SELECTED");
        Debug.Log($"[MainMenuController] Level {levelNumber} requested (awaiting LevelManager).");
    }

    private void HandleQuitClicked()
    {
        if (OnQuitRequested != null)
        {
            OnQuitRequested.Invoke();
            return;
        }

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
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
        if (button != null)
            button.onClick.AddListener(callback);
    }
}
