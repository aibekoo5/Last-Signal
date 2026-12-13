# Decisions

Everyone writes under their own name, in their own words, on the day it happened. Newest entry first.

Entry template:

```markdown
### YYYY-MM-DD · Short title
- **What I asked:**
- **Where the AI was wrong:**
- **What I fixed and why:**
- **Commit / PR:**
```

## A · Player + controls: Aibek Kemel

### 2026-12-08 · Hearts did not show at the start of a level
- **What I asked:** A `PlayerHealth` script with hearts, a short invincibility after a hit, healing from first-aid kits, and an event when the player dies.
- **Where the AI was wrong:** It sent the "hearts changed" event in `Awake`. The HUD subscribes in its own `OnEnable`, which can run later, so at the start of a level the HUD showed no hearts until the first hit.
- **What I fixed and why:** I moved the first event to `Start`. By then every script has run `OnEnable`, so the HUD always gets the starting number of hearts. I left a comment in the code so nobody moves it back.
- **Commit / PR:** fd7ad1d "Player: add health and the player prefab", PR #1

### 2026-12-07 · Auto-aim instead of a second stick
- **What I asked:** Shooting for a top-down game on a phone.
- **Where the AI was wrong:** Its first idea was a second stick on the right side for aiming, like on a console. On a small phone screen it is hard to walk and aim with two thumbs at the same time. Its line-of-sight check also used a thin ray, so the auto-aim "saw" enemies whose bullets then hit the corner of a wall.
- **What I fixed and why:** The blaster now aims at the nearest visible enemy by itself; without one it fires where the player walks. I changed the check to a circle cast with the width of the bullet, so the game aims only where a bullet can really pass. I also flip the gun sprite on the left side, because it was upside down.
- **Commit / PR:** 4941f2d "Player: add walking and shooting with auto-aim", PR #1

### 2026-12-07 · The fire button fired only once
- **What I asked:** An on-screen joystick and a fire button that keeps firing while it is held.
- **Where the AI was wrong:** It used a normal UI `Button`. A `Button` reacts only when the finger is lifted, so holding it fired one shot. The diagonal movement was also faster than straight movement (length 1.41 instead of 1).
- **What I fixed and why:** I wrote `HoldButton`, which knows if a finger is on it (pointer down / up). The movement vector is now clamped to length 1. The joystick appears where the thumb lands, so the player does not have to look for it.
- **Commit / PR:** 2d9a2f2 "Player: add joystick and fire button", PR #1


## B · Enemies + AI: Akzhol Nurtai

### 2026-12-08 · Enemies were too easy and the whole level woke up at once
- **What I asked:** Make the robots harder: they should call each other, the drones should aim ahead, and add a stronger robot.
- **Where the AI was wrong:** In its first version every enemy that noticed the player called the others, and those called more. One shot woke up the whole map and 12 robots came at the same time. Its drones also shot straight at the player, so it was enough to keep walking to never get hit.
- **What I fixed and why:** Only the first enemy calls the others within alertRange; the called ones do not call further. Drones with leadsTarget aim where the player will be. I added the Heavy Robot (3 dashes) and rage below 40–50% health. Every attack now takes 1 heart, so the game is hard but fair.
- **Commit / PR:** 26fdcc4 "Enemies: add Guard Robot and Heavy Robot", 766c817 "Enemies: add Drone and Big Drone", PR #2

### 2026-12-07 · Robots got stuck at walls and trees
- **What I asked:** Patrol, chase and attack states, with enemies that go around obstacles.
- **Where the AI was wrong:** It used a circle cast as wide as the enemy body. When a robot already touched a wall, the cast was blocked in every direction and the robot stood still forever. It also offered full A* path finding, which was too much for our time.
- **What I fixed and why:** The cast is now thinner than the body. If the straight way is blocked, the enemy tries 35°, 70° and 105° to both sides and takes the first free one. In a deep dead end it gives up and goes back to Patrol. It is not perfect path finding, but it is simple and I can explain it.
- **Commit / PR:** 12c2fc2 "Enemies: add patrol, chase and attack", PR #2

### 2026-12-07 · Numbers in ScriptableObjects
- **What I asked:** A state enum and a settings asset for every enemy type.
- **Where the AI was wrong:** The first draft had speeds and ranges written in the code of RobotAI and DroneAI. Our rule says all gameplay numbers are in ScriptableObjects, and Magzhan needs to change them for balance without touching my code.
- **What I fixed and why:** Every number went into EnemyConfig. EnemyBase owns the states, RobotAI and DroneAI only describe the attack.
- **Commit / PR:** 562f13a "Enemies: add states and EnemyConfig", PR #2


## C · Levels + balance: Magzhan Kydyrbai

### 2026-12-10 · Tools hidden under roofs
- **What I asked:** Put the repair tools inside houses, with a roof that fades when the player walks in.
- **Where the AI was wrong:** The idea looked good in the editor, but on the phone the player could not see the tools, the enemies inside or the walls, and players walked past houses without knowing there was something inside.
- **What I fixed and why:** We removed all roofs (HouseRoof deleted). The buildings are now ruined, without roofs, so the inside is always visible. The objective arrow points to the nearest tool, so the player knows where to go.
- **Commit / PR:** 3ecb503 "Levels: add scenes of the three levels", PR #4

### 2026-12-09 · Checking the maps automatically
- **What I asked:** Three text maps and a script that turns them into scenes.
- **Where the AI was wrong:** In one early map a tool was placed in a room whose door was closed by a wall, so the level could not be finished. The AI did not notice it until the play test bot got stuck.
- **What I fixed and why:** Tools/gen_levels.py now checks every map: the number of items, that every tool is inside a building and that everything can be reached from the start. It stops with an error, so a broken map never gets into a scene.
- **Commit / PR:** aab78e3 "Levels: add three text maps and tiles", PR #3

### 2026-12-08 · Buildings too big, maps too small
- **What I asked:** Ruined buildings, trees and machines for the levels.
- **Where the AI was wrong:** The buildings were so big that one level was almost only buildings, and the trees were placed in a regular grid, so the outdoor part looked fake.
- **What I fixed and why:** I made the buildings and items smaller, added 8 kinds of ruined buildings and machines, made the maps bigger (84×58 up to 112×76) and placed the trees irregularly. The numbers for each level are in Docs/balance.md.
- **Commit / PR:** f4e4067 "Levels: add ruined buildings, trees and machines", PR #3

## Shared: Core and release

### 2026-12-11 · The editor folder broke partial branches
- **What I asked:** Split the finished game into commits of three members.
- **Where the AI was wrong:** `Assets/_Game/Editor` (builders, play test, APK build) uses the code of all three parts. If it is committed together with one part, the other branches do not compile.
- **What I fixed and why:** The Editor folder is committed last, after all three PRs were merged into `main`.
- **Commit / PR:** 7dd7c46 "Editor: add builders, play test and APK build"

### 2026-12-11 · Top-down instead of a platformer
- **What we asked:** The first plan in the GDD was a side-view platformer. After playing it, we asked to change it to a top-down shooter.
- **Where the AI was wrong:** It built the platformer exactly as written, with jumping and stomping, even though on a phone with a joystick jumping was hard to control. The GDD also had contradictions that it listed but did not resolve.
- **What I fixed and why:** The game is now seen from above: gravity scale 0 on every `Rigidbody2D`, pivots at the feet, sorting by Y. The player collects 4 tools per level and shoots enemies. The rest of the GDD was updated; the old version is kept as a backup outside the repository.
- **Commit / PR:** 49d48df "Docs: game design document and rules"

### 2026-12-06 · Unity added analytics packages back
- **What I asked:** Project settings and a clean package list.
- **Where the AI was wrong:** Without `packages-lock.json` Unity added Analytics, Purchasing and Collab back when the project was opened. The AI did not warn about it. Our privacy policy says the game collects no data, so these packages must not be in the build.
- **What I fixed and why:** We removed them and committed `packages-lock.json`, so every member opens the same set of packages.
- **Commit / PR:** 7ba06ae "Project: Unity settings, packages and .gitignore"

### 2026-12-06 · Static events in Play Mode without domain reload
- **What I asked:** `GameEvents`, `IDamageable`, a bullet pool, saving and scene loading.
- **Where the AI was wrong:** With "Enter Play Mode without domain reload", static events kept old subscribers from the previous run, so after the second Play one death was counted twice.
- **What I fixed and why:** Every static field and event is reset in a `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` method. This rule is now in `CLAUDE.md`. Bullets are fired only through `ProjectilePool`, never with `Instantiate`.
- **Commit / PR:** 5e79f86 "Core: events, damage, bullets, saving and scene loading"
