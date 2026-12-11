using UnityEngine;

/// <summary>Every number of one enemy type. A new enemy type = a new asset, no new code.</summary>
[CreateAssetMenu(menuName = "Last Signal/Enemy Config")]
public class EnemyConfig : ScriptableObject
{
    [Header("Health")]
    public int health = 5;

    [Header("Patrol and chase")]
    public float walkSpeed = 1.5f;
    public float chaseSpeed = 3.8f;
    [Tooltip("How far from the start point the enemy wanders.")]
    public float patrolDistance = 3f;
    public float detectRange = 6f;
    public float loseRange = 10f;
    [Tooltip("An enemy that sees the player calls all the others within this distance.")]
    public float alertRange = 7f;
    [Tooltip("The enemy stays this far from the player and moves sideways. 0 for melee enemies.")]
    public float keepDistance = 0f;

    [Header("Attack")]
    public float attackRange = 2.6f;
    [Tooltip("The enemy blinks for this long before the attack, so the player can react.")]
    public float attackWarning = 0.4f;
    [Tooltip("The enemy stands still for this long after an attack: the best moment to shoot it.")]
    public float recoverTime = 0.4f;
    [Tooltip("Time after an attack until the next one. The enemy moves during it.")]
    public float cooldown = 1f;
    public int damage = 1;
    [Tooltip("After touching the player the enemy cannot hurt by touch again for this long.")]
    public float touchPause = 2f;

    [Header("Dash (robots)")]
    [Tooltip("Dashes in one attack. It aims again before each one.")]
    public int dashes = 1;
    public float timeBetweenDashes = 0.25f;
    public float dashSpeed = 9f;
    public float dashTime = 0.35f;

    [Header("Shooting (drones)")]
    [Tooltip("Bullets in one shot, spread evenly over the angle. 360 = in all directions.")]
    public int bullets = 1;
    public float spreadAngle = 0f;
    public int shotsInRow = 1;
    public float timeBetweenShots = 0.3f;
    public float bulletSpeed = 5f;
    [Tooltip("Turns every next shot by this angle, so a safe place does not stay safe.")]
    public float turnPerShot = 0f;
    [Tooltip("Aims where the player will be, not where the player is now.")]
    public bool leadsTarget = false;

    [Header("Rage")]
    [Tooltip("Below this part of its health the enemy attacks twice as often. 0 = never.")]
    [Range(0f, 1f)] public float rageBelow = 0f;

    [Header("Reward")]
    public int points = 50;
}
