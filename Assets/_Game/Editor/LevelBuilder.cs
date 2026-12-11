using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Builds the level scenes from the text maps in Levels/Maps.
/// It replaces the whole scene, so edit the map or the prefabs, not the built scene.
/// The format of a map is described in Tools/gen_levels.py.
/// </summary>
public static class LevelBuilder
{
    private const string Root = "Assets/_Game/";
    private const string Kenney = "Assets/ThirdParty/Kenney/";
    private const float CameraSize = 6f; // half of the visible height, in tiles

    private static readonly string[] Themes = { "valley", "forest", "mountain" };

    [MenuItem("Tools/Last Signal/Build levels from maps")]
    public static void BuildAll()
    {
        for (int level = 1; level <= SceneLoader.LevelCount; level++) Build(level);

        EditorBuildSettings.scenes = new[] { "MainMenu", "Level_1", "Level_2", "Level_3" }
            .Select(name => new EditorBuildSettingsScene($"{Root}Scenes/{name}.unity", true)).ToArray();
        AssetDatabase.SaveAssets();
    }

    private static void Build(int level)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        string[] lines = File.ReadAllLines($"{Root}Levels/Maps/level_{level}.txt");
        string[] rows = lines.TakeWhile(line => !line.Contains(' ')).ToArray();
        int width = rows[0].Length, height = rows.Length;

        new GameObject("GameManager").AddComponent<GameManager>();
        new GameObject("ProjectilePool").AddComponent<ProjectilePool>();
        var manager = new GameObject("LevelManager").AddComponent<LevelManager>();
        Set(manager, "data", AssetDatabase.LoadAssetAtPath<LevelData>($"{Root}Data/LevelData_{level}.asset"));

        string theme = Themes[level - 1];
        BuildGround(rows, width, height, theme);

        // Objects. Every prefab stands on the bottom edge of its tile.
        var objects = new GameObject("Objects").transform;
        var spawned = new Dictionary<string, List<GameObject>>();
        foreach (string line in lines.Skip(height))
        {
            string[] words = line.Split(' ');
            if (words[0] is "Building" or "Prop")
            {
                int[] corner = words[1].Split(',').Select(int.Parse).ToArray();
                if (words[0] == "Building") AddBuilding(theme, words[2], corner[0], corner[1], objects);
                else AddProp(theme, words[2], corner[0], corner[1], rows, objects);
                continue;
            }

            string prefab = words[0];
            string[] places = prefab == "Sign" ? new[] { words[1] } : words.Skip(1).ToArray();
            spawned[prefab] = new List<GameObject>();
            foreach (string place in places)
            {
                int[] cell = place.Split(',').Select(int.Parse).ToArray();
                GameObject instance = Spawn(prefab, new Vector3(cell[0] + 0.5f, cell[1]), objects);
                spawned[prefab].Add(instance);
                if (prefab == "Sign") instance.GetComponentInChildren<TextMeshPro>(true).text = string.Join(" ", words.Skip(2));
            }
        }
        Spawn("ObjectiveArrow", Vector3.zero, null);

        if (manager.Data.parts != spawned["Part"].Count)
            Debug.LogError($"LevelData_{level} says {manager.Data.parts} parts, the map has {spawned["Part"].Count}.");
        if (spawned.TryGetValue("BigDrone", out List<GameObject> boss))
            Set(spawned["RepairStation"][0].GetComponent<RepairStation>(), "guard", boss[0]);

        var limits = new GameObject("CameraLimits").AddComponent<PolygonCollider2D>();
        limits.isTrigger = true;
        limits.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
        limits.SetPath(0, new[] { new Vector2(0, 0), new Vector2(width, 0), new Vector2(width, height), new Vector2(0, height) });

        AddFollowCamera(spawned["Player"][0].transform, limits);
        foreach (string ui in new[] { "HUD", "Controls", "LevelIntro", "PauseMenu", "WinLoseScreen", "EventSystem" })
            PrefabUtility.InstantiatePrefab(LoadPrefab("UI/" + ui));

        EditorSceneManager.SaveScene(scene, $"{Root}Scenes/Level_{level}.unity");
    }

    // ------------------------------------------------------------ ground, buildings, trees

    private static void BuildGround(string[] rows, int width, int height, string theme)
    {
        char At(int x, int y) => x < 0 || x >= width || y < 0 || y >= height ? '#' : rows[height - 1 - y][x];

        var grid = new GameObject("Grid").AddComponent<Grid>();
        Tilemap floor = AddTilemap(grid, "Floor", -10);
        Tilemap walls = AddTilemap(grid, "Walls", 0);
        walls.gameObject.layer = LayerMask.NameToLayer("Wall");
        walls.gameObject.AddComponent<TilemapCollider2D>().compositeOperation = Collider2D.CompositeOperation.Merge;
        walls.gameObject.AddComponent<CompositeCollider2D>().geometryType = CompositeCollider2D.GeometryType.Polygons;
        walls.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;

        var nature = new GameObject("Nature").transform;
        var random = new System.Random(5); // the same picture after every build
        float Shift(float size) => ((float)random.NextDouble() - 0.5f) * size;

        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            char c = At(x, y);
            var cell = new Vector3Int(x, y);
            floor.SetTile(cell, c == ',' ? GetTile($"Tiles/{theme}_path_{PathTile(At, x, y)}") : FloorTile(theme, random));

            // Trees and rocks stand a little beside the middle of the tile, so they do not form rows.
            var place = new Vector3(x + 0.5f + Shift(0.5f), y + Shift(0.3f));
            switch (c)
            {
                case '#' or 'B' or 'H' or 'W': walls.SetTile(cell, GetTile("")); break; // solid but invisible: the picture is a separate sprite
                case 'T': AddTree(theme, "tree_" + random.Next(4), place, nature, true); break;
                case 'R': AddTree(theme, "rock_" + random.Next(2), place, nature, true); break;
                case 'c': walls.SetTile(cell, GetTile("Items/crate")); break;
                case 's': walls.SetTile(cell, GetTile("Items/shelf")); break;
                case 't': walls.SetTile(cell, GetTile("Items/table")); break;
                case '.' when random.Next(100) < 2: AddTree(theme, random.Next(3) == 0 ? "rock_2" : "tree_4", place, nature, false); break;
            }
        }

        // The forest around the field. At the bottom only low trees: high ones would hide the player.
        for (float y = height - 0.4f; y > -1.2f; y -= 1.15f)
        for (float x = Shift(1.5f); x < width; x += 1.5f + (float)random.NextDouble() * 0.9f)
        {
            var place = new Vector3(x, y + Shift(0.7f));
            bool low = place.y < 2f;
            bool edge = low ? place.y < 0.2f : At(Mathf.FloorToInt(x), Mathf.FloorToInt(place.y)) == '#';
            if (edge) AddTree(theme, "tree_" + (low ? 1 + 2 * random.Next(2) : random.Next(4)), place, nature, false);
        }

        // Merge all wall tiles into one shape now, otherwise an empty collider is saved.
        walls.GetComponent<TilemapCollider2D>().ProcessTilemapChanges();
        walls.GetComponent<CompositeCollider2D>().GenerateGeometry();
    }

    public static TileBase FloorTile(string theme, System.Random random)
    {
        int n = random.Next(100);
        return GetTile($"Tiles/{theme}_floor_{(n < 80 ? 0 : n < 95 ? 1 : n < 96 ? 2 : 3)}");
    }

    private static void AddTree(string theme, string picture, Vector3 position, Transform parent, bool solid)
    {
        GameObject tree = Spawn("Tree", position, parent);
        tree.GetComponent<SpriteRenderer>().sprite = PrefabBuilder.Art($"Nature/{theme}_{picture}");
        tree.GetComponent<Collider2D>().enabled = solid;
    }

    /// <summary>One picture with the floor and the walls. It lies under everybody. The walls are solid tiles of the map.</summary>
    private static void AddBuilding(string theme, string kind, int x, int y, Transform parent) =>
        AddPicture("Building " + kind, $"{theme}_{kind}_base", -8, parent, new Vector3(x, y));

    private static void AddProp(string theme, string name, int x, int y, string[] rows, Transform parent)
    {
        string row = rows[rows.Length - 1 - y];
        int width = row.Skip(x).TakeWhile(c => c == 'B').Count();
        AddPicture("Prop " + name, $"{theme}_{name}", 5, parent, new Vector3(x + width / 2f, y));
    }

    private static void AddPicture(string name, string picture, int order, Transform parent, Vector3 position)
    {
        var child = new GameObject(name);
        child.transform.SetParent(parent, false);
        child.transform.localPosition = position;
        PrefabBuilder.AddSprite(child, PrefabBuilder.Art("Buildings/" + picture), order);
    }

    /// <summary>Picks the path tile by its neighbours: which sides are grass decides where the edge is.</summary>
    private static int PathTile(System.Func<int, int, char> at, int x, int y)
    {
        bool Path(int dx, int dy) => at(x + dx, y + dy) == ',';
        int row = !Path(0, 1) ? 0 : !Path(0, -1) ? 2 : 1;
        int column = !Path(-1, 0) ? 0 : !Path(1, 0) ? 2 : 1;
        if (row != 1 || column != 1) return row * 3 + column;

        // All four sides are path, but a corner may still be grass.
        if (!Path(-1, 1)) return 9;
        if (!Path(1, 1)) return 10;
        if (!Path(1, -1)) return 11;
        return !Path(-1, -1) ? 12 : 4;
    }

    public static Tilemap AddTilemap(Grid grid, string name, int order)
    {
        var map = new GameObject(name).AddComponent<Tilemap>();
        map.transform.SetParent(grid.transform);
        var renderer = map.gameObject.AddComponent<TilemapRenderer>();
        renderer.sortingOrder = order;
        renderer.sharedMaterial = SpriteMaterial;
        return map;
    }

    /// <summary>A tile asset is created from its picture when it is needed for the first time. Empty name = invisible.</summary>
    public static TileBase GetTile(string name)
    {
        string file = name == "" ? "invisible" : Path.GetFileName(name);
        string path = $"{Root}Levels/Tiles/{file}.asset";
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile != null) return tile;

        tile = ScriptableObject.CreateInstance<Tile>();
        if (name != "") tile.sprite = PrefabBuilder.Tile(name);
        tile.colliderType = Tile.ColliderType.Grid;
        AssetDatabase.CreateAsset(tile, path);
        return tile;
    }

    // ------------------------------------------------------------ camera and helpers

    private static void AddFollowCamera(Transform player, Collider2D limits)
    {
        Camera camera = AddMainCamera();
        camera.gameObject.AddComponent<CinemachineBrain>();

        var follow = new GameObject("FollowCamera").AddComponent<CinemachineCamera>();
        follow.transform.position = player.position + new Vector3(0f, 0.5f, -10f);
        follow.Follow = player;
        follow.Lens.OrthographicSize = CameraSize;
        var composer = follow.gameObject.AddComponent<CinemachinePositionComposer>();
        composer.TargetOffset = new Vector3(0f, 0.5f, 0f);
        composer.Damping = new Vector3(0.4f, 0.4f, 0f);
        follow.gameObject.AddComponent<CinemachineConfiner2D>().BoundingShape2D = limits;
    }

    public static Camera AddMainCamera()
    {
        var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        camera.transform.position = new Vector3(0f, 0f, -10f);
        camera.orthographic = true;
        camera.orthographicSize = CameraSize;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = PrefabBuilder.Dark;
        camera.gameObject.AddComponent<AudioListener>();
        camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
        return camera;
    }

    private static GameObject Spawn(string prefab, Vector3 position, Transform parent)
    {
        GameObject asset = LoadPrefab(prefab);
        if (asset == null) throw new FileNotFoundException("No prefab " + prefab);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        instance.transform.position = position;
        return instance;
    }

    private static GameObject LoadPrefab(string name) =>
        AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}Prefabs/{name}.prefab");

    public static Material SpriteMaterial => AssetDatabase.LoadAssetAtPath<Material>(
        "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");

    private static void Set(Component target, string field, Object value)
    {
        var serialized = new SerializedObject(target);
        serialized.FindProperty(field).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
