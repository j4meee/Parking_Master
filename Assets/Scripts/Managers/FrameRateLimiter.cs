using UnityEngine;

/// <summary>
/// Locks the game to a consistent 60 FPS across all scenes and monitor refresh rates.
/// Runs automatically before the first scene loads (no scene setup required).
/// </summary>
public static class FrameRateLimiter
{
    public const int TargetFps = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyFrameRateCap()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = TargetFps;
    }
}
