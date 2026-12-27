using UnityEngine;

/// <summary>
/// Lightweight persistent 2D UI/HUD audio player (Hem Eamsocheat — Environment & UI).
/// Survives scene loads via DontDestroyOnLoad so menu clicks (PLAY, LEVEL, RETRY, MENU)
/// finish playing cleanly instead of getting cut off when SceneManager loads a new scene.
/// </summary>
public sealed class UISoundPlayer : MonoBehaviour
{
    private static UISoundPlayer instance;
    private AudioSource audioSource;

    public static void Play(AudioClip clip, float volume = 1f)
    {
        if (clip == null || volume <= 0f)
            return;

        UISoundPlayer player = EnsureInstance();
        if (player == null || player.audioSource == null)
            return;

        player.audioSource.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    private static UISoundPlayer EnsureInstance()
    {
        if (instance != null)
            return instance;

        instance = FindFirstObjectByType<UISoundPlayer>();
        if (instance != null)
            return instance;

        GameObject host = new GameObject("UISoundPlayer");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<UISoundPlayer>();
        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
        audioSource.ignoreListenerPause = true;
    }
}
