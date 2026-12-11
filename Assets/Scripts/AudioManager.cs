using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Efectos de sonido. NO hay que ponerlo en ninguna escena: se crea solo al iniciar el juego.
/// Los sonidos viven en Assets/Resources/Audio/ (jump.wav, coin.wav...).
/// Uso desde cualquier script:  AudioManager.Play("coin");
/// </summary>
public class AudioManager : MonoBehaviour
{
    private static AudioManager instance;
    private readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    private AudioSource source;
    private AudioSource musicSource;
    private const float MusicBaseVolume = 0.35f;

    /// <summary>Volumen general (efectos + música, 0 a 1). Se guarda en PlayerPrefs.</summary>
    public static float Volume
    {
        get => PlayerPrefs.GetFloat("sfxVolume", 0.8f);
        set
        {
            PlayerPrefs.SetFloat("sfxVolume", Mathf.Clamp01(value));
            if (instance != null && instance.musicSource != null)
                instance.musicSource.volume = MusicBaseVolume * Volume;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("AudioManager");
        instance = go.AddComponent<AudioManager>();
        DontDestroyOnLoad(go);
    }

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;   // 2D

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.ignoreListenerPause = true;
        musicSource.volume = MusicBaseVolume * Volume;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy() { SceneManager.sceneLoaded -= OnSceneLoaded; }

    // Menú -> music_menu; cualquier otra escena (niveles) -> music_level
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayMusic(scene.name.Contains("Menu") ? "music_menu" : "music_level");
    }

    private void PlayMusic(string clipName)
    {
        AudioClip clip = Resources.Load<AudioClip>("Audio/" + clipName);
        if (clip == null) { Debug.LogWarning($"[Audio] No encuentro 'Resources/Audio/{clipName}'."); return; }
        if (musicSource.clip == clip && musicSource.isPlaying) return;   // ya suena
        musicSource.clip = clip;
        musicSource.volume = MusicBaseVolume * Volume;
        musicSource.Play();
    }

    /// <summary>Cambia la música (por ejemplo la del jefe). Con RestoreSceneMusic() vuelve la del nivel.</summary>
    public static void PlayMusicTrack(string clipName)
    {
        if (instance == null) Bootstrap();
        instance.PlayMusic(clipName);
    }

    public static void RestoreSceneMusic()
    {
        if (instance == null) return;
        instance.OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    /// <summary>Reproduce un efecto. 'pitch' lo hace mas agudo (>1) o grave (&lt;1).</summary>
    public static void Play(string clipName, float volume = 1f, float pitch = 1f)
    {
        if (instance == null) Bootstrap();
        instance.PlayInternal(clipName, volume, pitch);
    }

    private void PlayInternal(string clipName, float volume, float pitch)
    {
        if (!cache.TryGetValue(clipName, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>("Audio/" + clipName);
            cache[clipName] = clip;
            if (clip == null) Debug.LogWarning($"[Audio] No encuentro 'Resources/Audio/{clipName}'.");
        }
        if (clip == null) return;

        // Un AudioSource por sonido para poder variar el pitch sin afectar a los demás
        var s = gameObject.AddComponent<AudioSource>();
        s.spatialBlend = 0f;
        s.clip = clip;
        s.volume = volume * Volume;
        s.pitch = pitch;
        s.ignoreListenerPause = true;
        s.Play();
        Destroy(s, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
    }
}
