using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Plays the game by itself through the on-screen buttons: menu, pause, lose, then all three levels to the end.
/// Run from a terminal without -quit:  Unity -batchmode -projectPath . -executeMethod PlayTest.Run -logFile log.txt
/// Screenshots go to Logs/PlayTest. The saved progress is restored at the end.
/// </summary>
public static class PlayTest
{
    private const float Step = 0.02f;
    private const int Width = 1600, Height = 720; // 20:9, a common phone
    private const string Folder = "Logs/PlayTest";

    private static readonly Stack<IEnumerator> Script = new();
    private static int lastFrame = -1, failed;
    private static string oldSave;
    private static double startTime;

    public static void Run()
    {
        Directory.CreateDirectory(Folder);
        oldSave = PlayerPrefs.GetString("save", "");
        SaveSystem.ResetProgress();
        EditorSceneManager.OpenScene("Assets/_Game/Scenes/MainMenu.unity");
        startTime = EditorApplication.timeSinceStartup;
        Application.logMessageReceived += (message, stack, type) =>
        {
            if (type is LogType.Exception or LogType.Error && !stack.Contains("SearchDatabase"))
                Check("no errors: " + message + " " + stack.Split('\n').FirstOrDefault(), false);
        };
        Script.Push(All());
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    private static void Tick()
    {
        if (EditorApplication.timeSinceStartup - startTime > 2400) { Check("finished in time", false); Finish(); return; }
        if (!EditorApplication.isPlaying || Time.frameCount == lastFrame) return;
        lastFrame = Time.frameCount;
        Time.captureDeltaTime = Step; // the same game speed on any computer
        if (Camera.main != null) Camera.main.aspect = (float)Width / Height;

        try
        {
            IEnumerator top = Script.Peek();
            if (!top.MoveNext()) Script.Pop();
            else if (top.Current is IEnumerator inner) Script.Push(inner);
        }
        catch (Exception e)
        {
            Debug.Log("TEST FAIL " + e);
            failed++;
            Script.Clear();
        }
        if (Script.Count == 0) Finish();
    }

    private static void Finish()
    {
        EditorApplication.update -= Tick;
        if (oldSave.Length > 0) PlayerPrefs.SetString("save", oldSave); else PlayerPrefs.DeleteKey("save");
        PlayerPrefs.Save();
        Debug.Log($"TEST DONE, failed: {failed}");
        EditorApplication.Exit(failed == 0 ? 0 : 1);
    }

    private static void Check(string name, bool ok)
    {
        Debug.Log((ok ? "TEST PASS " : "TEST FAIL ") + name);
        if (!ok) failed++;
    }

    // ------------------------------------------------------------ the script of the test

    private static IEnumerator All()
    {
        yield return Wait(0.5f);
        Capture("menu");
        Click("Levels");
        yield return Wait(0.2f);
        Capture("level_select");
        Check("level 2 is locked", !GameObject.Find("Level2").GetComponent<Button>().interactable);
        Click("Back");
        Click("Play");
        yield return Wait(1f);
        Check("Play opens level 1", SceneManager.GetActiveScene().name == "Level_1");
        foreach (string button in new[] { "Joystick", "Fire", "PauseButton" }) Check($"{button} can be touched", CanTouch(button));
        Capture("level_1_start");

        Click("PauseButton");
        yield return Wait(0.1f);
        Check("paused", GameManager.Instance.State == GameState.Paused && Time.timeScale == 0f);
        Capture("pause");
        Click("Resume");
        yield return Wait(0.1f);
        Check("resumed", GameManager.Instance.State == GameState.Playing && Time.timeScale == 1f);

        // The stick: a straight and a diagonal walk must have the same speed.
        Steer(new Vector2(-1f, 1f));
        yield return Wait(0.4f);
        float diagonal = Player.GetComponent<Rigidbody2D>().linearVelocity.magnitude;
        Steer(Vector2.right);
        yield return Wait(0.8f);
        float straight = Player.GetComponent<Rigidbody2D>().linearVelocity.magnitude;
        Steer(Vector2.zero);
        yield return Wait(0.3f);
        Check($"the stick moves the player ({straight:0.0}, {diagonal:0.0})", straight > 4f && Mathf.Abs(straight - diagonal) < 0.3f);
        Check("the player stops", Player.GetComponent<Rigidbody2D>().linearVelocity.magnitude < 0.1f);

        // A bullet flies and is returned to the pool.
        Hold("Fire", true);
        yield return Wait(0.1f);
        Check("fire makes a bullet", Object.FindObjectsByType<Projectile>().Length == 1);
        Hold("Fire", false);
        yield return Wait(1.2f);
        Check("the bullet is back in the pool", Object.FindObjectsByType<Projectile>().Length == 0);

        int full = HeartsShown();
        Player.GetComponent<IDamageable>().TakeDamage(1, Player.position + Vector3.right);
        yield return Wait(0.3f);
        Player.GetComponent<IDamageable>().TakeDamage(1, Player.position);
        Check("invincible after a hit", HeartsShown() == full - 1);
        GameEvents.RaiseMedkitCollected(2);
        Check("a medkit heals, but not over the maximum", HeartsShown() == full);

        // Both robots attack a player who stands still: one attack takes one heart, even with three dashes.
        foreach (string robot in new[] { "Robot", "HeavyRobot" })
        {
            yield return Wait(1.3f);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/{robot}.prefab");
            var enemy = Object.Instantiate(prefab, Player.position + Vector3.left * 2.5f, Quaternion.identity).GetComponent<EnemyBase>();
            for (float t = 0f; t < 5f && enemy.State != EnemyState.Attack; t += Step) yield return null;
            for (float t = 0f; t < 5f && enemy.State == EnemyState.Attack; t += Step) yield return null;
            Check($"one attack of {robot} takes one heart (left {HeartsShown()} of {full})", HeartsShown() == full - 1);
            Object.Destroy(enemy.gameObject);
            GameEvents.RaiseMedkitCollected(full);
        }
        for (int i = 0; i < full; i++)
        {
            yield return Wait(1.3f);
            Player.GetComponent<IDamageable>().TakeDamage(1, Player.position + Vector3.right);
        }
        yield return Wait(0.3f);
        Check("lost", GameManager.Instance.State == GameState.Lost);
        yield return Wait(1.5f);
        Capture("lose");
        Click("Restart");
        yield return Wait(0.5f);

        for (int level = 1; level <= 3; level++)
        {
            yield return PlayLevel(level);
            if (GameManager.Instance.State != GameState.Won) yield break;
            yield return Wait(1.5f);
            Capture($"level_{level}_win");
            if (level < 3) Check("next level is unlocked", SaveSystem.IsUnlocked(level + 1));
            Click(level < 3 ? "Next" : "Menu");
            yield return Wait(0.5f);
        }
        Check("back in the menu", SceneManager.GetActiveScene().name == "MainMenu");
        Click("Levels");
        yield return Wait(0.2f);
        Capture("level_select_open");
    }

    /// <summary>
    /// A simple player: takes the shortest way to every tool, battery and medkit, then to the station.
    /// It stands still while it shoots, so it is hit more often than a person.
    /// </summary>
    private static IEnumerator PlayLevel(int level)
    {
        Check($"level {level} is open", SceneLoader.CurrentLevel == level);
        yield return Wait(0.3f);
        SetHearts(99);
        Walls.Clear();
        int enemies = Object.FindObjectsByType<EnemyBase>().Length, parts = 0, hits = 0, lastHp = 99;
        void OnPart(int total) => parts = total;
        void OnHealth(int hp) { if (hp == lastHp - 1) hits++; lastHp = hp; }
        GameEvents.PartCollected += OnPart;
        GameEvents.PlayerHealthChanged += OnHealth;

        LayerMask wall = LayerMask.GetMask("Wall");
        var station = Object.FindAnyObjectByType<RepairStation>();
        Vector2Int stationCell = Cell(station.transform.position) + Vector2Int.down;
        float time = 0f, stuck = 0f, nextShot = 6f;
        Vector2 last = Player.position;
        int shots = 0;
        bool bossShown = false, early = false, houseShown = false;

        while (GameManager.Instance.State == GameState.Playing && time < 600f)
        {
            if (lastHp < 50) { SetHearts(99); lastHp = 99; } // a medkit brings the hearts back to the normal maximum
            Vector2 feet = Player.position, center = feet + Vector2.up * 0.5f;
            EnemyBase enemy = Object.FindObjectsByType<EnemyBase>()
                .Where(e => e.State != EnemyState.Dead && Vector2.Distance(e.transform.position, feet) < 5.5f
                            && !Physics2D.CircleCast(center, 0.16f, (Vector2)e.transform.position + Vector2.up * 0.5f - center,
                                Vector2.Distance(e.transform.position, feet), wall))
                .OrderBy(e => Vector2.Distance(e.transform.position, feet)).FirstOrDefault();
            Hold("Fire", enemy != null);

            // Without all the tools the station must stay broken.
            if (!early && LevelManager.Instance.ToolsLeft > 0 && Vector2.Distance(feet, station.transform.position) < 2f) early = true;

            Vector2Int[] targets = Object.FindObjectsByType<Collectible>().Where(c => !c.name.StartsWith("Part")).Select(c => Cell(c.transform.position)).ToArray();
            var boss = Object.FindObjectsByType<DroneAI>().FirstOrDefault(d => d.name == "BigDrone");
            if (targets.Length == 0) targets = new[] { boss != null ? Cell(boss.transform.position) : stationCell };

            if (enemy != null) Steer(Vector2.zero);
            else Steer(Direction(feet, targets, wall));

            stuck = Vector2.Distance(feet, last) > 0.5f || enemy != null ? 0f : stuck + Step;
            if (stuck == 0f) last = feet;
            if (stuck > 8f) { Capture($"level_{level}_stuck"); break; }
            if (time > nextShot) { Capture($"level_{level}_{++shots}"); nextShot = time + 12f; }
            if (!bossShown && boss != null && boss.State == EnemyState.Attack && Object.FindObjectsByType<Projectile>().Length > 14)
            {
                bossShown = true;
                Capture($"level_{level}_boss");
            }
            if (!houseShown && Object.FindObjectsByType<SpriteRenderer>().Any(s => s.name.StartsWith("Building") && s.bounds.Contains(feet)))
            {
                houseShown = true;
                Capture($"level_{level}_house");
            }
            time += Step;
            yield return null;
        }

        Hold("Fire", false);
        if (GameObject.Find("Joystick") != null) Steer(Vector2.zero);
        GameEvents.PartCollected -= OnPart;
        GameEvents.PlayerHealthChanged -= OnHealth;
        Debug.Log($"TEST INFO level {level}: {time:0} s, at {Player.position}, hits {hits}, parts {parts}, passed the station early: {early}, "
                  + $"enemies left {Object.FindObjectsByType<EnemyBase>().Length} of {enemies}");
        Check($"level {level} can be finished", GameManager.Instance.State == GameState.Won);
        Check($"level {level}: all batteries", SaveSystem.GetStars(level) == SaveSystem.MaxStars);
    }

    private static readonly Dictionary<Vector2Int, bool> Walls = new(); // checked once per level

    private static bool IsWall(Vector2Int cell, LayerMask wall)
    {
        if (!Walls.TryGetValue(cell, out bool solid))
            Walls[cell] = solid = Physics2D.OverlapBox(cell + new Vector2(0.5f, 0.5f), new Vector2(0.6f, 0.85f), 0f, wall);
        return solid;
    }

    private static Vector2Int Cell(Vector2 position) => Vector2Int.FloorToInt(position + Vector2.up * 0.1f);

    /// <summary>Breadth-first search over the tiles: the direction of the first step to the nearest target.</summary>
    private static Vector2 Direction(Vector2 feet, Vector2Int[] targets, LayerMask wall)
    {
        Vector2Int start = Cell(feet);
        var cameFrom = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            Vector2Int cell = queue.Dequeue();
            if (targets.Contains(cell))
            {
                while (cameFrom[cell] != start && cell != start) cell = cameFrom[cell];
                Vector2 step = new Vector2(cell.x + 0.5f, cell.y + 0.08f) - feet;
                return step.magnitude < 0.08f ? Vector2.zero : step.normalized * Mathf.Clamp(step.magnitude * 3f, 0.35f, 1f);
            }
            foreach (Vector2Int side in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
            {
                Vector2Int next = cell + side;
                if (cameFrom.ContainsKey(next) || IsWall(next, wall)) continue;
                cameFrom[next] = cell;
                queue.Enqueue(next);
            }
        }
        return Vector2.zero;
    }

    // ------------------------------------------------------------ helpers

    private static Transform Player => GameObject.FindWithTag("Player").transform;

    private static IEnumerator Wait(float seconds)
    {
        for (float time = 0f; time < seconds; time += Step) yield return null;
    }

    private static void Hold(string button, bool held)
    {
        var target = GameObject.Find(button).GetComponent<HoldButton>();
        if (held == target.Held) return;
        if (held) target.OnPointerDown(null); else target.OnPointerUp(null);
    }

    /// <summary>Moves the on-screen stick like a thumb does.</summary>
    private static void Steer(Vector2 direction)
    {
        GameObject target = GameObject.Find("Joystick");
        var joystick = target.GetComponent<Joystick>();
        if (direction == Vector2.zero) { joystick.OnPointerUp(null); return; }

        Vector2 thumb = target.transform.position;
        joystick.OnPointerDown(new PointerEventData(EventSystem.current) { position = thumb });
        float radius = 80f * target.GetComponentInParent<Canvas>().scaleFactor;
        joystick.OnDrag(new PointerEventData(EventSystem.current) { position = thumb + Vector2.ClampMagnitude(direction, 1f) * radius });
    }

    private static void Click(string button) => GameObject.Find(button).GetComponent<Button>().onClick.Invoke();

    private static bool CanTouch(string name)
    {
        var target = GameObject.Find(name);
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = target.transform.position }, results);
        return results.Count > 0 && results[0].gameObject.transform.IsChildOf(target.transform);
    }

    private static int HeartsShown() =>
        Enumerable.Range(1, 5).Count(i => GameObject.Find("Heart" + i).GetComponent<Image>().sprite.name == "heart_full");

    private static void SetHearts(int value) =>
        typeof(PlayerHealth).GetField("hearts", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(Player.GetComponent<PlayerHealth>(), value);

    private static void Capture(string name)
    {
        Camera camera = Camera.main;
        var texture = new RenderTexture(Width, Height, 24);
        Canvas[] canvases = Object.FindObjectsByType<Canvas>().Where(c => c.isRootCanvas).ToArray();
        camera.targetTexture = texture;
        foreach (Canvas canvas in canvases)
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            canvas.sortingOrder += 1000;
        }
        Canvas.ForceUpdateCanvases();
        camera.Render();

        RenderTexture.active = texture;
        var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        File.WriteAllBytes($"{Folder}/{name}.png", picture.EncodeToPNG());

        RenderTexture.active = null;
        camera.targetTexture = null;
        foreach (Canvas canvas in canvases)
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder -= 1000;
        }
        Object.DestroyImmediate(texture);
        Object.DestroyImmediate(picture);
    }
}
