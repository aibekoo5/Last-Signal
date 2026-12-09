# Balance

Where the numbers live: `Data/PlayerConfig`, `Data/EnemyConfig_*`, `Data/LevelData_1..3`, and the maps in `Levels/Maps`.
`Tools/gen_levels.py` stops with an error if an item is missing, a tool is not in a building or something cannot be reached.

## Levels

| Value | 1 · Valley | 2 · Pine Forest | 3 · Radio Tower |
|---|---|---|---|
| Map size (tiles) | 84 × 58 | 98 × 68 | 112 × 76 |
| Ruined buildings | 5 | 6 | 7 |
| Guard Robots | 12 | 10 | 13 |
| Heavy Robots | 0 | 2 | 3 |
| Drones | 0 | 8 | 10 |
| Big Drone | 0 | 0 | 1 |
| Buildings with electric traps | 0 | 3 | 3 |
| Trees in the field | 46 | 80 | 70 |
| Tools | 4 | 4 | 4 |
| Parts | 20 | 30 | 40 |
| Batteries | 3 | 3 | 3 |
| First-aid kits (2 hearts each) | 3 | 5 | 7 |
| Enemy speed multiplier | 1.0 | 1.05 | 1.15 |
| Test bot: time, shortest way to the items | 79 s | 107 s | 161 s |
| Test bot: hits taken (it does not dodge, varies from run to run) | 8–10 | 13–17 | 33–34 |
| Time of a real player | to measure | to measure | to measure |

The bot knows the map and skips most parts, so a real player needs longer.

## Enemies

| Value | Guard Robot | Heavy Robot | Drone | Big Drone |
|---|---|---|---|---|
| Health (shots) | 6 | 16 | 4 | 60 |
| Walk / chase speed | 1.5 / 4 | 1.2 / 2.8 | 1.8 / 3.2 | 1.5 / 2.8 |
| Detect / lose range | 7 / 10 | 7 / 10 | 8 / 12 | 10 / 16 |
| Attack range | 2.8 | 3.5 | 7 | 9 |
| Warning before the attack | 0.35 s | 0.5 s | 0.4 s | 0.6 s |
| Attack | Dash, speed 10 | 3 dashes, speed 11 | 3 bullets, speed 6, aims ahead | 4 turning rings of 12 bullets, speed 4.5 |
| Stands still after it | 0.4 s | 0.8 s | 0.2 s | 0.6 s |
| Cooldown | 0.8 s | 1 s | 1.4 s | 1.2 s |
| Rage below | – | 40% | – | 50% |
| Damage of one attack or bullet (hearts) | 1 | 1 | 1 | 1 |
| Points | 50 | 150 | 80 | 300 |

Speeds are multiplied by the enemy speed multiplier of the level.

## Player

Speed 5, so the player can outrun every enemy but not a dash. 4 shots per second: a Guard Robot falls in 1.5 s, a Drone in 1 s, a Heavy Robot in 4 s, the Big Drone in 15 s of steady fire.

**Too hard or too easy?** Change `health`, `cooldown` and `bulletSpeed` in `EnemyConfig_*` first, or `hearts` in `PlayerConfig`. They work at once, no code and no rebuild of the levels (the HUD is built for 5 hearts).
