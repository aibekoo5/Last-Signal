# Enemy states

`EnemyBase` owns the states, patrol and chase. `RobotAI` and `DroneAI` only describe the attack.

```mermaid
stateDiagram-v2
    [*] --> Patrol
    Patrol --> Chase: player within detectRange and visible
    Patrol --> Chase: hit by a bullet, or called by another enemy
    Chase --> Patrol: player beyond loseRange, or not found at the last seen place
    Chase --> Attack: player within attackRange and visible, cooldown is over
    Attack --> Chase: attack finished + recoverTime
    Patrol --> Dead: health = 0
    Chase --> Dead: health = 0
    Attack --> Dead: health = 0
    Dead --> [*]: after 0.5 s
```

| State | Guard Robot and Heavy Robot | Drone and Big Drone |
|---|---|---|
| Patrol | Walks to random points within `patrolDistance` of its start | The same |
| Chase | Runs to the player | Comes to `keepDistance`, then circles around the player, steps back if the player is too close |
| Attack | Blinks for `attackWarning`, then dashes `dashes` times for `dashTime`. The direction is fixed before the dash, so it can be dodged. After a hit the attack ends | Blinks, then fires `shotsInRow` times, `bullets` at once over `spreadAngle`. With `leadsTarget` it aims ahead of a moving player |
| Dead | Broken sprite, gives `points` | The same |

**Visible** means that a line from the enemy to the player does not cross the `Wall` layer.

**Calling others:** the first enemy that notices the player calls `Hear()` on every enemy within `alertRange`. The called ones do not call further, so the whole level never wakes up at once.

**Rage:** below `rageBelow` of its health an enemy turns red, and its warning, recovery and cooldown become twice as short.

**Going around obstacles:** before every step the enemy checks the straight direction with a circle cast. If it is blocked, it tries 35°, 70° and 105° to both sides and takes the first free one. This is not full path finding: in a deep dead end the enemy gives up and returns to Patrol.

Select an enemy in the scene to see its ranges: yellow = detect, red = attack, cyan = alert, grey = lose.
