using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Reuses bullets instead of creating and destroying them. Creating many objects per second
/// makes garbage, and cleaning it up causes frame drops on a phone. One pool in every level scene.
/// </summary>
public class ProjectilePool : MonoBehaviour
{
    public static ProjectilePool Instance { get; private set; }

    // One pool for every bullet prefab (player, enemy).
    private readonly Dictionary<Projectile, ObjectPool<Projectile>> pools = new();

    private void Awake() => Instance = this;

    public void Fire(Projectile prefab, Vector2 from, Vector2 direction, float speed, float range, int damage, LayerMask targets)
    {
        if (!pools.TryGetValue(prefab, out ObjectPool<Projectile> pool))
        {
            pool = new ObjectPool<Projectile>(
                createFunc: () => Instantiate(prefab, transform),
                actionOnGet: bullet => bullet.gameObject.SetActive(true),
                actionOnRelease: bullet => bullet.gameObject.SetActive(false),
                actionOnDestroy: bullet => Destroy(bullet.gameObject),
                defaultCapacity: 16, maxSize: 100);
            pools[prefab] = pool;
        }

        Projectile projectile = pool.Get();
        projectile.transform.position = from;
        projectile.Launch(direction, speed, range, damage, targets, pool.Release);
    }
}
