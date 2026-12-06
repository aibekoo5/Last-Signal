using System;
using UnityEngine;

public enum GameState { Playing, Paused, Won, Lost }

/// <summary>
/// Owns the state of the running level. Put one in every level scene.
/// Screens listen to StateChanged and show or hide themselves.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public static event Action<GameState> StateChanged;

    public GameState State { get; private set; } = GameState.Playing;

    /// <summary>Set by the level from its LevelData, read by every enemy.</summary>
    public float EnemySpeedMultiplier { get; set; } = 1f;

    /// <summary>Set by the level from its LevelData, shown on the Win screen.</summary>
    public int PartsInLevel { get; set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Second GameManager in the scene was removed.", this);
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Time.timeScale = 1f;
    }

    private void OnEnable()
    {
        GameEvents.PlayerDied += OnPlayerDied;
        GameEvents.LevelCompleted += OnLevelCompleted;
    }

    private void OnDisable()
    {
        GameEvents.PlayerDied -= OnPlayerDied;
        GameEvents.LevelCompleted -= OnLevelCompleted;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        Instance = null;
        Time.timeScale = 1f;
    }

    // A phone call or the Home button must not cost the player a heart.
    private void OnApplicationPause(bool paused)
    {
        if (paused) Pause();
    }

    public void Pause()
    {
        if (State == GameState.Playing) SetState(GameState.Paused);
    }

    public void Resume()
    {
        if (State == GameState.Paused) SetState(GameState.Playing);
    }

    // Won and Lost are final: whichever comes first wins, the other is ignored.
    private void OnPlayerDied()
    {
        if (State == GameState.Playing) SetState(GameState.Lost);
    }

    private void OnLevelCompleted()
    {
        if (State == GameState.Playing) SetState(GameState.Won);
    }

    private void SetState(GameState next)
    {
        State = next;
        // Everything except Playing freezes physics and animations behind the open screen.
        Time.timeScale = next == GameState.Playing ? 1f : 0f;
        StateChanged?.Invoke(next);
    }

    // See GameEvents.ResetEvents: statics survive between Play Mode runs.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        StateChanged = null;
    }
}
