using System;
using UnityEngine;

/// <summary>The tools needed to repair the station at the end of a level.</summary>
public enum ToolType { Wrench, Hammer, Gear, Cable }

/// <summary>
/// The only channel between the Player, Enemies, Levels and UI parts.
/// Subscribe in OnEnable, unsubscribe in OnDisable.
/// C# lets only the declaring class invoke an event, so other scripts call the Raise methods.
/// </summary>
public static class GameEvents
{
    /// <summary>The player has no hearts left.</summary>
    public static event Action PlayerDied;

    /// <summary>The player repaired the station.</summary>
    public static event Action LevelCompleted;

    /// <summary>A part was collected. Argument: total parts collected in this level.</summary>
    public static event Action<int> PartCollected;

    /// <summary>A hidden battery was collected. Argument: total batteries collected in this level.</summary>
    public static event Action<int> BatteryCollected;

    /// <summary>A repair tool was collected.</summary>
    public static event Action<ToolType> ToolCollected;

    /// <summary>A first-aid kit was collected. Argument: hearts it restores.</summary>
    public static event Action<int> MedkitCollected;

    /// <summary>An enemy was destroyed. Argument: points for it.</summary>
    public static event Action<int> EnemyDefeated;

    /// <summary>Hearts changed. Argument: current hearts.</summary>
    public static event Action<int> PlayerHealthChanged;

    public static void RaisePlayerDied() => PlayerDied?.Invoke();
    public static void RaiseLevelCompleted() => LevelCompleted?.Invoke();
    public static void RaisePartCollected(int total) => PartCollected?.Invoke(total);
    public static void RaiseBatteryCollected(int total) => BatteryCollected?.Invoke(total);
    public static void RaiseToolCollected(ToolType tool) => ToolCollected?.Invoke(tool);
    public static void RaiseMedkitCollected(int hearts) => MedkitCollected?.Invoke(hearts);
    public static void RaiseEnemyDefeated(int points) => EnemyDefeated?.Invoke(points);
    public static void RaisePlayerHealthChanged(int hp) => PlayerHealthChanged?.Invoke(hp);

    // The project enters Play Mode without a domain reload, so static events would keep
    // subscribers from the previous run. Clear them before each run.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetEvents()
    {
        PlayerDied = null;
        LevelCompleted = null;
        PartCollected = null;
        BatteryCollected = null;
        ToolCollected = null;
        MedkitCollected = null;
        EnemyDefeated = null;
        PlayerHealthChanged = null;
    }
}
