using System;
using UnityEngine;

/// <summary>A bullet of the player or of an enemy. Get one from ProjectilePool, never Instantiate it.</summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class Projectile : MonoBehaviour
{
    [SerializeField] private LayerMask wallMask;
    [SerializeField] private GameObject hitEffect;

    private Rigidbody2D body;
    private LayerMask targetMask;
    private int damage;
    private float timeLeft;
    private Action<Projectile> release;
    private bool flying;

    private void Awake() => body = GetComponent<Rigidbody2D>();

    public void Launch(Vector2 direction, float speed, float range, int damage, LayerMask targetMask, Action<Projectile> release)
    {
        (this.damage, this.targetMask, this.release) = (damage, targetMask, release);
        timeLeft = range / speed;
        flying = true;
        body.linearVelocity = direction.normalized * speed;
        transform.right = direction;
    }

    private void Update()
    {
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f) Finish();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!flying) return; // it can touch two colliders in one step, only the first one counts

        int layer = 1 << other.gameObject.layer;
        bool target = (targetMask & layer) != 0;
        if (!target && (wallMask & layer) == 0) return;

        if (target && other.TryGetComponent(out IDamageable victim)) victim.TakeDamage(damage, transform.position);
        Instantiate(hitEffect, transform.position, Quaternion.identity);
        Finish();
    }

    private void Finish()
    {
        if (!flying) return;
        flying = false;
        release(this);
    }
}
