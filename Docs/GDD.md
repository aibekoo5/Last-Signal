# Last Signal — 2D Top-Down Shooter (GDD)

Dec 11, 2026 · Aibek

> The first version of this document described a side-view platformer. On 11 December the team changed the game to a top-down shooter. The story, the three parts, the architecture and the plan stayed the same. See [Changes to the original](#changes-to-the-original).

## One-page concept

**Last Signal** is a 2D top-down action game for Android phones. Arman, a young radio amateur, explores 3 levels, shoots faulty robots, finds repair tools and brings broken antennas back to life. This section can be sent to the instructor as the concept.

| | |
|---|---|
| **Title** | Last Signal (Соңғы сигнал) |
| **Genre** | 2D top-down shooter with exploration |
| **Platform** | Android, landscape, Unity 2D |
| **Core loop** | Explore → shoot robots → find 4 tools → repair the antenna at the station → next level |
| **Audience** | Ages 10+, players who like short sessions (one level takes 2–4 minutes) |
| **Game flow** | Menu → Level 1 → Level 2 → Level 3 → Win; if health reaches 0 → Lose screen |
| **Team** | 3 people, captain: Aibek Kemel |

### Who owns what

| Part | Owner | What they make |
|---|---|---|
| **A · Player + controls** | Aibek Kemel | Movement in all directions, blaster with auto-aim, joystick and fire button, health, HUD |
| **B · Enemies + AI** | Akzhol Nurtai | Guard Robot, Heavy Robot, Drone and Big Drone: Patrol → Chase → Attack states, numbers in ScriptableObjects |
| **C · Levels + balance** | Magzhan Kydyrbai | 3 Tilemap levels, tools, repair station, traps, LevelData, balance table |
| **Shared** | Everyone | Core with the bullets, menu, win/lose, build, store page, privacy policy |

## Game world

A thunderstorm broke the radio antennas on the way to the mountain top and left the villages in the valley without a connection. The old robots and drones guarding them are faulty too and attack anyone who comes near. Arman, a 15-year-old radio amateur, sets out with a home-made blaster. Every antenna needs four tools, and they were left in the ruined buildings around it.

| Level | Place | What is new | Difficulty |
|---|---|---|---|
| 1 | Green valley | Walking, shooting, ruins with tools, Guard Robot. Tutorial level | Easy |
| 2 | Snowy pine forest | Drones that shoot, Heavy Robots, electric traps in the ruins | Medium |
| 3 | Autumn mountain top with the radio tower | More of everything. The Big Drone guards the station | Hard |

**Win:** bring the wrench, hammer, gear and cable to the repair station and stay next to it for 2.5 s. After level 3 the "Signal restored!" screen appears.

**Lose:** when all 5 hearts are gone, the "Game over" screen appears with "Restart" and "Menu".

**What the player collects**

| Item | Per level | What it does |
|---|---|---|
| Tools: wrench, hammer, gear, cable | 4 | Needed to repair the antenna. Each one is in a ruined building, with light behind it. A yellow arrow points to the nearest one |
| Parts | 20 / 30 / 40 | Points |
| Batteries | 3 | Stars on the level select screen |
| First-aid kit | 3 / 5 / 7 | Restores 2 hearts |

**Style:** pixel art, bright colours, seen from above. Buildings, trees, rocks, tools and characters are our own; the ground is from the Kenney Tiny series (CC0). The licences are listed in the README.

## A · Player + controls

Arman walks in all directions and shoots. On a phone nobody can aim precisely with a thumb, so the blaster aims by itself and the player decides where to stand and when to fire.

### Movement and shooting

- **Walk in any direction** with acceleration and braking. The diagonal is not faster.
- **Auto-aim:** the blaster turns to the nearest enemy within 5.5 tiles that is not behind a wall. Without a target it points where Arman walks.
- **Fire:** hold the button, 4 shots per second. Bullets stop at walls, trees and crates.
- **Damage:** lose 1 heart, get knocked back, blink and take no damage for 1 s (invincibility).

### Touch controls (on screen)

- Left side: a joystick. It appears where the thumb lands.
- Bottom right: the fire button.
- The keyboard also works in the Unity Editor (WASD or arrows, Space, Esc).

**Camera:** a Cinemachine 2D camera follows the player and stays inside the level bounds (Confiner).

**Numbers in `PlayerConfig` (ScriptableObject):** speed 5, acceleration 45, 4 shots per second, damage 1, bullet speed 13, bullet range 8, auto-aim range 5.5, hearts 5, invincibility 1 s.

**Proof (for Canvas):** a clip of walking and shooting on a phone, and the scripts.

## B · Enemies + AI

All enemies use one shared state machine: Patrol → Chase → Attack, then back. All numbers are in `EnemyConfig` (ScriptableObject), so a new enemy type can be made without writing code.

| Enemy | Levels | Patrol | Chase | Attack | Health |
|---|---|---|---|---|---|
| **Guard Robot** | 1, 2, 3 | Wanders around its start point | Runs to the player | Blinks for 0.35 s, then dashes in a straight line. Step aside! | 6 shots |
| **Heavy Robot** | 2, 3 | The same, slowly | The same, slowly | 3 dashes in a row, aims again before each one. It stops as soon as it hits | 16 shots. The same script as the Guard Robot, another `EnemyConfig` |
| **Drone** | 2, 3 | The same | Keeps a distance of 4.5 tiles and circles around the player | Blinks, then fires 3 bullets to the place where the player will be | 4 shots |
| **Big Drone** (mini-boss) | 3 | The same | Keeps a distance of 4 tiles and circles | Fires 4 rings of 12 bullets, each ring turned by 15° | 60 shots. The same script as the Drone, only another `EnemyConfig` |

**One attack takes one heart:** after a hit a robot stops and cannot hurt by touch for 2 s. **Teamwork:** an enemy that notices the player calls all enemies within 7 tiles. **Rage:** the Heavy Robot below 40% and the Big Drone below 50% of health turn red and attack twice as often.

### State transitions (same for all enemies)

1. **Patrol:** the player is within `detectRange` and visible, the enemy is hit, or another enemy calls it → Chase.
2. **Chase:** the player is within `attackRange` and visible → Attack. The player is beyond `loseRange`, or the enemy has reached the last place where it saw the player → Patrol.
3. **Attack:** when the attack ends, stand still for `recoverTime` → Chase. The next attack is possible after `cooldown`.
4. **Any state:** health reaches 0 → Dead (broken sprite for 0.5 s, then it disappears).

**Proof (for Canvas):** a state diagram and a clip of each enemy.

## C · Levels + balance

Three levels are built with Tilemap from text maps. Every level is an open field with 5–7 ruined buildings, dirt paths between them, irregular groups of trees and rocks, and abandoned machines (excavator, car, pipes, water tower). There are 8 kinds of buildings: cottage, stone ruin, warehouse, shed, bunker, tower, shop and yurt. The storm took their roofs, so the player sees from outside what waits inside. The holes in the walls often give a second way in. The tools are inside, and guards stand in and around them. The numbers are in `LevelData` (ScriptableObject) and in [balance.md](balance.md).

### Level objects (written by C)

- `Collectible`: a part, battery, tool or first-aid kit. `FloatingItem` makes the tools move and shine.
- `RepairStation`: the broken antenna. It checks the tools and the guard, shows the progress and finishes the level.
- `ElectricTrap`: a torn cable, works in turns: safe, warning, dangerous.
- `ObjectiveArrow`: points to the nearest tool, then to the station.
- `TutorialSign`: shows a hint when the player is near.

**Proof (for Canvas):** the balance table and an overview of the three levels (screenshot).

## Shared part: screens and release

This part is nobody's "own part". All three members make it together, and it counts towards the team grade (30).

| Screen / task | Content | Who starts |
|---|---|---|
| MainMenu | "Play", "Levels", "Quit" | A |
| LevelSelect | 3 levels, which are unlocked, and their stars | C |
| HUD | Hearts, tools, parts, batteries, pause button | A |
| Pause | "Resume", "Restart", "Menu" | B |
| Win / Lose | What was collected, "Next level" or "Restart" | B |
| Saving progress | Unlocked levels and stars in `PlayerPrefs` | C |
| Build | Signed AAB + APK, tested on 3 phones | Captain |
| Store page | 512×512 icon, 4+ screenshots, short and full description (PDF draft) | Everyone |
| Privacy policy | One page saying the game collects no personal data (Google Sites or GitHub Pages) | Everyone |
| Slides | PDF, 8–10 slides | Everyone |

The menu and screens can be simple: Unity UI, one font, one colour palette. What matters most is that the game can be played on a phone from the menu to the end without problems.

## Architecture and shared contracts

Each member works only in their own folder, and the parts talk to each other through three shared things only: the `IDamageable` interface, the `GameEvents` events and the `Player` tag. Put these three into `main` on the first day, so there are no conflicts when merging.

```mermaid
flowchart TB
    A["<b>A · Player</b><br/>PlayerController · PlayerShooter<br/>PlayerHealth · TouchInput · HUD"]
    B["<b>B · Enemies</b><br/>EnemyBase · RobotAI · DroneAI<br/>PauseMenu · Win/Lose"]
    C["<b>C · Levels</b><br/>LevelManager · RepairStation<br/>ElectricTrap · Collectible · LevelSelect"]
    Core["<b>Core — written together on day one</b><br/>GameEvents: PlayerDied · PlayerHealthChanged · PartCollected · ToolCollected · LevelCompleted<br/>IDamageable.TakeDamage(amount, from) · Projectile · ProjectilePool<br/>tag Player · layers Wall, Enemy"]
    GM["<b>GameManager</b><br/>Playing / Paused / Won / Lost<br/>SceneLoader"]
    UI["<b>UI screens</b><br/>HUD: hearts, parts<br/>Pause · Win/Lose"]
    Save["<b>SaveSystem</b><br/>Unlocked level, stars<br/>Broken save → defaults"]

    A <-->|damage| B
    A --> Core
    B --> Core
    C --> Core
    Core -->|listens to events| GM
    Core --> UI
    Core --> Save
```

*Game architecture: 3 parts, Core, screens.*

A, B and C never call each other's code directly. Only the player and enemies damage each other, through `IDamageable`; everything else goes through `GameEvents`.

### Folder structure

```text
Assets/_Game/
  Core/      <- shared (day one, together): GameEvents, IDamageable,
                GameManager, SceneLoader, SaveSystem,
                Projectile, ProjectilePool
  Player/    <- A: PlayerController, PlayerShooter, PlayerHealth,
                Joystick, HoldButton, TouchInput, PlayerConfig.cs
  Enemies/   <- B: EnemyBase, EnemyState, RobotAI, DroneAI, EnemyConfig.cs
  Levels/    <- C: LevelData.cs, LevelManager, RepairStation, Collectible,
                FloatingItem, ElectricTrap, ObjectiveArrow, TutorialSign
  UI/        <- shared: MainMenu, HUD, PauseMenu, WinLoseScreen, LevelSelect
  Data/      <- .asset files: PlayerConfig, EnemyConfig_Robot, EnemyConfig_Drone,
                EnemyConfig_BigDrone, LevelData_1..3
  Prefabs/   <- Player.prefab (A), Robot/Drone.prefab (B),
                RepairStation, tools, traps (C)
  Scenes/    <- MainMenu, Level_1, Level_2, Level_3 (C);
                Test_Player (A); Test_Enemies (B)
```

### Shared contracts (all three members agree before changing them)

| Contract | Meaning | Who uses it |
|---|---|---|
| `interface IDamageable { void TakeDamage(int amount, Vector2 from); }` | Anything that takes damage | A (player), B (enemies) |
| `GameEvents.PlayerDied` | Hearts reached 0 | A raises it → GameManager opens the Lose screen |
| `GameEvents.LevelCompleted` | The antenna was repaired | C raises it → Win screen, progress is saved |
| `GameEvents.PartCollected(int total)` | A part was collected | C raises it → HUD updates |
| `GameEvents.ToolCollected(ToolType)`, `BatteryCollected(int)` | A tool or battery was collected | C raises them → HUD updates |
| `GameEvents.MedkitCollected(int hearts)` | A first-aid kit was collected | C raises it → the player heals |
| `GameEvents.EnemyDefeated(int points)` | An enemy was destroyed | B raises it → score on the Win screen |
| `GameEvents.PlayerHealthChanged(int hp)` | Hearts changed | A raises it → HUD updates |
| Tag `Player`, layers `Wall`, `Enemy`, `Player` | Enemies find the player by tag; walls are checked by layer | Everyone |
| `ProjectilePool.Instance.Fire(...)` | Fires a bullet; on a hit it calls `IDamageable.TakeDamage` | A (blaster), B (drones) |

**Unity settings:** Unity 6 LTS or the version used in class (written in the README), 2D URP template, Input System, Cinemachine. Project Settings → Editor: Visible Meta Files, Force Text. A Unity `.gitignore` in the root.

## Git workflow and 3-day plan

The Canvas upload deadline is **13 December, 23:59**. So: build the foundation on day one, make the game fully playable on day two, and keep day three for the release and submission.

### Git rules

1. One repository (GitHub, private). The captain creates it and adds the other two as collaborators.
2. Branches: `feature/player` (A), `feature/enemies` (B), `feature/levels` (C). Nobody pushes directly to `main`; only pull requests.
3. At least one PR a day: you open it, someone else reviews and merges it. After a merge everyone runs `git pull origin main` in their own branch.
4. Keep commits small with clear messages: `Player: add auto-aim`, `Enemies: add drone ring attack`.
5. Two people never edit the same scene (`.unity`) or prefab at the same time.
6. The keystore (`.keystore`, passwords) never goes into the repository; it is in `.gitignore`.
7. Everyone writes in `DECISIONS.md` under their own name: what they asked the AI, where the AI was wrong, what they fixed.

### 3-day plan

| Day | A · Player | B · Enemies | C · Levels | Together |
|---|---|---|---|---|
| **Fri, 11 Dec** | Walking, joystick, PlayerConfig | EnemyBase + states, Guard Robot | Tilemap, Level_1 draft, LevelData, tools, station | Morning: repository, Unity project, Core/ (contracts). Evening: first PRs, concept to the instructor |
| **Sat, 12 Dec** | Blaster, auto-aim, camera, damage, HUD | Drone, Big Drone, death animation, Pause, Win/Lose | Level_2, Level_3, traps, arrow, LevelSelect, saving | Evening: first APK, test on 3 phones, bug list |
| **Sun, 13 Dec** | Bug fixing, video | Bug fixing, diagram, video | Balance test, table, video | By noon: signed AAB + APK, store page, privacy policy, README, slides. By evening: upload to Canvas |

## Prompts for Claude Code

The first version of every part exists. Each member studies their own folder and changes it with prompts like this one:

```text
Read Docs/GDD.md, Docs/architecture.md and CLAUDE.md. I own part "[A · Player / B · Enemies / C · Levels]".
Work only inside my folders from the table in README.md. Do not change Core/ files.
I want to change: [one thing].
Make only this step, tell me how to test it in the Unity Editor, explain in Kazakh how the code works,
and suggest a commit message.
```

### Extra prompts at the end of every session (defense practice)

```text
Explain every script in my part: what calls it, what it changes, and what happens in the
game if I change each number.
Quiz me with 5 questions like at the defense. Also suggest a draft for DECISIONS.md, in my
name, about the places where you were wrong in this session.
```

## Pre-submission checklist

Canvas closes on **13 December at 23:59**. Late work is not accepted, which means no defense and a grade of 0.

### Team (uploaded by the captain)

- [ ] The concept was sent to the instructor and approved
- [ ] The game can be played on a phone from the menu to the end of level 3
- [ ] The signed AAB + APK is installed on 3 phones
- [ ] The store page (PDF) and the privacy policy link are ready
- [ ] README (Unity version, who owns what, licences) and DECISIONS.md
- [ ] Slides PDF, 8–10 slides
- [ ] `TeamName_OR1_Final.zip` is uploaded, with the Git link in the comment
- [ ] No keystore in the repository

### Every member (uploads their own files)

- [ ] My part is in my own commits, merged through pull requests
- [ ] My lines are in DECISIONS.md
- [ ] Proof of my part: clip, diagram or screenshot
- [ ] 2–3 minute video: MP4, in English, my own voice, a file and not a link
- [ ] The comment names the team and the captain
- [ ] The peer review form is filled in
- [ ] I can explain the architecture of the whole game: which scripts exist and what calls what

## Changes to the original

1. **The view and genre changed:** from a side-view platformer to a top-down shooter. Jumping, stomping, pits, moving platforms, falling rocks and checkpoints are gone.
2. **Enemies are shot**, not stomped. They have more health and a health bar.
3. **Four tools** are needed to finish a level. Parts and batteries stayed.
4. **5 hearts instead of 3**, plus first-aid kits, because the bullets come from all sides. There are no checkpoints: after a loss the level starts again.
5. **New events in `GameEvents`:** `ToolCollected`, `MedkitCollected`, `BatteryCollected`, `EnemyDefeated`.
6. **The station in level 3** works only after the Big Drone is destroyed.
7. **Sound** was not in the document: music, 14 effects and a mute button (`AudioManager` in Core).
