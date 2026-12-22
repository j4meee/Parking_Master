using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class LevelManager : MonoBehaviour
{
    public const int LevelCount = 3;
    private const string MainMenuScene = "MainMenu";

    [SerializeField] private MainMenuController mainMenu;

    private bool sceneLoadPending;

    private void OnEnable()
    {
        if (mainMenu == null)
            return;

        mainMenu.OnLevelRequested += LoadLevel;
        mainMenu.OnQuitRequested += QuitGame;
    }

    private void OnDisable()
    {
        if (mainMenu == null)
            return;

        mainMenu.OnLevelRequested -= LoadLevel;
        mainMenu.OnQuitRequested -= QuitGame;
    }

    public void LoadLevel(int levelNumber)
    {
        if (levelNumber >= 1 && levelNumber <= LevelCount)
            LoadScene("Level" + levelNumber);
    }

    public void RestartLevel()
    {
        LoadScene(SceneManager.GetActiveScene().name);
    }

    public void LoadMainMenu()
    {
        LoadScene(MainMenuScene);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void LoadScene(string sceneName)
    {
        if (sceneLoadPending)
            return;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Scene '{sceneName}' is missing from the build scene list.", this);
            return;
        }

        sceneLoadPending = true;
        Time.timeScale = 1f;

        if (sceneName == MainMenuScene)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        SceneManager.LoadScene(sceneName);
    }
}
