using UnityEngine;

/// <summary>
/// Aims and fires the blaster. With an enemy in sight it aims by itself, because aiming
/// with a second stick is hard on a phone. Without one it fires where the player walks.
/// </summary>
public class PlayerShooter : MonoBehaviour
{
    [SerializeField] private PlayerConfig config;
    [SerializeField] private Projectile bulletPrefab;
    [SerializeField] private LayerMask enemyMask;
    [SerializeField] private LayerMask wallMask;
    [Tooltip("Turns around the player. The bullets start at its tip.")]
    [SerializeField] private Transform gun;
    [SerializeField] private SpriteRenderer gunRenderer;
    [SerializeField] private Transform muzzle;

    private const float BulletRadius = 0.16f;

    public Vector2 AimDirection { get; private set; } = Vector2.down;

    private float cooldown;

    private void Update()
    {
        Aim();

        cooldown -= Time.deltaTime;
        if (!TouchInput.Instance.Fire || cooldown > 0f) return;

        cooldown = 1f / config.shotsPerSecond;
        AudioManager.Play(Sfx.Shoot);
        ProjectilePool.Instance.Fire(bulletPrefab, muzzle.position, AimDirection, config.bulletSpeed,
            config.bulletRange, config.damage, enemyMask);
    }

    private void Aim()
    {
        Vector2 move = TouchInput.Instance.Move;
        if (FindTarget(out Vector2 target)) AimDirection = (target - (Vector2)gun.position).normalized;
        else if (move != Vector2.zero) AimDirection = move.normalized;

        gun.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(AimDirection.y, AimDirection.x) * Mathf.Rad2Deg);
        gunRenderer.flipY = AimDirection.x < 0f;                       // otherwise the gun is upside down on the left
        gunRenderer.sortingOrder = AimDirection.y > 0.5f ? 4 : 6;      // behind the hero when he looks up
    }

    private bool FindTarget(out Vector2 target)
    {
        target = default;
        float best = float.MaxValue;
        foreach (Collider2D enemy in Physics2D.OverlapCircleAll(gun.position, config.autoAimRange, enemyMask))
        {
            Vector2 center = enemy.bounds.center;
            float distance = Vector2.Distance(gun.position, center);
            if (distance >= best) continue;
            // A circle, not a line: the bullet has a width and must pass the corners too.
            if (Physics2D.CircleCast(gun.position, BulletRadius, center - (Vector2)gun.position, distance, wallMask)) continue;
            best = distance;
            target = center;
        }
        return best < float.MaxValue;
    }
}
