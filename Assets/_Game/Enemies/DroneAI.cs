using System.Collections;
using UnityEngine;

/// <summary>
/// Drone: keeps its distance and shoots. How many bullets, how wide and how often is in EnemyConfig,
/// so the Big Drone is the same script with another asset.
/// </summary>
public class DroneAI : EnemyBase
{
    [SerializeField] private Projectile bulletPrefab;
    [SerializeField] private LayerMask playerMask;

    protected override IEnumerator Attack()
    {
        for (int shot = 0; shot < config.shotsInRow; shot++)
        {
            Shoot(config.turnPerShot * shot);
            yield return new WaitForSeconds(config.timeBetweenShots);
        }
    }

    private void Shoot(float turn)
    {
        AudioManager.Play(Sfx.EnemyShoot);
        Vector2 aim = PlayerCenter - Center;
        if (config.leadsTarget)
        {
            float flightTime = aim.magnitude / (config.bulletSpeed * SpeedMultiplier);
            aim += PlayerVelocity * flightTime;
        }

        // A full circle has no last bullet: it would fly exactly over the first one.
        int gaps = config.spreadAngle >= 360f ? config.bullets : Mathf.Max(1, config.bullets - 1);
        for (int i = 0; i < config.bullets; i++)
        {
            float angle = config.bullets == 1 ? 0f : -config.spreadAngle / 2f + config.spreadAngle * i / gaps;
            Vector2 direction = Quaternion.Euler(0f, 0f, angle + turn) * aim;
            ProjectilePool.Instance.Fire(bulletPrefab, Center, direction, config.bulletSpeed * SpeedMultiplier,
                config.attackRange * 1.5f, config.damage, playerMask);
        }
    }
}
