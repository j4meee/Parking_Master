using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Gameplay HUD controller matching Parking Master's GDD interface.
/// Displays live vehicle speed/gear, plus timer, lives, parking progress bar,
/// complete Win/Lose result panels, and a Pause menu.
///
/// Integration notes for GameManager:
///  - Drive the HUD with SetLevelInfo / UpdateTimer / UpdateLives / UpdateParkingProgress.
///  - Call ShowWinPanel / ShowLosePanel / HideResultPanel / ResetHUD for the game loop.
///  - Subscribe to OnRetryRequested, OnNextLevelRequested, OnMainMenuRequested, OnPauseToggled
///    and OnPauseStateChanged to take over navigation. With no subscribers, sensible standalone
///    fallbacks reload the active scene, load MainMenu, or load NextLevelSceneName from Build Settings.
///  - While the Pause/Result overlay is open, time freezes, the PlayerCarController and CameraFollow
///    components are temporarily disabled (so PlayerCarController.OnDisable releases the cursor and
///    its per-frame KeepCursorHidden() no longer fights the UI), and they are re-enabled on resume.
///    Subscribe to OnPauseToggled / read IsPaused, IsResultPanelOpen and IsOverlayOpen as needed.
/// </summary>
public class UIManager : MonoBehaviour
{
    public const string DefaultWinTip = "Great control! Always check all four corners before stopping.";
    public const string DefaultLoseTip = "Tip: Slow down before turning and make small steering corrections.";

    private static readonly Color DarkLabelColor = new Color(0.078f, 0.098f, 0.137f, 1f);
    private static readonly Color NeutralButtonColor = new Color(0.165f, 0.208f, 0.278f, 1f);

    [Header("Top-Left: Level & Lives")]
    [SerializeField] private TMP_Text levelBadgeText;
    [SerializeField] private TMP_Text levelSubtitleText;
    [SerializeField] private UnityEngine.UI.Image[] lifeIcons;
    [SerializeField] private TMP_Text livesCountText;

    [Header("Top-Center: Countdown Timer")]
    [SerializeField] private TMP_Text timerText;

    [Header("Top-Right: Objective & Parking Progress")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private UnityEngine.UI.Slider parkingProgressBar;
    [SerializeField] private UnityEngine.UI.Image parkingProgressFill;
    [SerializeField] private TMP_Text parkingPercentText;

    [Header("Bottom-Right: Speedometer")]
    [SerializeField] private TMP_Text speedValueText;
    [SerializeField] private TMP_Text gearValueText;

    [Header("Result Panel")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private Image resultAccentBar;
    [SerializeField] private TMP_Text resultTitleText;
    [SerializeField] private TMP_Text resultDetailText;
    [SerializeField] private TMP_Text resultBreakdownText;
    [SerializeField] private TMP_Text resultTipText;
    [SerializeField] private Button nextLevelButton;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button mainMenuButton;

    [Header("Pause Panel")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button pauseRestartButton;
    [SerializeField] private Button pauseMainMenuButton;
    [SerializeField] private bool enablePauseMenu = true;

    [Header("Navigation Fallbacks (used when GameManager has no subscribers)")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private string nextLevelSceneName = "";

    [Header("Overlay Behaviour")]
    [SerializeField] private bool freezeTimeOnResult = true;
    [SerializeField] private bool freezeTimeOnPause = true;
    [SerializeField] private bool suppressPlayerControlsOnOverlay = true;

    [Header("Prototype Defaults")]
    [SerializeField] private Rigidbody trackedVehicleBody;
    [SerializeField] private TargetBayHighlight trackedTargetBay;
    [SerializeField] private PlayerCarController trackedPlayerCar;
    [SerializeField] private CameraFollow trackedCameraFollow;
    [SerializeField] private bool enableQuickRestartKey = true;
    [SerializeField, Min(1f)] private float defaultTimerSeconds = 60f;
    [SerializeField, Min(1)] private int defaultLives = 3;
    [SerializeField] private string defaultStatusMessage = "DRIVE TO THE GREEN PARKING BAY";

    /// <summary>Raised when Retry is clicked on either the Result or Pause panel.</summary>
    public event Action OnRetryRequested;
    /// <summary>Raised when Next Level is clicked on the Win panel.</summary>
    public event Action OnNextLevelRequested;
    /// <summary>Raised when Main Menu is clicked on the Result or Pause panel.</summary>
    public event Action OnMainMenuRequested;
    /// <summary>Raised every time the Pause menu is opened or closed.</summary>
    public event Action OnPauseToggled;
    /// <summary>Raised with the new paused state (true = paused, false = resumed).</summary>
    public event Action<bool> OnPauseStateChanged;

    public bool IsPaused { get; private set; }
    public bool IsResultPanelOpen { get; private set; }
    public bool IsOverlayOpen => IsPaused || IsResultPanelOpen;

    public float CurrentTimerSeconds => lastTimerSeconds;
    public int CurrentLives => lastLives;
    public int MaxLives => lastMaxLives;

    public string MainMenuSceneName
    {
        get => mainMenuSceneName;
        set => mainMenuSceneName = value;
    }

    public string NextLevelSceneName
    {
        get => nextLevelSceneName;
        set => nextLevelSceneName = value;
    }

    private bool externalStatusOverride;
    private bool hasExternalTimerUpdate;
    private bool hasExternalLivesUpdate;
    private bool wasVehicleInsideBay;
    private ParkingZone parkingZoneInScene;

    private float lastTimerSeconds;
    private int lastLives;
    private int lastMaxLives = 3;

    private bool overlayActive;
    private float timeScaleBeforeOverlay = 1f;
    private bool controlsSuppressed;
    private bool playerCarWasEnabled;
    private bool cameraFollowWasEnabled;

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

        // Start() may run after HealthSystem.Start() or GameManager.Start(); only apply defaults
        // for values that have not already been driven externally through the public API.
        if (!hasExternalTimerUpdate)
            ApplyDefaultTimer();
        if (!hasExternalLivesUpdate)
            ApplyDefaultLives();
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

    private void OnDisable()
    {
        if (!overlayActive)
            return;

        overlayActive = false;
        Time.timeScale = timeScaleBeforeOverlay;
        RestoreGameplayControls();
    }

    private void Update()
    {
        if (trackedVehicleBody == null && trackedPlayerCar == null)
            ResolveSceneReferences();

        UpdateSpeedometer();
        UpdateBayExitStatus();

        // Never let the prototype bay prompt fight ParkingZone or any explicit HUD status.
        if (!IsOverlayOpen)
            UpdatePrototypeBayPrompt();

        HandleOverlayInput();
    }

    /// <summary>
    /// Restores the default objective prompt once the vehicle leaves the target bay without
    /// completing a park, so the HUD never stays stuck on ParkingZone's "ALIGN AND STOP" text.
    /// </summary>
    private void UpdateBayExitStatus()
    {
        if (trackedTargetBay == null)
            return;

        bool inside = trackedTargetBay.IsVehicleInside;
        if (wasVehicleInsideBay && !inside && !trackedTargetBay.IsCompleted && !IsResultPanelOpen)
            SetDefaultStatus();

        wasVehicleInsideBay = inside;
    }

    private void ResolveSceneReferences()
    {
        if (trackedPlayerCar == null)
            trackedPlayerCar = FindFirstObjectByType<PlayerCarController>();

        if (trackedVehicleBody == null && trackedPlayerCar != null)
            trackedVehicleBody = trackedPlayerCar.GetComponent<Rigidbody>();

        if (trackedCameraFollow == null)
            trackedCameraFollow = FindFirstObjectByType<CameraFollow>();

        if (trackedTargetBay == null)
            trackedTargetBay = FindFirstObjectByType<TargetBayHighlight>();
    }

    private void HandleOverlayInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        // ESC toggles the Pause menu, but is ignored while a Win/Lose Result panel is open.
        if (enablePauseMenu && !IsResultPanelOpen &&
            keyboard.escapeKey != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            SetPaused(!IsPaused);
        }

        // Quick restart is suppressed while the Pause menu or Result panel is visible.
        if (enableQuickRestartKey && !IsOverlayOpen &&
            keyboard.rKey != null && keyboard.rKey.wasPressedThisFrame)
        {
            HandleRetryClicked();
        }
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

    private void UpdatePrototypeBayPrompt()
    {
        // ParkingZone owns the status text whenever it exists in the scene.
        if (externalStatusOverride || parkingZoneInScene != null || trackedTargetBay == null || statusText == null)
            return;

        if (trackedTargetBay.IsVehicleInside)
        {
            statusText.text = "INSIDE BAY - ALIGN & STOP";
            statusText.color = ParkingPalette.UiAccentInfo;
        }
        else
        {
            statusText.text = defaultStatusMessage;
            statusText.color = ParkingPalette.UiTextPrimary;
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

    private void ApplyDefaultTimer()
    {
        ApplyTimerValue(defaultTimerSeconds);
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
                    : ParkingPalette.WithAlpha(ParkingPalette.UiTextSecondary, 0.25f);
            }
        }

        if (livesCountText != null)
            livesCountText.text = $"{lastLives}/{lastMaxLives}";
    }

    private void ApplyDefaultLives()
    {
        ApplyLivesValue(defaultLives, defaultLives);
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

        if (trackedTargetBay != null)
            trackedTargetBay.SetParkingProgress(t);

        if (!string.IsNullOrEmpty(statusMessage) && statusText != null)
        {
            // Any explicit status message (including ParkingZone's 0-progress "ALIGN AND STOP")
            // takes ownership of the status line so UpdatePrototypeBayPrompt never overwrites it.
            externalStatusOverride = true;
            ApplyStatusMessage(statusMessage, t);
        }
    }

    private void SetDefaultStatus()
    {
        externalStatusOverride = false;
        if (statusText != null)
        {
            statusText.text = defaultStatusMessage;
            statusText.color = ParkingPalette.UiTextPrimary;
        }
    }

    private void ApplyStatusMessage(string message, float progress)
    {
        if (statusText == null)
            return;

        Color color;
        if (progress >= 0.995f)
            color = ParkingPalette.UiAccentSuccess;
        else if (progress > 0.0001f)
            color = ParkingPalette.UiAccentInfo;
        else if (message.IndexOf("ALIGN", StringComparison.OrdinalIgnoreCase) >= 0)
            color = ParkingPalette.UiAccentWarning;
        else
            color = ParkingPalette.UiTextPrimary;

        statusText.text = message;
        statusText.color = color;
    }

    /// <summary>
    /// Shows the Win state: green accent, formatted score, time/lives breakdown, parking tip and
    /// Next Level / Retry / Main Menu buttons.
    /// Optional parameters default to the most recent values reported through UpdateTimer / UpdateLives.
    /// Next Level is only shown when it can actually advance: an OnNextLevelRequested subscriber exists,
    /// or NextLevelSceneName is set and available in Build Settings. Pass showNextLevel to force either state.
    /// On the final level (no next scene and no subscriber) Next Level is hidden and Retry takes focus.
    /// </summary>
    public void ShowWinPanel(int score, string parkingTip = DefaultWinTip, float timeLeftSeconds = -1f, int livesLeft = -1, int maxLives = -1, bool? showNextLevel = null)
    {
        if (resultPanel == null)
            return;

        ClosePauseMenuWithoutRefresh();

        bool canAdvance = showNextLevel ?? (OnNextLevelRequested != null ||
            (!string.IsNullOrWhiteSpace(nextLevelSceneName) && Application.CanStreamedLevelBeLoaded(nextLevelSceneName)));

        float timeLeft = timeLeftSeconds >= 0f ? timeLeftSeconds : lastTimerSeconds;
        int max = maxLives > 0 ? maxLives : lastMaxLives;
        int lives = livesLeft >= 0 ? Mathf.Clamp(livesLeft, 0, max) : Mathf.Clamp(lastLives, 0, max);

        OpenResultPanel();
        ApplyResultAccent(ParkingPalette.UiAccentSuccess);

        if (resultTitleText != null)
        {
            resultTitleText.text = "LEVEL COMPLETE";
            resultTitleText.color = ParkingPalette.UiAccentSuccess;
        }

        if (resultDetailText != null)
        {
            resultDetailText.text = $"SCORE  {score:N0}";
            resultDetailText.color = ParkingPalette.UiTextPrimary;
        }

        if (resultBreakdownText != null)
            resultBreakdownText.text = $"TIME LEFT  {FormatTime(timeLeft)}    \u2022    LIVES  {lives}/{max}";

        if (resultTipText != null)
            resultTipText.text = string.IsNullOrWhiteSpace(parkingTip) ? DefaultWinTip : parkingTip;

        if (nextLevelButton != null) nextLevelButton.gameObject.SetActive(canAdvance);
        if (retryButton != null) retryButton.gameObject.SetActive(true);
        if (mainMenuButton != null) mainMenuButton.gameObject.SetActive(true);

        if (canAdvance)
        {
            ApplyButtonPalette(nextLevelButton, ParkingPalette.UiAccentSuccess, DarkLabelColor, false);
            ApplyButtonPalette(retryButton, ParkingPalette.UiAccentWarning, DarkLabelColor, false);
        }
        else
        {
            // Final level: Next Level is hidden, Retry becomes the primary action and the two
            // remaining buttons stay centered by the HorizontalLayoutGroup.
            ApplyButtonPalette(retryButton, ParkingPalette.UiAccentSuccess, DarkLabelColor, false);
        }
        ApplyButtonPalette(mainMenuButton, NeutralButtonColor, ParkingPalette.UiTextPrimary, true);

        SelectButton(canAdvance && nextLevelButton != null ? nextLevelButton : (retryButton != null ? retryButton : mainMenuButton));
    }

    /// <summary>
    /// Shows the Lose state: red accent, lose reason (e.g. "OUT OF TIME" / "OUT OF LIVES"),
    /// parking tip and Retry / Main Menu buttons (Next Level is hidden).
    /// </summary>
    public void ShowLosePanel(string reason, string parkingTip = DefaultLoseTip)
    {
        if (resultPanel == null)
            return;

        ClosePauseMenuWithoutRefresh();

        string cleanReason = string.IsNullOrWhiteSpace(reason) ? "OUT OF LIVES" : reason.Trim();
        bool ranOutOfTime = cleanReason.IndexOf("TIME", StringComparison.OrdinalIgnoreCase) >= 0;
        bool ranOutOfLives = cleanReason.IndexOf("LIVE", StringComparison.OrdinalIgnoreCase) >= 0;
        float timeLeft = ranOutOfTime ? 0f : lastTimerSeconds;
        int lives = ranOutOfLives ? 0 : Mathf.Clamp(lastLives, 0, lastMaxLives);

        OpenResultPanel();
        ApplyResultAccent(ParkingPalette.UiAccentDanger);

        if (resultTitleText != null)
        {
            resultTitleText.text = "GAME OVER";
            resultTitleText.color = ParkingPalette.UiAccentDanger;
        }

        if (resultDetailText != null)
        {
            resultDetailText.text = cleanReason;
            resultDetailText.color = ParkingPalette.UiTextPrimary;
        }

        if (resultBreakdownText != null)
            resultBreakdownText.text = $"TIME LEFT  {FormatTime(timeLeft)}    \u2022    LIVES  {lives}/{lastMaxLives}";

        if (resultTipText != null)
            resultTipText.text = string.IsNullOrWhiteSpace(parkingTip) ? DefaultLoseTip : parkingTip;

        if (nextLevelButton != null) nextLevelButton.gameObject.SetActive(false);
        if (retryButton != null) retryButton.gameObject.SetActive(true);
        if (mainMenuButton != null) mainMenuButton.gameObject.SetActive(true);

        ApplyButtonPalette(retryButton, ParkingPalette.UiAccentSuccess, DarkLabelColor, false);
        ApplyButtonPalette(mainMenuButton, NeutralButtonColor, ParkingPalette.UiTextPrimary, true);

        SelectButton(retryButton);
    }

    /// <summary>Hides the Win/Lose Result panel and restores gameplay if no Pause menu is open.</summary>
    public void HideResultPanel()
    {
        bool wasOpen = IsResultPanelOpen;
        IsResultPanelOpen = false;
        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (wasOpen)
            RefreshOverlayState();
    }

    /// <summary>
    /// Resets the HUD to its clean starting state (default timer/lives/progress/status) and
    /// closes any open Pause or Result overlay. Intended for level restarts.
    /// </summary>
    public void ResetHUD()
    {
        bool pauseWasOpen = IsPaused;
        IsPaused = false;
        IsResultPanelOpen = false;
        if (pausePanel != null) pausePanel.SetActive(false);
        if (resultPanel != null) resultPanel.SetActive(false);

        RefreshOverlayState();
        Time.timeScale = 1f;

        if (pauseWasOpen)
        {
            OnPauseToggled?.Invoke();
            OnPauseStateChanged?.Invoke(false);
        }

        if (trackedTargetBay != null)
            trackedTargetBay.ResetHighlight();

        hasExternalTimerUpdate = false;
        hasExternalLivesUpdate = false;
        externalStatusOverride = false;
        wasVehicleInsideBay = false;

        ApplyDefaultTimer();
        ApplyDefaultLives();
        SetDefaultStatus();
        TrackParkingProgressWithoutStatus(0f);
        UpdateSpeedometer();
    }

    private void TrackParkingProgressWithoutStatus(float normalizedProgress)
    {
        float t = Mathf.Clamp01(normalizedProgress);
        if (parkingProgressBar != null) parkingProgressBar.value = t;
        if (parkingProgressFill != null) parkingProgressFill.color = ParkingPalette.UiAccentInfo;
        if (parkingPercentText != null) parkingPercentText.text = $"{Mathf.RoundToInt(t * 100f)}%";
        if (trackedTargetBay != null) trackedTargetBay.SetParkingProgress(t);
    }

    /// <summary>Opens the Pause menu (ignored while the Win/Lose Result panel is visible).</summary>
    public void ShowPauseMenu()
    {
        if (IsResultPanelOpen)
            return;
        SetPaused(true);
    }

    /// <summary>Closes the Pause menu and resumes gameplay.</summary>
    public void HidePauseMenu()
    {
        if (IsPaused)
            SetPaused(false);
    }

    /// <summary>Sets the paused state, freezes/resumes time and gameplay input, and manages the cursor.</summary>
    public void SetPaused(bool paused)
    {
        if (paused && IsResultPanelOpen)
            return;

        if (IsPaused == paused)
        {
            if (pausePanel != null)
                pausePanel.SetActive(paused);
            return;
        }

        IsPaused = paused;
        if (pausePanel != null)
            pausePanel.SetActive(paused);

        RefreshOverlayState();

        if (paused)
            SelectButton(resumeButton);

        OnPauseToggled?.Invoke();
        OnPauseStateChanged?.Invoke(IsPaused);
    }

    private void ClosePauseMenuWithoutRefresh()
    {
        if (!IsPaused)
            return;

        IsPaused = false;
        if (pausePanel != null)
            pausePanel.SetActive(false);

        OnPauseToggled?.Invoke();
        OnPauseStateChanged?.Invoke(false);
    }

    private void OpenResultPanel()
    {
        IsResultPanelOpen = true;
        if (resultPanel != null)
            resultPanel.SetActive(true);

        RefreshOverlayState();
    }

    private void RefreshOverlayState()
    {
        if (IsOverlayOpen)
        {
            if (!overlayActive)
            {
                overlayActive = true;
                timeScaleBeforeOverlay = Time.timeScale;
            }

            bool shouldFreeze = (IsPaused && freezeTimeOnPause) || (IsResultPanelOpen && freezeTimeOnResult);
            if (shouldFreeze)
                Time.timeScale = 0f;

            if (suppressPlayerControlsOnOverlay)
                SuppressGameplayControls();

            ReleaseCursor();
        }
        else
        {
            if (overlayActive)
            {
                overlayActive = false;
                Time.timeScale = timeScaleBeforeOverlay;
            }

            RestoreGameplayControls();
            LockCursorForGameplay();
        }
    }

    private void SuppressGameplayControls()
    {
        if (trackedPlayerCar == null || trackedCameraFollow == null)
            ResolveSceneReferences();

        if (controlsSuppressed)
            return;

        playerCarWasEnabled = trackedPlayerCar != null && trackedPlayerCar.enabled;
        cameraFollowWasEnabled = trackedCameraFollow != null && trackedCameraFollow.enabled;

        if (playerCarWasEnabled)
        {
            // PlayerCarController.OnDisable() releases the cursor and stops its per-frame
            // KeepCursorHidden() call from fighting the UI overlay. It is restored on resume.
            trackedPlayerCar.enabled = false;
        }

        // CameraFollow is paused too so mouse orbit input cannot keep rotating the view behind the overlay.
        if (cameraFollowWasEnabled)
            trackedCameraFollow.enabled = false;

        controlsSuppressed = true;
    }

    private void RestoreGameplayControls()
    {
        if (!controlsSuppressed)
            return;

        if (playerCarWasEnabled && trackedPlayerCar != null)
            trackedPlayerCar.enabled = true;
        if (cameraFollowWasEnabled && trackedCameraFollow != null)
            trackedCameraFollow.enabled = true;

        playerCarWasEnabled = false;
        cameraFollowWasEnabled = false;
        controlsSuppressed = false;
    }

    private void LockCursorForGameplay()
    {
        if (trackedPlayerCar != null && trackedPlayerCar.enabled)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            ReleaseCursor();
        }
    }

    private static void ReleaseCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void ApplyResultAccent(Color accent)
    {
        if (resultAccentBar != null)
            resultAccentBar.color = accent;
    }

    private static void ApplyButtonPalette(Button button, Color background, Color labelColor, bool outlined)
    {
        if (button == null)
            return;

        if (button.targetGraphic is Image image)
            image.color = background;

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
            label.color = labelColor;

        Outline outline = button.GetComponent<Outline>();
        if (outline != null)
            outline.enabled = outlined;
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

    private void HandleResumeClicked()
    {
        SetPaused(false);
    }

    private void HandleRetryClicked()
    {
        if (OnRetryRequested != null)
        {
            OnRetryRequested.Invoke();
            return;
        }

        PrepareForSceneChange();
        Scene active = SceneManager.GetActiveScene();
        if (active.IsValid() && TryLoadScene(active.name))
            return;

        Debug.LogWarning("[UIManager] Retry fallback could not reload the active scene. Add the scene to Build Settings or subscribe to OnRetryRequested.");
    }

    private void HandleNextLevelClicked()
    {
        if (OnNextLevelRequested != null)
        {
            OnNextLevelRequested.Invoke();
            return;
        }

        PrepareForSceneChange();
        if (TryLoadScene(nextLevelSceneName))
            return;

        Debug.LogWarning("[UIManager] No next level scene configured. Set 'Next Level Scene Name' or subscribe to OnNextLevelRequested.");
    }

    private void HandleMainMenuClicked()
    {
        if (OnMainMenuRequested != null)
        {
            OnMainMenuRequested.Invoke();
            return;
        }

        PrepareForSceneChange();
        if (TryLoadScene(mainMenuSceneName))
            return;

        Debug.LogWarning($"[UIManager] Main menu scene '{mainMenuSceneName}' is not in Build Settings. Add it or subscribe to OnMainMenuRequested.");
    }

    private static void PrepareForSceneChange()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private static bool TryLoadScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            return false;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
            return false;

        SceneManager.LoadScene(sceneName);
        return true;
    }

    private static string FormatTime(float seconds)
    {
        float clamped = Mathf.Max(0f, seconds);
        int mins = Mathf.FloorToInt(clamped / 60f);
        int secs = Mathf.FloorToInt(clamped % 60f);
        return $"{mins:00}:{secs:00}";
    }
}
