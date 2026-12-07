using UnityEngine;

/// <summary>Movement in all directions and the look of the player.</summary>
[RequireComponent(typeof(Rigidbody2D), typeof(PlayerShooter))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private PlayerConfig config;

    [Header("Look")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private SpriteAnimator animator;
    [SerializeField] private Sprite[] idleDown;
    [SerializeField] private Sprite[] idleUp;
    [SerializeField] private Sprite[] idleSide;
    [SerializeField] private Sprite[] walkDown;
    [SerializeField] private Sprite[] walkUp;
    [SerializeField] private Sprite[] walkSide;

    private Rigidbody2D body;
    private PlayerShooter shooter;
    private float knockbackTimer;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        shooter = GetComponent<PlayerShooter>();
    }

    private void FixedUpdate()
    {
        knockbackTimer -= Time.fixedDeltaTime;
        if (knockbackTimer > 0f) return;

        Vector2 target = TouchInput.Instance.Move * config.runSpeed;
        body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, target, config.acceleration * Time.fixedDeltaTime);
    }

    /// <summary>Pushes the player away from the attacker. Called by PlayerHealth.</summary>
    public void Knockback(Vector2 from)
    {
        body.linearVelocity = ((Vector2)transform.position - from).normalized * config.knockback;
        knockbackTimer = config.knockbackTime;
    }

    private void Update()
    {
        // The hero looks where the blaster looks, even when walking backwards.
        Vector2 look = shooter.AimDirection;
        bool walking = TouchInput.Instance.Move != Vector2.zero;
        bool side = Mathf.Abs(look.x) >= Mathf.Abs(look.y);

        if (side) animator.Play(walking ? walkSide : idleSide, walking ? 9f : 2f);
        else if (look.y > 0f) animator.Play(walking ? walkUp : idleUp, walking ? 9f : 2f);
        else animator.Play(walking ? walkDown : idleDown, walking ? 9f : 2f);

        spriteRenderer.flipX = side && look.x < 0f;
    }
}
