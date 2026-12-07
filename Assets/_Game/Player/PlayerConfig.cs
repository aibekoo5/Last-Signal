using UnityEngine;

/// <summary>Every number of the player. Change them in Data/PlayerConfig.asset, not in code.</summary>
[CreateAssetMenu(menuName = "Last Signal/Player Config")]
public class PlayerConfig : ScriptableObject
{
    [Header("Movement")]
    public float runSpeed = 5f;
    [Tooltip("How fast the speed changes, units per second squared. Also used for braking.")]
    public float acceleration = 45f;

    [Header("Blaster")]
    public float shotsPerSecond = 4f;
    public int damage = 1;
    public float bulletSpeed = 13f;
    public float bulletRange = 8f;
    [Tooltip("The blaster turns to the nearest visible enemy within this distance.")]
    public float autoAimRange = 5.5f;

    [Header("Health")]
    public int hearts = 5;
    public float invincibility = 1f;
    public float knockback = 8f;
    [Tooltip("The player cannot steer for this long after a hit.")]
    public float knockbackTime = 0.15f;
}
