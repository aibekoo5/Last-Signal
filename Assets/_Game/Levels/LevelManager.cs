using System;
using UnityEngine;

/// <summary>Runs one level: applies LevelData, counts what was collected and saves the result.</summary>
public class LevelManager : MonoBehaviour
{
    [SerializeField] private LevelData data;

    public static LevelManager Instance { get; private set; }

    public LevelData Data => data;
    public int ToolsLeft { get; private set; } = Enum.GetValues(typeof(ToolType)).Length;

    private int parts;
    private int batteries;

    private void Awake() => Instance = this;

    private void Start()
    {
        GameManager.Instance.EnemySpeedMultiplier = data.enemySpeedMultiplier;
        GameManager.Instance.PartsInLevel = data.parts;
    }

    public void AddPart() => GameEvents.RaisePartCollected(++parts);

    public void AddBattery() => GameEvents.RaiseBatteryCollected(++batteries);

    public void AddTool(ToolType tool)
    {
        ToolsLeft--;
        GameEvents.RaiseToolCollected(tool);
    }

    public void Complete()
    {
        // Save first: the menu reads the saved stars.
        SaveSystem.CompleteLevel(data.number, batteries);
        GameEvents.RaiseLevelCompleted();
    }
}
