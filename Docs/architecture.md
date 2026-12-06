# Architecture: every script

Parts A, B and C know only Core. They never call each other.

```mermaid
flowchart LR
    subgraph A [A · Player]
        TouchInput --> PlayerController
        TouchInput --> PlayerShooter
        PlayerShooter --> PlayerController
        PlayerHealth --> PlayerController
    end
    subgraph B [B · Enemies]
        RobotAI --> EnemyBase
        DroneAI --> EnemyBase
    end
    subgraph C [C · Levels]
        Objects["Collectible · RepairStation"] --> LevelManager
    end
    PlayerShooter --> ProjectilePool
    DroneAI --> ProjectilePool
    ProjectilePool -->|IDamageable| EnemyBase
    ProjectilePool -->|IDamageable| PlayerHealth
    EnemyBase -->|IDamageable, on touch| PlayerHealth
    GameEvents -->|MedkitCollected| PlayerHealth
    PlayerHealth -->|PlayerHealthChanged, PlayerDied| GameEvents
    EnemyBase -->|EnemyDefeated| GameEvents
    LevelManager -->|PartCollected, BatteryCollected, ToolCollected, LevelCompleted| GameEvents
    LevelManager --> SaveSystem
    GameEvents --> HUD
    GameEvents --> GameManager
    GameEvents --> WinLoseScreen
    GameManager -->|StateChanged| PauseMenu
    GameManager -->|StateChanged| WinLoseScreen
    GameManager -->|StateChanged| AudioManager
```

## Core (shared)

| Script | Who calls it | What it does |
|---|---|---|
| `GameBootstrap` | Unity, once at launch | Sets 60 FPS, creates `AudioManager` |
| `GameEvents` | Everyone | Static events between the parts |
| `GameManager` | `GameEvents`, HUD, PauseMenu | State Playing / Paused / Won / Lost, stops time, pauses when the app is minimised |
| `SceneLoader` | All screens | The only place with scene names |
| `SaveSystem` | LevelManager, LevelSelect, MainMenu | Unlocked level and stars as JSON in PlayerPrefs. A broken save starts a new game |
| `AudioManager` | Everyone, `AudioManager.Play(Sfx.Shoot)` | Music, sounds, mute |
| `ProjectilePool` | PlayerShooter, DroneAI | Keeps used bullets and gives them out again, so nothing is created during a fight |
| `Projectile` | ProjectilePool | Flies, stops at walls, calls `TakeDamage` on its target |
| `IDamageable` | Player and enemies | `TakeDamage(amount, from)` |
| `SpriteAnimator` | Player, enemies, items | Shows sprites one after another |

## A · Player

| Script | Who calls it | What it changes |
|---|---|---|
| `PlayerConfig` | Read by the player scripts | Nothing, only numbers |
| `Joystick` | Unity touch events | `Value`: direction and strength |
| `HoldButton` | Unity touch events | `Held` |
| `TouchInput` | Reads Joystick, HoldButton and the keyboard | `Move`, `Fire` |
| `PlayerController` | Unity physics step; `Knockback` by PlayerHealth | Speed of the Rigidbody2D, the animation |
| `PlayerShooter` | Unity, every frame | `AimDirection`, turns the blaster, fires bullets |
| `PlayerHealth` | Enemies, bullets and traps through `IDamageable`; `MedkitCollected` | Hearts, invincibility; raises the events |
| `HUD` | `GameEvents` | Hearts, tools, parts and batteries on the screen |

## B · Enemies

| Script | Who calls it | What it changes |
|---|---|---|
| `EnemyConfig` | Read by the enemy scripts | Nothing, only numbers |
| `EnemyBase` | Unity physics step; `TakeDamage` by bullets | State, health, movement around obstacles; calls other enemies; hurts the player on touch |
| `RobotAI` | `EnemyBase.Attack` | Dashes in a straight line, once or several times |
| `DroneAI` | `EnemyBase.Attack` | Fires bullets: how many and how wide is in EnemyConfig |
| `PauseMenu`, `WinLoseScreen` | `GameManager.StateChanged` | Show the panel; buttons call `SceneLoader` |

## C · Levels

| Script | Who calls it | What it changes |
|---|---|---|
| `LevelData` | Read by LevelManager, LevelIntro | Nothing, only numbers and texts |
| `LevelManager` | All level objects | Counts items and tools left, saves at the end |
| `Collectible` | The player touches it | Calls LevelManager, or `MedkitCollected` |
| `RepairStation` | The player stands near | Checks the tools and the guard, then `LevelManager.Complete()` |
| `ElectricTrap` | The player stands on it | Hurts through `IDamageable` while it is active |
| `FloatingItem` | Unity, every frame | Moves a tool up and down, turns the light behind it |
| `ObjectiveArrow` | Unity, every frame | Turns to the nearest tool or the station |
| `TutorialSign`, `LevelIntro` | Unity | Show texts |
| `LevelSelect`, `LevelButton` | MainMenu | Show locks and stars from SaveSystem |

## Where is the data on the phone?

`SaveSystem` writes one JSON string with the key `save` to PlayerPrefs. On Android this is the file
`/data/data/com.lastsignal.game/shared_prefs/com.lastsignal.game.v2.playerprefs.xml`.
If it is missing or broken, the game starts from level 1 and does not crash. The game has no ads and sends nothing to the internet.
