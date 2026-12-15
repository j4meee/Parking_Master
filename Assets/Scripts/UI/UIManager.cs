using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Gameplay HUD controller matching Parking Master's GDD interface.
/// Displays live vehicle speed/gear in prototype mode, plus timer, lives,
/// parking progress bar, and optional win/lose result panels for full integration.
/// </summary>
public class UIManager : MonoBehaviour
{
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

    [Header("Result Panel (Optional / Integration Ready)")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultTitleText;
    [SerializeField] private TMP_Text resultDetailText;
    [SerializeField] private TMP_Text resultTipText;
    [SerializeField] private UnityEngine.UI.Button retryButton;

    [Header("Prototype Defaults")]
    [SerializeField] private Rigidbody trackedVehicleBody;
    [SerializeField] private TargetBayHighlight trackedTargetBay;
    [SerializeField] private bool enableQuickRestartKey = true;

    private bool externalStatusOverride;

    private void Awake()
    {
        if (retryButton != null)
            retryButton.onClick.AddListener(HandleRetryClicked);

        if (resultPanel != null)
            resultPanel.SetActive(false);
    }

    private void Start()
    {
        if (trackedVehicleBody == null)
        {
            PlayerCarController car = FindFirstObjectByType<PlayerCarController>();
            if (car != null)
                trackedVehicleBody = car.GetComponent<Rigidbody>();
        }

        if (trackedTargetBay == null)
            trackedTargetBay = FindFirstObjectByType<TargetBayHighlight>();

        UpdateTimer(60f);
        UpdateLives(3, 3);
        UpdateParkingProgress(0f, "DRIVE TO THE GREEN PARKING BAY");
    }

    private void Update()
    {
        UpdateSpeedometer();
        UpdatePrototypeBayPrompt();

        if (enableQuickRestartKey)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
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
        if (externalStatusOverride || trackedTargetBay == null)
            return;

        if (trackedTargetBay.IsVehicleInside)
        {
            if (statusText != null)
            {
                statusText.text = "INSIDE BAY — ALIGN & STOP";
                statusText.color = ParkingPalette.UiAccentInfo;
            }
        }
        else
        {
            if (statusText != null)
            {
                statusText.text = "DRIVE TO THE GREEN PARKING BAY";
                statusText.color = ParkingPalette.UiTextPrimary;
            }
        }
    }

    public void SetLevelInfo(int levelNumber, string challengeName)
    {
        if (levelBadgeText != null)
            levelBadgeText.text = $"LEVEL {levelNumber:00}";
        if (levelSubtitleText != null)
            levelSubtitleText.text = challengeName.ToUpperInvariant();
    }

    public void UpdateTimer(float remainingSeconds)
    {
        if (timerText == null)
            return;

        float clamped = Mathf.Max(0f, remainingSeconds);
        int mins = Mathf.FloorToInt(clamped / 60f);
        int secs = Mathf.FloorToInt(clamped % 60f);
        timerText.text = $"{mins:00}:{secs:00}";

        if (clamped <= 5f)
            timerText.color = ParkingPalette.UiAccentDanger;
        else if (clamped <= 15f)
            timerText.color = ParkingPalette.UiAccentWarning;
        else
            timerText.color = ParkingPalette.UiTextPrimary;
    }

    public void UpdateLives(int currentLives, int maxLives = 3)
    {
        int clamped = Mathf.Clamp(currentLives, 0, Mathf.Max(1, maxLives));

        if (lifeIcons != null)
        {
            for (int i = 0; i < lifeIcons.Length; i++)
            {
                if (lifeIcons[i] == null) continue;
                bool active = i < clamped;
                lifeIcons[i].color = active
                    ? ParkingPalette.UiAccentDanger
                    : ParkingPalette.WithAlpha(ParkingPalette.UiTextSecondary, 0.25f);
            }
        }

        if (livesCountText != null)
            livesCountText.text = $"{clamped}/{maxLives}";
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
            externalStatusOverride = normalizedProgress > 0f;
            statusText.text = statusMessage;
        }
    }

    public void ShowWinPanel(int score, string parkingTip = "Great control! Always check all four corners before stopping.")
    {
        if (resultPanel == null) return;
        resultPanel.SetActive(true);

        if (resultTitleText != null)
        {
            resultTitleText.text = "LEVEL COMPLETE";
            resultTitleText.color = ParkingPalette.UiAccentSuccess;
        }
        if (resultDetailText != null)
            resultDetailText.text = $"SCORE  {score}";
        if (resultTipText != null)
            resultTipText.text = parkingTip;
    }

    public void ShowLosePanel(string reason, string parkingTip = "Tip: Slow down before turning and make small steering corrections.")
    {
        if (resultPanel == null) return;
        resultPanel.SetActive(true);

        if (resultTitleText != null)
        {
            resultTitleText.text = "GAME OVER";
            resultTitleText.color = ParkingPalette.UiAccentDanger;
        }
        if (resultDetailText != null)
            resultDetailText.text = reason;
        if (resultTipText != null)
            resultTipText.text = parkingTip;
    }

    private void HandleRetryClicked()
    {
        Time.timeScale = 1f;
        Scene active = SceneManager.GetActiveScene();
        if (active.IsValid())
            SceneManager.LoadScene(active.buildIndex >= 0 ? active.name : active.name);
    }
}
