using UnityEngine;

/// <summary>Anything that can be hurt: the player and every enemy.</summary>
public interface IDamageable
{
    /// <param name="amount">Damage in hearts / hit points.</param>
    /// <param name="from">World position of the attacker, used for the knockback direction.</param>
    void TakeDamage(int amount, Vector2 from);
}
