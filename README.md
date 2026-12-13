**Team:** Mayak Group.
# Last Signal

A 2D top-down shooter for Android phones. A storm broke the radio antennas and left the valley without a connection. Arman, a young radio amateur, explores 3 levels, shoots faulty robots, finds the repair tools and brings the signal back.

Final project for Game Development Fundamentals (CSS4008), Narxoz University.

**Status:** version 1.0.0, finished. Signed build tested on 3 phones: Samsung S25, Samsung A55, Samsung A32. Privacy policy: https://aibekoo5.github.io/Last-Signal/privacy.html

## Engine

- Unity **6000.6.0f1** with Android Build Support. Everyone on the team uses this exact version.
- Universal Render Pipeline (2D Renderer), Input System, Cinemachine
- Android, landscape, IL2CPP, ARM64

## Open the project

1. Clone the repository.
2. Unity Hub → Add → Add project from disk → select the cloned folder.
3. Open it with Unity 6000.6.0f1. The first import takes several minutes.

## Play and test

- In the editor: open `Assets/_Game/Scenes/MainMenu.unity` and press Play. Keys: WASD or arrows to walk, Space to fire, Esc to pause.
- Test APK: **Tools > Last Signal > Build test APK** writes `Builds/LastSignal-test.apk`.
- Signed build: **Tools > Last Signal > Build signed AAB + APK** asks for the key password and writes `Builds/LastSignal.aab` and `Builds/LastSignal.apk`. The key is in `LastSignal-keys` in the user folder of the captain, never in the repository.
- Automatic test, with the editor closed: `Unity -batchmode -projectPath . -executeMethod PlayTest.Run -logFile log.txt`. It plays all levels and saves screenshots to `Logs/PlayTest`.

## Who owns what

| Part | Owner | Branch | Folders |
|---|---|---|---|
| A · Player + controls | Aibek Kemel | `feature/player` | `Player/`, `UI/HUD/` |
| B · Enemies + AI | Akzhol Nurtai | `feature/enemies` | `Enemies/`, `UI/` (PauseMenu, WinLoseScreen) |
| C · Levels + balance | Magzhan Kydyrbai | `feature/levels` | `Levels/`, `UI/LevelSelect/` |
| Shared: Core, menu, release | Everyone | | `Core/`, `UI/` |

Captain: Aibek Kemel

All game files are in `Assets/_Game/`. `main` changes only through pull requests.

## Documents

- [Docs/GDD.md](Docs/GDD.md): game design, architecture, plan
- [Docs/architecture.md](Docs/architecture.md): every script, what calls it and what it changes
- [Docs/enemy-states.md](Docs/enemy-states.md): enemy state diagram
- [Docs/balance.md](Docs/balance.md): balance table
- [DECISIONS.md](DECISIONS.md): what the AI got wrong and what we fixed
- [CLAUDE.md](CLAUDE.md): rules for AI agents

## Asset licences

| Asset | Author | Source | Licence | Used for |
|---|---|---|---|---|
| Tiny Town | Kenney | https://kenney.nl/assets/tiny-town | CC0 | Ground, paths, sign. Recoloured for levels 2 and 3 |
| Tiny Factory | Kenney | https://kenney.nl/assets/tiny-factory | CC0 | Crate |
| Tiny Dungeon | Kenney | https://kenney.nl/assets/tiny-dungeon | CC0 | Table, shelf |
| Pixel Platformer | Kenney | https://kenney.nl/assets/pixel-platformer | CC0 | Hearts |
| Pixelify Sans | The Pixelify Sans Project Authors | https://fonts.google.com/specimen/Pixelify+Sans | SIL OFL 1.1 | All text |
| Arman, robots, drones, buildings, machines, trees, tools, UI, icon | Team, with AI | `Tools/gen_art.py`, `Tools/buildings.py` | Own work | Characters and UI |
| Music and sound effects | Team, with AI | `Tools/gen_audio.py` | Own work | All audio |
| TextMesh Pro essentials | Unity | Unity package | Unity Companion License | Text rendering |
