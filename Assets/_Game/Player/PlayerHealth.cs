using System.Collections;
using UnityEngine;

/// <summary>Hearts of the player: damage, invincibility, healing and death.</summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private PlayerConfig config;
    [SerializeField] private SpriteRenderer spriteRenderer;

    private PlayerController controller;
    private int hearts;
    private bool invincible;

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        hearts = config.hearts;
    }

    private void OnEnable() => GameEvents.MedkitCollected += Heal;
    private void OnDisable() => GameEvents.MedkitCollected -= Heal;

    // Start, not Awake: by now the HUD has subscribed in its OnEnable.
    private void Start() => GameEvents.RaisePlayerHealthChanged(hearts);

    public void TakeDamage(int amount, Vector2 from)
    {
        if (invincible || hearts <= 0) return;

        hearts = Mathf.Max(0, hearts - amount);
        GameEvents.RaisePlayerHealthChanged(hearts);
        AudioManager.Play(Sfx.Hurt);

        if (hearts == 0)
        {
            GameEvents.RaisePlayerDied();
            return;
        }

        controller.Knockback(from);
        StartCoroutine(Blink());
    }

    private void Heal(int amount)
    {
        hearts = Mathf.Min(config.hearts, hearts + amount);
        GameEvents.RaisePlayerHealthChanged(hearts);
    }

    private IEnumerator Blink()
    {
        invincible = true;
        for (float time = 0f; time < config.invincibility; time += 0.1f)
        {
            spriteRenderer.enabled = !spriteRenderer.enabled;
            yield return new WaitForSeconds(0.1f);
        }
        spriteRenderer.enabled = true;
        invincible = false;
    }
}
