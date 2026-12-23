using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Pure Gameplay HUD and overlay UI controller (Hem Eamsocheat — Environment & UI).
/// Updates HUD values (level, lives, timer, parking progress, speed/gear), swaps Kenney
/// Win/Lose icons, toggles visual panels, and exposes C# events for GameManager.
///
/// Does NOT build UI in code, load scenes, freeze Time.timeScale, or lock the cursor —
/// game-state & scene management belong to GameManager/LevelManager.
/// </summary>
public class UIManager : MonoBehaviour
{
    public const string DefaultWinTip = "Great job! All four corners aligned inside the bay.";
    public const string DefaultFinalWinTip = "You mastered every parking challenge! Replay anytime to beat your score.";
    public const string DefaultLoseTip = "Slow down before turning and check your mirrors.";

    [Header("Top-Left: Level & Lives")]
    [SerializeField] private TMP_Text levelBadgeText;
    [SerializeField] private TMP_Text levelSubtitleText;
    [SerializeField] private Image[] lifeIcons;
    [SerializeField] private TMP_Text livesCountText;

    [Header("Top-Center: Countdown Timer")]
    [SerializeField] private TMP_Text timerText;

    [Header("Top-Right: Objective & Parking Progress")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Slider parkingProgressBar;
    [SerializeField] private Image parkingProgressFill;
    [SerializeField] private TMP_Text parkingPercentText;

    [Header("Bottom-Right: Speedometer")]
    [SerializeField] private TMP_Text speedValueText;
    [SerializeField] private TMP_Text gearValueText;

    [Header("Result Panel")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private Image resultAccentBar;
    [SerializeField] private Image resultIconImage;
    [SerializeField] private Sprite winIconSprite;
    [SerializeField] private Sprite loseIconSprite;
    [SerializeField] private TMP_Text resultTitleText;
    [SerializeField] private TMP_Text resultDetailText;
    [SerializeField] private TMP_Text resultTipText;
    [SerializeField] private Button nextLevelButton;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button mainMenuButton;

    [Header("Pause Panel")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button pauseRestartButton;
    [SerializeField] private Button pauseMainMenuButton;

    [Header("HUD References & Defaults")]
    [SerializeField] private Rigidbody trackedVehicleBody;
    [SerializeField] private TargetBayHighlight trackedTargetBay;
    [SerializeField, Min(1f)] private float defaultTimerSeconds = 60f;
    [SerializeField, Min(1)] private int defaultLives = 3;
    [SerializeField] private string defaultStatusMessage = "PARK IN THE GREEN BAY";

    public event Action OnRetryRequested;
    public event Action OnNextLevelRequested;
    public event Action OnMainMenuRequested;
    public event Action OnResumeRequested;

    public bool IsPaused { get; private set; }
    public bool IsResultPanelOpen { get; private set; }
    public bool IsOverlayOpen => IsPaused || IsResultPanelOpen;

    public float CurrentTimerSeconds => lastTimerSeconds;
    public int CurrentLives => lastLives;
    public int MaxLives => lastMaxLives;

    private bool externalStatusOverride;
    private bool hasExternalTimerUpdate;
    private bool hasExternalLivesUpdate;
    private bool wasVehicleInsideBay;
    private ParkingZone parkingZoneInScene;

    private float lastTimerSeconds;
    private int lastLives;
    private int lastMaxLives = 3;

    private void Awake()
    {
        lastMaxLives = Mathf.Max(1, defaultLives);
        lastLives = lastMaxLives;
        lastTimerSeconds = defaultTimerSeconds;

        WireButton(retryButton, HandleRetryClicked);
        WireButton(nextLevelButton, HandleNextLevelClicked);
        WireButton(mainMenuButton, HandleMainMenuClicked);
        WireButton(resumeButton, HandleResumeClicked);
        WireButton(pauseRestartButton, HandleRetryClicked);
        WireButton(pauseMainMenuButton, HandleMainMenuClicked);

        if (resultPanel != null)
            resultPanel.SetActive(false);
        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    private void Start()
    {
        ResolveSceneReferences();

        if (parkingZoneInScene == null)
            parkingZoneInScene = FindFirstObjectByType<ParkingZone>();

        if (!hasExternalTimerUpdate)
            ApplyTimerValue(defaultTimerSeconds);
        if (!hasExternalLivesUpdate)
            ApplyLivesValue(defaultLives, defaultLives);
        if (!externalStatusOverride)
            SetDefaultStatus();

        wasVehicleInsideBay = trackedTargetBay != null && trackedTargetBay.IsVehicleInside;
        UpdateSpeedometer();
    }

    private void OnDestroy()
    {
        if (retryButton != null) retryButton.onClick.RemoveListener(HandleRetryClicked);
        if (nextLevelButton != null) nextLevelButton.onClick.RemoveListener(HandleNextLevelClicked);
        if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(HandleMainMenuClicked);
        if (resumeButton != null) resumeButton.onClick.RemoveListener(HandleResumeClicked);
        if (pauseRestartButton != null) pauseRestartButton.onClick.RemoveListener(HandleRetryClicked);
        if (pauseMainMenuButton != null) pauseMainMenuButton.onClick.RemoveListener(HandleMainMenuClicked);
    }

    private void Update()
    {
        if (trackedVehicleBody == null)
            ResolveSceneReferences();

        UpdateSpeedometer();
        UpdateBayExitStatus();

        if (!IsOverlayOpen)
            UpdatePrototypeBayPrompt();
    }

    private void ResolveSceneReferences()
    {
        if (trackedVehicleBody == null)
        {
            PlayerCarController car = FindFirstObjectByType<PlayerCarController>();
            if (car != null)
                trackedVehicleBody = car.GetComponent<Rigidbody>();
        }

        if (trackedTargetBay == null)
            trackedTargetBay = FindFirstObjectByType<TargetBayHighlight>();
    }

    private void UpdateBayExitStatus()
    {
        if (trackedTargetBay == null)
            return;

        bool inside = trackedTargetBay.IsVehicleInside;
        if (wasVehicleInsideBay && !inside && !IsResultPanelOpen)
            SetDefaultStatus();

        wasVehicleInsideBay = inside;
    }

    private void UpdateSpeedometer()
    {
        if (trackedVehicleBody == null)
            return;

        Vector3 localVelocity = trackedVehicleBody.transform.InverseTransformDirection(trackedVehicleBody.linearVelocity);
        float forwardSpeedMs = localVelocity.z;
        float speedKmh = Mathf.Abs(forwardSpeedMs) * 3.6f;

        if (speedValueText != null)
            speedValueText.text = Mathf.RoundToInt(speedKmh).ToString();

        if (gearValueText != null)
        {
            Keyboard keyboard = Keyboard.current;
            bool braking = keyboard != null && keyboard.spaceKey.isPressed;

            if (braking && speedKmh > 0.5f)
            {
                gearValueText.text = "BRAKE";
                gearValueText.color = ParkingPalette.UiAccentDanger;
            }
            else if (forwardSpeedMs > 0.25f)
            {
                gearValueText.text = "DRIVE";
                gearValueText.color = ParkingPalette.UiAccentSuccess;
            }
            else if (forwardSpeedMs < -0.25f)
            {
                gearValueText.text = "REV";
                gearValueText.color = ParkingPalette.UiAccentWarning;
            }
            else
            {
                gearValueText.text = "PARK";
                gearValueText.color = ParkingPalette.UiAccentInfo;
            }
        }
    }

    private static readonly Color LightBarInk = new Color(0.10f, 0.14f, 0.22f, 1f);
    private static readonly Color LightBarGreen = new Color(0.09f, 0.65f, 0.30f, 1f);
    private static readonly Color LightBarBlue = new Color(0.02f, 0.52f, 0.78f, 1f);
    private static readonly Color LightBarAmber = new Color(0.82f, 0.45f, 0.02f, 1f);

    private void UpdatePrototypeBayPrompt()
    {
        if (externalStatusOverride || parkingZoneInScene != null || trackedTargetBay == null || statusText == null)
            return;

        if (trackedTargetBay.IsVehicleInside)
        {
            statusText.text = "INSIDE BAY — ALIGN & STOP";
            statusText.color = LightBarBlue;
        }
        else
        {
            statusText.text = defaultStatusMessage;
            statusText.color = LightBarInk;
        }
    }

    public void SetLevelInfo(int levelNumber, string challengeName)
    {
        if (levelBadgeText != null)
            levelBadgeText.text = $"LEVEL {Mathf.Max(0, levelNumber):00}";
        if (levelSubtitleText != null)
            levelSubtitleText.text = (challengeName ?? string.Empty).ToUpperInvariant();
    }

    public void UpdateTimer(float remainingSeconds)
    {
        hasExternalTimerUpdate = true;
        ApplyTimerValue(remainingSeconds);
    }

    private void ApplyTimerValue(float remainingSeconds)
    {
        lastTimerSeconds = Mathf.Max(0f, remainingSeconds);

        if (timerText == null)
            return;

        timerText.text = FormatTime(lastTimerSeconds);

        if (lastTimerSeconds <= 5f)
            timerText.color = ParkingPalette.UiAccentDanger;
        else if (lastTimerSeconds <= 15f)
            timerText.color = ParkingPalette.UiAccentWarning;
        else
            timerText.color = ParkingPalette.UiTextPrimary;
    }

    public void UpdateLives(int currentLives, int maxLives = 3)
    {
        hasExternalLivesUpdate = true;
        ApplyLivesValue(currentLives, maxLives);
    }

    private void ApplyLivesValue(int currentLives, int maxLives)
    {
        lastMaxLives = Mathf.Max(1, maxLives);
        lastLives = Mathf.Clamp(currentLives, 0, lastMaxLives);

        if (lifeIcons != null)
        {
            for (int i = 0; i < lifeIcons.Length; i++)
            {
                if (lifeIcons[i] == null) continue;
                bool active = i < lastLives;
                lifeIcons[i].color = active
                    ? ParkingPalette.UiAccentDanger
                    : ParkingPalette.WithAlpha(ParkingPalette.UiTextSecondary, 0.28f);
            }
        }

        if (livesCountText != null)
            livesCountText.text = $"{lastLives}/{lastMaxLives}";
    }

    public void UpdateParkingProgress(float normalizedProgress, string statusMessage = null)
    {
        float t = Mathf.Clamp01(normalizedProgress);

        if (parkingProgressBar != null)
            parkingProgressBar.value = t;

        if (parkingProgressFill != null)
            parkingProgressFill.color = t >= 0.99f ? ParkingPalette.UiAccentSuccess : ParkingPalette.UiAccentInfo;

        if (parkingPercentText != null)
            parkingPercentText.text = $"{Mathf.RoundToInt(t * 100f)}%";

        if (!string.IsNullOrEmpty(statusMessage) && statusText != null)
        {
            externalStatusOverride = true;
            statusText.text = statusMessage;
            statusText.color = t >= 0.995f
                ? LightBarGreen
                : (t > 0.0001f ? LightBarBlue : LightBarAmber);
        }
    }

    public void ShowWinPanel(int score, string parkingTip = DefaultWinTip, bool showNextLevel = true)
    {
        if (resultPanel == null)
            return;

        HidePauseMenu();
        IsResultPanelOpen = true;
        resultPanel.SetActive(true);

        if (resultAccentBar != null)
            resultAccentBar.color = ParkingPalette.UiAccentSuccess;

        if (resultIconImage != null && winIconSprite != null)
        {
            resultIconImage.sprite = winIconSprite;
            resultIconImage.color = Color.white;
        }

        if (resultTitleText != null)
        {
            resultTitleText.fontSize = showNextLevel ? 30f : 28f;
            resultTitleText.text = showNextLevel
                ? "LEVEL COMPLETE"
                : "CONGRATULATIONS!\n<size=18>YOU COMPLETED PARKING MASTER</size>";
            resultTitleText.color = ParkingPalette.UiAccentSuccess;
        }

        if (resultDetailText != null)
            resultDetailText.text = $"SCORE  {score:N0}";

        if (resultTipText != null)
        {
            string fallbackTip = showNextLevel ? DefaultWinTip : DefaultFinalWinTip;
            resultTipText.text = string.IsNullOrWhiteSpace(parkingTip) || (!showNextLevel && parkingTip == DefaultWinTip)
                ? fallbackTip
                : parkingTip;
        }

        if (nextLevelButton != null) nextLevelButton.gameObject.SetActive(showNextLevel);
        if (retryButton != null) retryButton.gameObject.SetActive(true);
        if (mainMenuButton != null) mainMenuButton.gameObject.SetActive(true);

        SelectButton(showNextLevel && nextLevelButton != null ? nextLevelButton : retryButton);
    }

    public void ShowLosePanel(string reason, string parkingTip = DefaultLoseTip)
    {
        if (resultPanel == null)
            return;

        HidePauseMenu();
        IsResultPanelOpen = true;
        resultPanel.SetActive(true);

        if (resultAccentBar != null)
            resultAccentBar.color = ParkingPalette.UiAccentDanger;

        if (resultIconImage != null && loseIconSprite != null)
        {
            resultIconImage.sprite = loseIconSprite;
            resultIconImage.color = Color.white;
        }

        if (resultTitleText != null)
        {
            resultTitleText.fontSize = 30f;
            resultTitleText.text = "GAME OVER";
            resultTitleText.color = ParkingPalette.UiAccentDanger;
        }

        if (resultDetailText != null)
            resultDetailText.text = string.IsNullOrWhiteSpace(reason) ? "OUT OF LIVES" : reason.Trim();

        if (resultTipText != null)
            resultTipText.text = string.IsNullOrWhiteSpace(parkingTip) ? DefaultLoseTip : parkingTip;

        if (nextLevelButton != null) nextLevelButton.gameObject.SetActive(false);
        if (retryButton != null) retryButton.gameObject.SetActive(true);
        if (mainMenuButton != null) mainMenuButton.gameObject.SetActive(true);

        SelectButton(retryButton);
    }

    public void HideResultPanel()
    {
        IsResultPanelOpen = false;
        if (resultPanel != null)
            resultPanel.SetActive(false);
    }

    public void ShowPauseMenu()
    {
        if (IsResultPanelOpen)
            return;

        IsPaused = true;
        if (pausePanel != null)
            pausePanel.SetActive(true);
        SelectButton(resumeButton);
    }

    public void HidePauseMenu()
    {
        IsPaused = false;
        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    public void ResetHUD()
    {
        HidePauseMenu();
        HideResultPanel();

        hasExternalTimerUpdate = false;
        hasExternalLivesUpdate = false;
        externalStatusOverride = false;
        wasVehicleInsideBay = false;

        ApplyTimerValue(defaultTimerSeconds);
        ApplyLivesValue(defaultLives, defaultLives);
        SetDefaultStatus();

        if (parkingProgressBar != null) parkingProgressBar.value = 0f;
        if (parkingProgressFill != null) parkingProgressFill.color = ParkingPalette.UiAccentInfo;
        if (parkingPercentText != null) parkingPercentText.text = "0%";

        UpdateSpeedometer();
    }

    private void SetDefaultStatus()
    {
        externalStatusOverride = false;
        if (statusText != null)
        {
            statusText.text = defaultStatusMessage;
            statusText.color = LightBarInk;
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
        if (button != null)
            button.onClick.AddListener(callback);
    }

    private void HandleResumeClicked() => OnResumeRequested?.Invoke();
    private void HandleRetryClicked() => OnRetryRequested?.Invoke();
    private void HandleNextLevelClicked() => OnNextLevelRequested?.Invoke();
    private void HandleMainMenuClicked() => OnMainMenuRequested?.Invoke();

    private static string FormatTime(float seconds)
    {
        float clamped = Mathf.Max(0f, seconds);
        int mins = Mathf.FloorToInt(clamped / 60f);
        int secs = Mathf.FloorToInt(clamped % 60f);
        return $"{mins:00}:{secs:00}";
    }
}
