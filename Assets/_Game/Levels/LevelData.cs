using UnityEngine;

/// <summary>Numbers and texts of one level. The positions of objects are in the level map.</summary>
[CreateAssetMenu(menuName = "Last Signal/Level Data")]
public class LevelData : ScriptableObject
{
    public int number = 1;
    public string title = "Valley";
    [TextArea] public string story;

    [Header("Balance")]
    public float enemySpeedMultiplier = 1f;
    [Tooltip("Total parts in the level, shown on the Win screen.")]
    public int parts = 20;
}
