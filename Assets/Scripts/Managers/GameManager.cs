using UnityEngine;
using UnityEngine.InputSystem;

public sealed class GameManager : MonoBehaviour
{
    private enum GameState
    {
        Playing,
        Paused,
        Won,
        Lost
    }

    [SerializeField] private UIManager uiManager;
    [SerializeField] private ParkingZone parkingZone;
    [SerializeField] private HealthSystem healthSystem;
    [SerializeField] private PlayerCarController carController;
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private LevelManager levelManager;

    [SerializeField, Range(1, LevelManager.LevelCount)] private int levelNumber = 1;
    [SerializeField] private string challengeName = "Forward Parking";
    [SerializeField, Min(1f)] private float timeLimit = 60f;

    private GameState state;
    private double deadline;

    private void OnEnable()
    {
        parkingZone.OnParkingCompleted += WinGame;
        healthSystem.OnLivesDepleted += OnLivesDepleted;
        uiManager.OnResumeRequested += ResumeGame;
        uiManager.OnRetryRequested += levelManager.RestartLevel;
        uiManager.OnNextLevelRequested += LoadNextLevel;
        uiManager.OnMainMenuRequested += levelManager.LoadMainMenu;
    }

    private void OnDisable()
    {
        parkingZone.OnParkingCompleted -= WinGame;
        healthSystem.OnLivesDepleted -= OnLivesDepleted;
        uiManager.OnResumeRequested -= ResumeGame;
        uiManager.OnRetryRequested -= levelManager.RestartLevel;
        uiManager.OnNextLevelRequested -= LoadNextLevel;
        uiManager.OnMainMenuRequested -= levelManager.LoadMainMenu;

        if (state != GameState.Playing)
            Time.timeScale = 1f;
    }

    private void Start()
    {
        // Scaled time stops while the pause menu is open.
        deadline = Time.timeAsDouble + timeLimit;
        uiManager.SetLevelInfo(levelNumber, challengeName);
        uiManager.UpdateTimer(timeLimit);
    }

    private void Update()
    {
        if (state == GameState.Playing)
            RefreshTimer();

        if (Keyboard.current?.escapeKey.wasPressedThisFrame != true)
            return;

        if (state == GameState.Playing)
            PauseGame();
        else if (state == GameState.Paused)
            ResumeGame();
    }

    private int RefreshTimer()
    {
        float remaining = Mathf.Max(0f, (float)(deadline - Time.timeAsDouble));
        uiManager.UpdateTimer(remaining);
        if (remaining <= 0f)
            LoseGame("TIME'S UP!");

        return Mathf.CeilToInt(remaining);
    }

    private void PauseGame()
    {
        state = GameState.Paused;
        SetGameplayActive(false);
        uiManager.ShowPauseMenu();
    }

    private void ResumeGame()
    {
        if (state != GameState.Paused)
            return;

        state = GameState.Playing;
        uiManager.HidePauseMenu();
        SetGameplayActive(true);
    }

    private void WinGame()
    {
        if (state != GameState.Playing)
            return;

        // Parking can finish in FixedUpdate before this frame's countdown update.
        int secondsLeft = RefreshTimer();
        if (secondsLeft == 0)
            return;

        state = GameState.Won;
        SetGameplayActive(false);

        int score = 500 + secondsLeft * 10 + uiManager.CurrentLives * 100;
        LevelHighScores.SaveIfHigher(levelNumber, score);
        uiManager.ShowWinPanel(score, showNextLevel: levelNumber < LevelManager.LevelCount);
    }

    private void OnLivesDepleted()
    {
        LoseGame("NO LIVES LEFT!");
    }

    private void LoseGame(string reason)
    {
        if (state != GameState.Playing)
            return;

        state = GameState.Lost;
        SetGameplayActive(false);
        uiManager.ShowLosePanel(reason);
    }

    private void SetGameplayActive(bool active)
    {
        carController.enabled = active;
        cameraFollow.enabled = active;
        Time.timeScale = active ? 1f : 0f;
        Cursor.lockState = active ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !active;
    }

    private void LoadNextLevel()
    {
        if (state != GameState.Won) return;
        if (levelNumber == LevelManager.LevelCount)
            CreditsController.Open();
        else
            levelManager.LoadLevel(levelNumber + 1);
    }
}
