using UnityEngine;

internal static class LevelHighScores
{
    public static int Get(int levelNumber)
    {
        return PlayerPrefs.GetInt(GetKey(levelNumber), 0);
    }

    public static void SaveIfHigher(int levelNumber, int score)
    {
        string key = GetKey(levelNumber);
        if (score <= PlayerPrefs.GetInt(key, 0))
            return;

        PlayerPrefs.SetInt(key, score);
        PlayerPrefs.Save();
    }

    private static string GetKey(int levelNumber) => $"ParkingMaster.HighScore.Level{levelNumber}";
}
