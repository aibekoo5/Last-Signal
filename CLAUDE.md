# Last Signal: rules for AI agents

Unity 6000.6.0f1, 2D URP, Android landscape. Read `Docs/GDD.md` before any task. Its last section lists what the game does differently from the rest of the document.

## Architecture

- Parts A (Player), B (Enemies) and C (Levels) never call each other's code. They talk only through `GameEvents`, `IDamageable` and the `Player` tag.
- The player and enemies damage each other only through `IDamageable.TakeDamage(amount, from)`. Bullets are fired only with `ProjectilePool.Instance.Fire(...)`, never with `Instantiate`.
- The game is seen from above: every `Rigidbody2D` has gravity scale 0, and characters have their pivot at the feet. Whoever stands lower on the screen is drawn in front (transparency sort axis Y).
- To send an event, call its method, for example `GameEvents.RaisePlayerDied()`. Subscribe in `OnEnable`, unsubscribe in `OnDisable`.
- Screens react to `GameManager.StateChanged`. Every level scene has one `GameManager`.
- Scenes are opened only through `SceneLoader`, progress is saved only through `SaveSystem`.
- On level completion, call `SaveSystem.CompleteLevel(level, stars)` before `GameEvents.RaiseLevelCompleted()`.
- Play Mode starts without a domain reload: reset every static field or event in a `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` method.

## Levels and tools

- A level is a text map in `Assets/_Game/Levels/Maps`. After a change run **Tools > Last Signal > Build levels from maps**. This replaces the scene, so do not edit `Level_1..3.unity` by hand.
- `Tools/buildings.py` has the plans and the pictures of the ruined buildings. After a change run `gen_art.py` and `gen_levels.py`, then build the levels.
- `Tools/gen_levels.py` writes the maps and checks them: the number of items and whether everything can be reached.
- **Rebuild everything** (`PrefabBuilder`) overwrites the prefabs and the enemy and level numbers. Do not run it after someone has edited them by hand.
- `PlayTest.Run` plays the whole game by itself. Run it before every pull request (command in `README.md`).

## Rules

- All gameplay numbers are in ScriptableObjects (`PlayerConfig`, `EnemyConfig`, `LevelData`), never hard-coded.
- Change only the folder of the member you work for (see the table in `README.md`). `Core/` changes only when all three members agree.
- Input goes through the Input System package, not `UnityEngine.Input`.
- Layers: `Wall`, `Player`, `Enemy`. Tag: `Player`.
- Code and comments are in English. Explain the code to the member in Kazakh.
- Work in small steps: one feature, test, commit.
- Commit messages: `Player: add auto-aim`. Work in a feature branch and merge through a pull request.
- Never commit a keystore or passwords. Use only test ad IDs if ads are ever added.
- Add every new asset to the licence table in `README.md`.
