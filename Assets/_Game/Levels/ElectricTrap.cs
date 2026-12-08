using UnityEngine;

/// <summary>A broken cable: safe, then it sparks as a warning, then it hurts. Again and again.</summary>
public class ElectricTrap : MonoBehaviour
{
    [SerializeField] private float safeTime = 1.6f;
    [SerializeField] private float warningTime = 0.6f;
    [SerializeField] private float activeTime = 1.2f;
    [SerializeField] private int damage = 1;

    [SerializeField] private SpriteAnimator animator;
    [SerializeField] private Sprite[] safeFrames;
    [SerializeField] private Sprite[] warningFrames;
    [SerializeField] private Sprite[] activeFrames;

    private float time;
    private bool active;

    // Neighbouring traps work in turns, so there is always a way through.
    private void Start() => time = (transform.position.x + transform.position.y) * 0.7f;

    private void Update()
    {
        time += Time.deltaTime;
        float phase = time % (safeTime + warningTime + activeTime);

        active = phase > safeTime + warningTime;
        animator.Play(active ? activeFrames : phase > safeTime ? warningFrames : safeFrames, 12f);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!active || !other.CompareTag("Player") || !other.TryGetComponent(out IDamageable player)) return;

        player.TakeDamage(damage, transform.position);
    }
}
