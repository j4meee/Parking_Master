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

    [Header("Level High Scores")]
    [SerializeField] private TMP_Text[] levelHighScoreLabels = Array.Empty<TMP_Text>();

    [Header("How To Play Pages")]
    [SerializeField] private GameObject howToPlayControlsPage;
    [SerializeField] private GameObject howToPlayRulesPage;
    [SerializeField] private Button howToPlayMenuButton;
    [SerializeField] private Button howToPlayNextButton;
    [SerializeField] private Button howToPlayRulesMenuButton;
    [SerializeField] private Image howToPlayPage1Dot;
    [SerializeField] private Image howToPlayPage2Dot;

    private static readonly Color ActiveDotColor = new Color(0.55f, 0.82f, 0.96f, 1f);
    private static readonly Color InactiveDotColor = new Color(0.28f, 0.36f, 0.45f, 0.85f);

    [Header("Level Select Horizontal Scroll")]
    [SerializeField] private UnityEngine.UI.ScrollRect levelScrollRect;
    [SerializeField] private Button scrollLeftButton;
    [SerializeField] private Button scrollRightButton;
    [SerializeField, Range(0.1f, 1f)] private float scrollStep = 0.5f;
    [SerializeField, Min(1f)] private float scrollSmoothSpeed = 10f;
    [SerializeField, Min(0.01f)] private float wheelScrollMultiplier = 0.25f;

    [Header("Feedback")]
    [SerializeField] private TMP_Text statusText;

    [Header("UI Audio")]
    [SerializeField] private AudioClip startLevelClip;
    [SerializeField] private AudioClip buttonClickClip;
    [SerializeField] private AudioClip backClip;
    [SerializeField] private AudioClip scrollArrowClip;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.85f;

    public event Action<int> OnLevelRequested;
    public event Action OnQuitRequested;
    internal event Action LevelSelectOpened;

    private bool hasScrollTarget;
    private float targetHorizontalScroll;

    private Button creditsButton;

    private void CreateCreditsButton()
    {
        if (!howToPlayButton || !quitButton || !playButton || !selectLevelButton) return;
        creditsButton = Instantiate(howToPlayButton, howToPlayButton.transform.parent);
        creditsButton.name = "CreditsButton";
        creditsButton.transform.SetSiblingIndex(quitButton.transform.GetSiblingIndex());
        var icon = creditsButton.transform.Find("Icon");
        if (icon) icon.gameObject.SetActive(false);
        var label = creditsButton.GetComponentInChildren<TMP_Text>(true);
        label.text = "CREDITS";
        var offset = label.rectTransform.anchoredPosition;
        label.rectTransform.anchoredPosition = new Vector2(0, offset.y);
        creditsButton.onClick = new Button.ButtonClickedEvent();
        WireButton(creditsButton, OpenCredits);

        // Five equal rows fit between the existing subtitle and artwork credit.
        var buttons = new[] { playButton, selectLevelButton, howToPlayButton, creditsButton, quitButton };
        for (int i = 0; i < buttons.Length; i++)
        {
            var rect = (RectTransform)buttons[i].transform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -166 - 93 * i);
            rect.localScale = new Vector3(0.91f, 0.91f, 1f);
        }
    }

    private void OpenCredits()
    {
        PlaySfx(buttonClickClip, 0.88f);
        CreditsController.Open();
    }

    private void Awake()
    {
        CreateCreditsButton();
        WireButton(playButton, SelectLevel1);
        WireButton(selectLevelButton, OpenLevelSelect);
        WireButton(howToPlayButton, OpenHowToPlay);
        WireButton(quitButton, HandleQuitClicked);
        WireButton(level1Button, SelectLevel1);
        WireButton(level2Button, SelectLevel2);
        WireButton(level3Button, SelectLevel3);
        WireButton(levelSelectBackButton, HandleBackToTitleClicked);
        WireButton(howToPlayBackButton, HandleHowToPlayBackClicked);
        WireButton(howToPlayMenuButton, HandleBackToTitleClicked);
        WireButton(howToPlayNextButton, ShowHowToPlayRules);
        WireButton(howToPlayRulesMenuButton, HandleBackToTitleClicked);
        WireButton(scrollLeftButton, ScrollLevelsLeft);
        WireButton(scrollRightButton, ScrollLevelsRight);
    }

    private void Start()
    {
        ShowTitlePanel();
        ClearStatus();
    }

    private void OnDestroy()
    {
        if (creditsButton) creditsButton.onClick.RemoveListener(OpenCredits);
        if (playButton != null) playButton.onClick.RemoveListener(SelectLevel1);
        if (selectLevelButton != null) selectLevelButton.onClick.RemoveListener(OpenLevelSelect);
        if (howToPlayButton != null) howToPlayButton.onClick.RemoveListener(OpenHowToPlay);
        if (quitButton != null) quitButton.onClick.RemoveListener(HandleQuitClicked);
        if (level1Button != null) level1Button.onClick.RemoveListener(SelectLevel1);
        if (level2Button != null) level2Button.onClick.RemoveListener(SelectLevel2);
        if (level3Button != null) level3Button.onClick.RemoveListener(SelectLevel3);
        if (levelSelectBackButton != null) levelSelectBackButton.onClick.RemoveListener(HandleBackToTitleClicked);
        if (howToPlayBackButton != null) howToPlayBackButton.onClick.RemoveListener(HandleHowToPlayBackClicked);
        if (howToPlayMenuButton != null) howToPlayMenuButton.onClick.RemoveListener(HandleBackToTitleClicked);
        if (howToPlayNextButton != null) howToPlayNextButton.onClick.RemoveListener(ShowHowToPlayRules);
        if (howToPlayRulesMenuButton != null) howToPlayRulesMenuButton.onClick.RemoveListener(HandleBackToTitleClicked);
        if (scrollLeftButton != null) scrollLeftButton.onClick.RemoveListener(ScrollLevelsLeft);
        if (scrollRightButton != null) scrollRightButton.onClick.RemoveListener(ScrollLevelsRight);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            if ((levelSelectPanel != null && levelSelectPanel.activeSelf) ||
                (howToPlayPanel != null && howToPlayPanel.activeSelf))
            {
                HandleBackToTitleClicked();
            }
        }

        if (keyboard != null && howToPlayPanel != null && howToPlayPanel.activeInHierarchy &&
            howToPlayControlsPage != null && howToPlayRulesPage != null)
        {
            if (keyboard.rightArrowKey.wasPressedThisFrame && howToPlayControlsPage.activeSelf)
                ShowHowToPlayRules();
            else if (keyboard.leftArrowKey.wasPressedThisFrame && howToPlayRulesPage.activeSelf)
                ShowHowToPlayControls();
        }

        UpdateLevelSelectScroll();
    }

    public void ShowHowToPlayControls()
    {
        PlaySfx(backClip, 0.88f);
        SetHowToPlayPage(showRulesPage: false);
    }

    public void ShowHowToPlayRules()
    {
        PlaySfx(buttonClickClip, 0.88f);
        SetHowToPlayPage(showRulesPage: true);
    }

    private void HandleBackToTitleClicked()
    {
        PlaySfx(backClip, 0.88f);
        ShowTitlePanel();
    }

    private void HandleHowToPlayBackClicked()
    {
        if (howToPlayControlsPage != null && howToPlayRulesPage != null && howToPlayRulesPage.activeSelf)
        {
            ShowHowToPlayControls();
            return;
        }

        HandleBackToTitleClicked();
    }

    private void SetHowToPlayPage(bool showRulesPage)
    {
        if (howToPlayControlsPage != null) howToPlayControlsPage.SetActive(!showRulesPage);
        if (howToPlayRulesPage != null) howToPlayRulesPage.SetActive(showRulesPage);

        if (howToPlayMenuButton != null) howToPlayMenuButton.gameObject.SetActive(!showRulesPage);
        if (howToPlayNextButton != null) howToPlayNextButton.gameObject.SetActive(!showRulesPage);
        if (howToPlayBackButton != null) howToPlayBackButton.gameObject.SetActive(showRulesPage);
        if (howToPlayRulesMenuButton != null) howToPlayRulesMenuButton.gameObject.SetActive(showRulesPage);

        if (howToPlayPage1Dot != null) howToPlayPage1Dot.color = showRulesPage ? InactiveDotColor : ActiveDotColor;
        if (howToPlayPage2Dot != null) howToPlayPage2Dot.color = showRulesPage ? ActiveDotColor : InactiveDotColor;

        SelectButton(showRulesPage
            ? (howToPlayRulesMenuButton != null ? howToPlayRulesMenuButton : howToPlayBackButton)
            : (howToPlayNextButton != null ? howToPlayNextButton : howToPlayMenuButton));
    }

    public void ScrollLevelsLeft()
    {
        if (NudgeHorizontalScroll(-scrollStep))
            PlaySfx(scrollArrowClip, 0.78f);
    }

    public void ScrollLevelsRight()
    {
        if (NudgeHorizontalScroll(scrollStep))
            PlaySfx(scrollArrowClip, 0.78f);
    }

    private bool NudgeHorizontalScroll(float delta)
    {
        if (levelScrollRect == null)
            return false;

        float start = hasScrollTarget ? targetHorizontalScroll : levelScrollRect.horizontalNormalizedPosition;
        float clamped = Mathf.Clamp01(start + delta);
        if (Mathf.Abs(clamped - start) < 0.001f)
            return false;

        targetHorizontalScroll = clamped;
        hasScrollTarget = true;
        return true;
    }

    private void UpdateLevelSelectScroll()
    {
        if (levelScrollRect == null || levelSelectPanel == null || !levelSelectPanel.activeInHierarchy)
            return;

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            // Cancel programmatic easing whenever the player clicks/drags manually.
            if (mouse.leftButton.isPressed)
                hasScrollTarget = false;

            Vector2 scroll = mouse.scroll.ReadValue();
            float wheelDelta = Mathf.Abs(scroll.x) > 0.01f ? scroll.x : -scroll.y;
            if (Mathf.Abs(wheelDelta) > 0.01f)
            {
                float direction = Mathf.Sign(wheelDelta);
                NudgeHorizontalScroll(direction * wheelScrollMultiplier);
            }
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.leftArrowKey.wasPressedThisFrame)
                ScrollLevelsLeft();
            else if (keyboard.rightArrowKey.wasPressedThisFrame)
                ScrollLevelsRight();
        }

        if (hasScrollTarget)
        {
            float current = levelScrollRect.horizontalNormalizedPosition;
            float next = Mathf.MoveTowards(current, targetHorizontalScroll, scrollSmoothSpeed * Time.unscaledDeltaTime * 0.35f);
            next = Mathf.Lerp(next, targetHorizontalScroll, 1f - Mathf.Exp(-scrollSmoothSpeed * Time.unscaledDeltaTime));
            levelScrollRect.horizontalNormalizedPosition = next;

            if (Mathf.Abs(next - targetHorizontalScroll) < 0.002f)
            {
                levelScrollRect.horizontalNormalizedPosition = targetHorizontalScroll;
                hasScrollTarget = false;
            }
        }

        UpdateScrollArrowStates();
    }

    private void UpdateScrollArrowStates()
    {
        if (levelScrollRect == null)
            return;

        float pos = levelScrollRect.horizontalNormalizedPosition;
        if (scrollLeftButton != null)
            scrollLeftButton.interactable = pos > 0.01f;
        if (scrollRightButton != null)
            scrollRightButton.interactable = pos < 0.99f;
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
        PlaySfx(buttonClickClip, 0.88f);
        for (int index = 0; index < levelHighScoreLabels.Length; index++)
        {
            var label = levelHighScoreLabels[index];
            if (label != null)
                label.text = $"High score: {LevelHighScores.Get(index + 1):N0}";
        }

        if (titlePanel != null) titlePanel.SetActive(false);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(true);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        ClearStatus();

        if (levelScrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            levelScrollRect.StopMovement();
            levelScrollRect.horizontalNormalizedPosition = 0f;
            hasScrollTarget = false;
            UpdateScrollArrowStates();
        }

        SelectButton(level1Button != null ? level1Button : levelSelectBackButton);
        LevelSelectOpened?.Invoke();
    }

    internal int GetHighScoreLevel(TMP_Text label) => Array.IndexOf(levelHighScoreLabels, label) + 1;

    public void OpenHowToPlay()
    {
        PlaySfx(buttonClickClip, 0.88f);
        if (titlePanel != null) titlePanel.SetActive(false);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(true);
        ClearStatus();

        if (howToPlayControlsPage != null && howToPlayRulesPage != null)
            SetHowToPlayPage(showRulesPage: false);
        else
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
        PlaySfx(startLevelClip, 1f);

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
        PlaySfx(backClip, 0.88f);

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

    private void PlaySfx(AudioClip clip, float scale)
    {
        UISoundPlayer.Play(clip, sfxVolume * scale);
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
