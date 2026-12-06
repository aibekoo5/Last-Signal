using UnityEngine;
using UnityEngine.SceneManagement;

// The order is the order of the clips in the AudioManager prefab. Add new sounds at the end.
public enum Sfx { Shoot, Hit, Explode, Hurt, Part, Battery, Tool, Medkit, Click, EnemyShoot, Dash, Repair, Win, Lose }

/// <summary>Plays all music and sounds. One object, created by GameBootstrap, lives in every scene.</summary>
public class AudioManager : MonoBehaviour
{
    private const string MutedKey = "muted";

    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip menuMusic;
    [SerializeField] private AudioClip levelMusic;
    [SerializeField] private AudioClip[] clips;

    private static AudioManager instance;

    public static bool Muted
    {
        get => PlayerPrefs.GetInt(MutedKey, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(MutedKey, value ? 1 : 0);
            PlayerPrefs.Save();
            AudioListener.volume = value ? 0f : 1f;
        }
    }

    public static void Play(Sfx sound)
    {
        if (instance != null) instance.sfxSource.PlayOneShot(instance.clips[(int)sound]);
    }

    private void Awake()
    {
        instance = this;
        DontDestroyOnLoad(gameObject);
        AudioListener.volume = Muted ? 0f : 1f;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        GameManager.StateChanged += OnStateChanged;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        GameManager.StateChanged -= OnStateChanged;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AudioClip music = SceneLoader.CurrentLevel > 0 ? levelMusic : menuMusic;
        if (musicSource.clip == music && musicSource.isPlaying) return;
        musicSource.clip = music;
        musicSource.Play();
    }

    private void OnStateChanged(GameState state)
    {
        if (state == GameState.Playing) musicSource.UnPause();
        else musicSource.Pause();

        if (state == GameState.Won) Play(Sfx.Win);
        if (state == GameState.Lost) Play(Sfx.Lose);
    }
}
