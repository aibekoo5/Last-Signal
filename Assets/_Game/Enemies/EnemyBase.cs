using System.Collections;
using UnityEngine;

/// <summary>
/// The state machine shared by all enemies: Patrol -> Chase -> Attack -> Chase, and Dead from any state.
/// RobotAI and DroneAI only describe the attack.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public abstract class EnemyBase : MonoBehaviour, IDamageable
{
    private const float DeathTime = 0.5f;
    private const float FlashTime = 0.08f;

    // Directions to try when the straight way is blocked, degrees.
    private static readonly float[] Detours = { 0f, 35f, -35f, 70f, -70f, 105f, -105f };

    [SerializeField] protected EnemyConfig config;
    [SerializeField] protected LayerMask wallMask;

    [Header("Look")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] protected SpriteAnimator animator;
    [SerializeField] protected Sprite[] moveFrames;
    [SerializeField] protected Sprite[] warningFrames;
    [SerializeField] protected Sprite[] attackFrames;
    [SerializeField] private Sprite[] deadFrames;
    [SerializeField] private GameObject deathEffect;
    [SerializeField] private GameObject healthBar;
    [SerializeField] private Transform healthFill;

    public EnemyState State { get; private set; } = EnemyState.Patrol;

    /// <summary>The enemy has already touched the player during this attack.</summary>
    protected bool HitPlayer { get; private set; }
    protected Rigidbody2D Body { get; private set; }
    protected Transform Player { get; private set; }
    protected Vector2 PlayerVelocity => playerBody.linearVelocity;

    protected Vector2 Center => shape.bounds.center;
    protected Vector2 PlayerCenter => (Vector2)Player.position + Vector2.up * 0.5f;
    protected float SpeedMultiplier => GameManager.Instance != null ? GameManager.Instance.EnemySpeedMultiplier : 1f;

    private Rigidbody2D playerBody;
    private Collider2D shape;
    private int health;
    private Vector2 startPoint;
    private Vector2 patrolTarget;
    private float patrolTimer;
    private Vector2 lastSeen;
    private float cooldownTimer;
    private float nextTouchTime;
    private float strafeSide = 1f;
    private float strafeTimer;

    private bool Raging => health <= config.health * config.rageBelow;
    private float TimeScale => Raging ? 0.5f : 1f;
    private Color NormalColor => Raging ? new Color(1f, 0.6f, 0.5f) : Color.white;

    protected abstract IEnumerator Attack();

    private void Awake()
    {
        Body = GetComponent<Rigidbody2D>();
        shape = GetComponent<Collider2D>();
        health = config.health;
        startPoint = patrolTarget = transform.position;
        healthBar.SetActive(false);
    }

    private void Start()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null) return;
        Player = player.transform;
        playerBody = player.GetComponent<Rigidbody2D>();
    }

    private void FixedUpdate()
    {
        if (Player == null) return;

        cooldownTimer -= Time.fixedDeltaTime;
        float distance = Vector2.Distance(Center, PlayerCenter);
        bool visible = distance <= config.loseRange && !Physics2D.Linecast(Center, PlayerCenter, wallMask);
        if (visible) lastSeen = Player.position;

        switch (State)
        {
            case EnemyState.Patrol:
                if (visible && distance <= config.detectRange) NoticePlayer();
                else Patrol();
                break;

            case EnemyState.Chase:
                bool arrived = Vector2.Distance(transform.position, lastSeen) < 0.5f;
                if (distance > config.loseRange || (!visible && arrived)) State = EnemyState.Patrol;
                else if (visible && distance <= config.attackRange && cooldownTimer <= 0f) StartCoroutine(AttackThenRecover());
                else Chase(visible, distance);
                break;

            // Attack and Dead: a coroutine is in charge.
        }
    }

    private void Patrol()
    {
        patrolTimer -= Time.fixedDeltaTime;
        if (patrolTimer <= 0f || Vector2.Distance(transform.position, patrolTarget) < 0.3f)
        {
            patrolTarget = startPoint + Random.insideUnitCircle * config.patrolDistance;
            patrolTimer = Random.Range(1.5f, 3.5f);
        }
        MoveTo(patrolTarget, config.walkSpeed);
        animator.Play(moveFrames, 6f);
    }

    private void Chase(bool visible, float distance)
    {
        animator.Play(moveFrames, 10f);
        if (!visible || distance > config.keepDistance + 1f)
        {
            MoveTo(lastSeen, config.chaseSpeed); // when the player is hidden, everyone goes to the last seen place
            return;
        }

        // Shooters keep their distance and circle around the player, so they are hard to hit.
        strafeTimer -= Time.fixedDeltaTime;
        if (strafeTimer <= 0f)
        {
            strafeSide = Random.value < 0.5f ? -1f : 1f;
            strafeTimer = Random.Range(0.8f, 2f);
        }
        Vector2 away = (Center - PlayerCenter).normalized;
        Vector2 sideways = new Vector2(-away.y, away.x) * strafeSide;
        Vector2 direction = distance < config.keepDistance - 0.5f ? away + sideways * 0.5f : sideways;
        MoveTo((Vector2)transform.position + direction.normalized * 2f, config.chaseSpeed);
    }

    /// <summary>Starts the chase and calls the enemies nearby.</summary>
    private void NoticePlayer()
    {
        State = EnemyState.Chase;
        lastSeen = Player.position;
        foreach (Collider2D other in Physics2D.OverlapCircleAll(Center, config.alertRange, 1 << gameObject.layer))
            if (other.TryGetComponent(out EnemyBase friend)) friend.Hear(lastSeen);
    }

    private void Hear(Vector2 place)
    {
        if (State != EnemyState.Patrol) return;
        lastSeen = place;
        State = EnemyState.Chase;
    }

    private IEnumerator AttackThenRecover()
    {
        State = EnemyState.Attack;
        Body.linearVelocity = Vector2.zero;
        Face(PlayerCenter.x - Center.x);
        animator.Play(warningFrames, 12f);
        yield return new WaitForSeconds(config.attackWarning * TimeScale);

        animator.Play(attackFrames, 12f);
        HitPlayer = false;
        yield return Attack();

        Body.linearVelocity = Vector2.zero;
        animator.Play(moveFrames, 6f);
        yield return new WaitForSeconds(config.recoverTime * TimeScale);
        cooldownTimer = config.cooldown * TimeScale;
        State = EnemyState.Chase;
    }

    public void TakeDamage(int amount, Vector2 from)
    {
        if (State == EnemyState.Dead) return;

        health -= amount;
        healthBar.SetActive(true);
        healthFill.localScale = new Vector3(Mathf.Clamp01((float)health / config.health), 1f, 1f);

        if (health <= 0)
        {
            StopAllCoroutines(); // death interrupts the attack
            StartCoroutine(Die());
            return;
        }

        AudioManager.Play(Sfx.Hit);
        StartCoroutine(Flash());
        if (State == EnemyState.Patrol) NoticePlayer(); // shot from far away: go and look who it was
    }

    private IEnumerator Flash()
    {
        spriteRenderer.color = new Color(1f, 0.45f, 0.45f);
        yield return new WaitForSeconds(FlashTime);
        spriteRenderer.color = NormalColor;
    }

    private IEnumerator Die()
    {
        State = EnemyState.Dead;
        spriteRenderer.color = Color.white;
        healthBar.SetActive(false);
        foreach (Collider2D part in GetComponents<Collider2D>()) part.enabled = false;
        Body.linearVelocity = Vector2.zero;
        animator.Play(deadFrames, 1f);
        AudioManager.Play(Sfx.Explode);
        Instantiate(deathEffect, transform.position + Vector3.up * 0.5f, Quaternion.identity);
        GameEvents.RaiseEnemyDefeated(config.points);
        yield return new WaitForSeconds(DeathTime);
        Destroy(gameObject);
    }

    // Touching an enemy hurts. The solid collider ignores the player, so this is the trigger one.
    private void OnTriggerStay2D(Collider2D other)
    {
        if (State == EnemyState.Dead || Time.time < nextTouchTime || !other.CompareTag("Player")) return;
        if (!other.TryGetComponent(out IDamageable player)) return;

        player.TakeDamage(config.damage, transform.position);
        nextTouchTime = Time.time + config.touchPause;
        HitPlayer = true;
    }

    /// <summary>Walks to the point and goes around trees and walls on the way.</summary>
    private void MoveTo(Vector2 target, float speed)
    {
        Vector2 straight = target - (Vector2)transform.position;
        if (straight.magnitude < 0.1f)
        {
            Body.linearVelocity = Vector2.zero;
            return;
        }

        float look = Mathf.Min(1f, straight.magnitude);
        Vector2 direction = Vector2.zero;
        foreach (float angle in Detours)
        {
            Vector2 option = Quaternion.Euler(0f, 0f, angle) * straight.normalized;
            // Thinner than the body: a circle that already touches a wall would be blocked in every direction.
            if (Physics2D.CircleCast(Center, shape.bounds.extents.x * 0.6f, option, look, wallMask)) continue;
            direction = option;
            break;
        }
        Body.linearVelocity = direction * (speed * SpeedMultiplier);
        Face(direction.x);
    }

    protected void Face(float directionX)
    {
        if (Mathf.Abs(directionX) > 0.05f) spriteRenderer.flipX = directionX < 0f;
    }

    private void OnDrawGizmosSelected()
    {
        if (config == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, config.detectRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, config.attackRange);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, config.alertRange);
        Gizmos.color = Color.grey;
        Gizmos.DrawWireSphere(transform.position, config.loseRange);
    }
}
