using System.Collections;
using UnityEngine;

/// <summary>
/// Guard Robot and Heavy Robot: come close and dash at the player. The damage is done by the touch.
/// One attack takes one heart: after a hit the robot stops.
/// The Heavy Robot is the same script with another EnemyConfig.
/// </summary>
public class RobotAI : EnemyBase
{
    protected override IEnumerator Attack()
    {
        for (int dash = 0; dash < config.dashes && !HitPlayer; dash++)
        {
            if (dash > 0)
            {
                Body.linearVelocity = Vector2.zero;
                yield return new WaitForSeconds(config.timeBetweenDashes);
            }

            // The direction is fixed before the dash, so the player can step aside.
            Vector2 direction = (PlayerCenter - Center).normalized;
            Face(direction.x);
            AudioManager.Play(Sfx.Dash);
            for (float time = 0f; time < config.dashTime && !HitPlayer; time += Time.fixedDeltaTime)
            {
                Body.linearVelocity = direction * (config.dashSpeed * SpeedMultiplier);
                yield return new WaitForFixedUpdate();
            }
        }
    }
}
