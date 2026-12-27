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
    private float remainingTime;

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
        remainingTime = timeLimit;
        uiManager.SetLevelInfo(levelNumber, challengeName);
        uiManager.UpdateTimer(remainingTime);
    }

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
        {
            if (state == GameState.Playing)
                PauseGame();
            else if (state == GameState.Paused)
                ResumeGame();

            return;
        }

        if (state != GameState.Playing)
            return;

        remainingTime = Mathf.Max(0f, remainingTime - Time.deltaTime);
        uiManager.UpdateTimer(remainingTime);

        if (remainingTime <= 0f)
            LoseGame("TIME'S UP!");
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

        state = GameState.Won;
        SetGameplayActive(false);

        int score = 500 + Mathf.CeilToInt(remainingTime) * 10 + uiManager.CurrentLives * 100;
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
