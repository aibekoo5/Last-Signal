using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TextCore.LowLevel;
using Object = UnityEngine.Object;

/// <summary>
/// First setup of the project: import settings, data assets, prefabs, UI and the main menu scene.
/// WARNING: running it again replaces all prefabs and resets the enemy and level numbers in Data.
/// </summary>
public static class PrefabBuilder
{
    public const string Root = "Assets/_Game/";
    private const string Kenney = "Assets/ThirdParty/Kenney/";
    public static readonly Color Dark = new Color32(63, 38, 49, 255);

    public static TMP_FontAsset GameFont { get; private set; }
    public static Material OutlinedText { get; private set; }

    [MenuItem("Tools/Last Signal/Rebuild everything (resets prefabs)")]
    public static void BuildEverything()
    {
        foreach (string folder in new[] { "Prefabs/UI", "Resources", "Data", "Scenes", "Levels/Tiles", "UI/Fonts" })
            Directory.CreateDirectory(Root + folder);
        ImportArt();
        CreateFont();
        CreateData();
        CreateWorldPrefabs();
        UIBuilder.CreateUIPrefabs();
        UIBuilder.CreateMainMenu();
        LevelBuilder.BuildAll();

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Art/UI/app_icon.png");
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        // Enemies walk through each other.
        int enemy = LayerMask.NameToLayer("Enemy");
        Physics2D.IgnoreLayerCollision(enemy, enemy, true);
        // Whoever stands lower on the screen is drawn in front.
        var renderer = new SerializedObject(AssetDatabase.LoadAssetAtPath<Object>("Assets/Settings/Renderer2D.asset"));
        renderer.FindProperty("m_TransparencySortMode").intValue = (int)TransparencySortMode.CustomAxis;
        renderer.FindProperty("m_TransparencySortAxis").vector3Value = Vector3.up;
        renderer.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        Debug.Log("BUILD DONE");
    }

    // ------------------------------------------------------------ import and data

    private static void ImportArt()
    {
        AssetDatabase.Refresh();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "Art", "Assets/ThirdParty/Kenney" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            // Characters and big objects stand on their feet, the blaster turns around its handle, the rest is centred.
            bool stands = new[] { "arman_", "robot_", "drone_", "station_", "Items/tower", "/Nature/" }.Any(path.Contains);
            settings.spriteAlignment = (int)(path.Contains("blaster") ? SpriteAlignment.LeftCenter
                : path.EndsWith("_base.png") ? SpriteAlignment.BottomLeft
                : stands || path.Contains("/Buildings/") ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
            bool sliced = path.EndsWith("panel.png") || path.Contains("button_");
            settings.spriteBorder = sliced ? Vector4.one * 6f : Vector4.zero;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        foreach (string music in new[] { "music_menu", "music_level" })
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath($"{Root}Audio/{music}.wav");
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.5f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }

        CreateAtlas();
    }

    /// <summary>One texture for all small sprites: fewer draw calls on the phone.</summary>
    private static void CreateAtlas()
    {
        string path = Root + "Art/GameAtlas.spriteatlasv2";
        if (File.Exists(path)) return;

        var atlas = new SpriteAtlasAsset();
        atlas.Add(new[] { "Player", "Enemies", "Items", "Effects", "Nature", "Buildings" }
            .Select(folder => AssetDatabase.LoadAssetAtPath<Object>(Root + "Art/" + folder))
            .Append(AssetDatabase.LoadAssetAtPath<Object>("Assets/ThirdParty/Kenney")).ToArray());
        SpriteAtlasAsset.Save(atlas, path);
        AssetDatabase.ImportAsset(path);

        var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(path);
        SpriteAtlasTextureSettings texture = importer.textureSettings;
        texture.filterMode = FilterMode.Point;
        importer.textureSettings = texture;
        SpriteAtlasPackingSettings packing = importer.packingSettings;
        packing.enableRotation = false;
        packing.enableTightPacking = false;
        packing.padding = 4;
        importer.packingSettings = packing;
        TextureImporterPlatformSettings platform = importer.GetPlatformSettings("DefaultTexturePlatform");
        platform.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SetPlatformSettings(platform);
        importer.SaveAndReimport();
    }

    private static void CreateFont()
    {
        string path = Root + "UI/Fonts/PixelifySans SDF.asset";
        GameFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (GameFont == null)
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/ThirdParty/Fonts/PixelifySans-SemiBold.ttf");
            GameFont = TMP_FontAsset.CreateFontAsset(source, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024);
            GameFont.TryAddCharacters(new string(Enumerable.Range(32, 95).Select(c => (char)c).ToArray()));
            AssetDatabase.CreateAsset(GameFont, path);
            GameFont.atlasTexture.name = "Atlas";
            GameFont.material.name = "PixelifySans Material";
            AssetDatabase.AddObjectToAsset(GameFont.atlasTexture, GameFont);
            AssetDatabase.AddObjectToAsset(GameFont.material, GameFont);
            // Otherwise Unity empties the prepared letters when it makes a build.
            var serialized = new SerializedObject(GameFont);
            serialized.FindProperty("m_ClearDynamicDataOnBuild").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        string materialPath = Root + "UI/Fonts/PixelifySans Outlined.mat";
        OutlinedText = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (OutlinedText == null)
        {
            OutlinedText = new Material(GameFont.material);
            OutlinedText.EnableKeyword("OUTLINE_ON");
            OutlinedText.EnableKeyword("UNDERLAY_ON");
            OutlinedText.SetFloat("_FaceDilate", 0.2f);
            OutlinedText.SetFloat("_OutlineWidth", 0.22f);
            OutlinedText.SetColor("_OutlineColor", Dark);
            OutlinedText.SetColor("_UnderlayColor", Dark);
            OutlinedText.SetFloat("_UnderlayOffsetY", -0.6f);
            OutlinedText.SetFloat("_UnderlayDilate", 0.5f);
            AssetDatabase.CreateAsset(OutlinedText, materialPath);
        }
        AssetDatabase.SaveAssets();
    }

    private static T Data<T>(string name) where T : ScriptableObject
    {
        string path = $"{Root}Data/{name}.asset";
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private static void CreateData()
    {
        Data<PlayerConfig>("PlayerConfig");
        var robot = Data<EnemyConfig>("EnemyConfig_Robot");
        (robot.health, robot.chaseSpeed, robot.detectRange, robot.attackRange) = (6, 4f, 7f, 2.8f);
        (robot.attackWarning, robot.recoverTime, robot.cooldown, robot.dashSpeed) = (0.35f, 0.4f, 0.8f, 10f);
        EditorUtility.SetDirty(robot);

        var heavy = Data<EnemyConfig>("EnemyConfig_HeavyRobot");
        (heavy.health, heavy.walkSpeed, heavy.chaseSpeed, heavy.detectRange) = (16, 1.2f, 2.8f, 7f);
        (heavy.attackRange, heavy.attackWarning, heavy.recoverTime, heavy.cooldown) = (3.5f, 0.5f, 0.8f, 1f);
        (heavy.dashes, heavy.dashSpeed, heavy.dashTime, heavy.damage) = (3, 11f, 0.35f, 1);
        (heavy.rageBelow, heavy.points) = (0.4f, 150);
        EditorUtility.SetDirty(heavy);

        var drone = Data<EnemyConfig>("EnemyConfig_Drone");
        (drone.health, drone.walkSpeed, drone.chaseSpeed, drone.keepDistance) = (4, 1.8f, 3.2f, 4.5f);
        (drone.detectRange, drone.loseRange, drone.attackRange, drone.attackWarning) = (8f, 12f, 7f, 0.4f);
        (drone.shotsInRow, drone.timeBetweenShots, drone.bulletSpeed, drone.leadsTarget) = (3, 0.25f, 6f, true);
        (drone.recoverTime, drone.cooldown, drone.points) = (0.2f, 1.4f, 80);
        EditorUtility.SetDirty(drone);

        var big = Data<EnemyConfig>("EnemyConfig_BigDrone");
        (big.health, big.walkSpeed, big.chaseSpeed, big.keepDistance) = (60, 1.5f, 2.8f, 4f);
        (big.detectRange, big.loseRange, big.attackRange, big.attackWarning) = (10f, 16f, 9f, 0.6f);
        (big.bullets, big.spreadAngle, big.shotsInRow, big.timeBetweenShots) = (12, 360f, 4, 0.45f);
        (big.turnPerShot, big.bulletSpeed, big.recoverTime, big.cooldown) = (15f, 4.5f, 0.6f, 1.2f);
        (big.rageBelow, big.points) = (0.5f, 300);
        EditorUtility.SetDirty(big);

        var levels = new (string title, string story, float speed, int parts)[]
        {
            ("Valley", "The storm broke three antennas and the valley is silent. Find the tools in the ruins.", 1f, 20),
            ("Pine Forest", "The second antenna is deep in the snow. The old drones still guard it.", 1.05f, 30),
            ("Radio Tower", "One antenna is left. Repair it and bring the signal back!", 1.15f, 40),
        };
        for (int i = 0; i < levels.Length; i++)
        {
            var data = Data<LevelData>($"LevelData_{i + 1}");
            data.number = i + 1;
            (data.title, data.story, data.enemySpeedMultiplier, data.parts) = levels[i];
            EditorUtility.SetDirty(data);
        }
    }

    // ------------------------------------------------------------ helpers, also used by UIBuilder

    public static Sprite Art(string name) => LoadSprite(Root + "Art/" + name);
    public static Sprite Tile(string name) => LoadSprite(Kenney + name);

    private static Sprite LoadSprite(string path)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path + ".png");
        return sprite != null ? sprite : throw new Exception("No sprite " + path);
    }

    public static Sprite[] Frames(string name, int count) =>
        Enumerable.Range(0, count).Select(i => Art($"{name}_{i}")).ToArray();

    /// <summary>Fills private [SerializeField] fields: Set(component, ("field", value), ...)</summary>
    public static void Set(Component target, params (string field, object value)[] values)
    {
        var serialized = new SerializedObject(target);
        foreach ((string field, object value) in values)
        {
            SerializedProperty property = serialized.FindProperty(field)
                                          ?? throw new Exception($"No field {target.GetType()}.{field}");
            switch (value)
            {
                case Array array:
                    property.arraySize = array.Length;
                    for (int i = 0; i < array.Length; i++)
                        property.GetArrayElementAtIndex(i).objectReferenceValue = (Object)array.GetValue(i);
                    break;
                case LayerMask mask: property.intValue = mask.value; break;
                case bool flag: property.boolValue = flag; break;
                case int number: property.intValue = number; break;
                case float number: property.floatValue = number; break;
                default: property.objectReferenceValue = (Object)value; break;
            }
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void Save(GameObject instance, string name)
    {
        PrefabUtility.SaveAsPrefabAsset(instance, $"{Root}Prefabs/{name}.prefab");
        Object.DestroyImmediate(instance);
    }

    public static SpriteRenderer AddSprite(GameObject target, Sprite sprite, int order)
    {
        var renderer = target.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        renderer.sharedMaterial = LevelBuilder.SpriteMaterial;
        renderer.spriteSortPoint = SpriteSortPoint.Pivot;
        return renderer;
    }

    private static BoxCollider2D AddBox(GameObject target, float width, float height, float bottom, bool trigger)
    {
        var box = target.AddComponent<BoxCollider2D>();
        box.size = new Vector2(width, height);
        box.offset = new Vector2(0f, bottom + height / 2f);
        box.isTrigger = trigger;
        return box;
    }

    private static GameObject Child(GameObject parent, string name, float y = 0f)
    {
        var child = new GameObject(name);
        child.transform.SetParent(parent.transform, false);
        child.transform.localPosition = new Vector3(0f, y);
        return child;
    }

    // ------------------------------------------------------------ world prefabs

    private static void CreateWorldPrefabs()
    {
        LayerMask wall = LayerMask.GetMask("Wall");
        GameObject spark = CreateEffect("Spark");
        Projectile playerBullet = CreateBullet("PlayerBullet", "Player/bullet_player", wall, spark);
        Projectile enemyBullet = CreateBullet("EnemyBullet", "Enemies/bullet_enemy", wall, spark);

        CreatePlayer(wall, playerBullet);
        CreateEnemy<RobotAI>("Robot", "robot", 4, 1f, wall, spark);
        CreateEnemy<RobotAI>("HeavyRobot", "heavyrobot", 4, 1.3f, wall, spark);
        CreateEnemy<DroneAI>("Drone", "drone", 2, 1f, wall, spark, enemyBullet);
        CreateEnemy<DroneAI>("BigDrone", "bigdrone", 2, 1.7f, wall, spark, enemyBullet);

        CreateItem("Part", 0, spark, Frames("Items/part", 4));
        CreateItem("Battery", 1, spark, Art("Items/battery"));
        foreach (ToolType tool in Enum.GetValues(typeof(ToolType)))
            CreateItem("Tool" + tool, 2, spark, Art("Items/tool_" + tool.ToString().ToLower()));
        CreateItem("Medkit", 3, spark, Art("Items/medkit"));
        CreateStation();
        CreateTrap();
        CreateTree();
        var tower = new GameObject("Tower");
        AddSprite(tower, Art("Items/tower"), 5);
        Save(tower, "Tower");
        CreateSign();
        CreateArrow();
        CreateAudioManager();
    }

    private static GameObject CreateEffect(string name)
    {
        var effect = new GameObject(name);
        string sprites = "Effects/" + name.ToLower();
        AddSprite(effect, Art(sprites + "_0"), 15);
        Set(effect.AddComponent<SpriteAnimator>(), ("frames", Frames(sprites, 4)), ("framesPerSecond", 14f), ("destroyAtEnd", true));
        Save(effect, name);
        return AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}Prefabs/{name}.prefab");
    }

    private static Projectile CreateBullet(string name, string sprite, LayerMask wall, GameObject spark)
    {
        var bullet = new GameObject(name);
        var body = bullet.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        var circle = bullet.AddComponent<CircleCollider2D>();
        (circle.radius, circle.isTrigger) = (0.16f, true);
        AddSprite(bullet, Art(sprite), 8);
        Set(bullet.AddComponent<Projectile>(), ("wallMask", wall), ("hitEffect", spark));
        Save(bullet, name);
        return AssetDatabase.LoadAssetAtPath<Projectile>($"{Root}Prefabs/{name}.prefab");
    }

    private static Rigidbody2D AddBody(GameObject target)
    {
        var body = target.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f; // seen from above: nothing falls
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.sleepMode = RigidbodySleepMode2D.NeverSleep; // OnTriggerStay stops for sleeping bodies
        return body;
    }

    private static void CreatePlayer(LayerMask wall, Projectile bullet)
    {
        var player = new GameObject("Player") { tag = "Player", layer = LayerMask.NameToLayer("Player") };
        AddBody(player).collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var capsule = player.AddComponent<CapsuleCollider2D>(); // round: slides around corners
        (capsule.size, capsule.offset) = (new Vector2(0.55f, 0.8f), new Vector2(0f, 0.42f));

        GameObject look = Child(player, "Look");
        SpriteRenderer picture = AddSprite(look, Art("Player/arman_down_idle_0"), 5);
        GameObject gun = Child(player, "Gun", 0.5f);
        GameObject gunLook = Child(gun, "Look");
        gunLook.transform.localPosition = new Vector3(0.15f, 0f);
        SpriteRenderer gunPicture = AddSprite(gunLook, Art("Player/blaster"), 6);
        GameObject muzzle = Child(gun, "Muzzle");
        muzzle.transform.localPosition = new Vector3(0.95f, 0f);

        var config = Data<PlayerConfig>("PlayerConfig");
        Set(player.AddComponent<PlayerShooter>(), ("config", config), ("bulletPrefab", bullet),
            ("enemyMask", (LayerMask)LayerMask.GetMask("Enemy")), ("wallMask", wall), ("gun", gun.transform),
            ("gunRenderer", gunPicture), ("muzzle", muzzle.transform));
        Set(player.AddComponent<PlayerController>(), ("config", config), ("spriteRenderer", picture),
            ("animator", look.AddComponent<SpriteAnimator>()),
            ("idleDown", Frames("Player/arman_down_idle", 1)), ("idleUp", Frames("Player/arman_up_idle", 1)),
            ("idleSide", Frames("Player/arman_side_idle", 1)), ("walkDown", Frames("Player/arman_down_walk", 4)),
            ("walkUp", Frames("Player/arman_up_walk", 4)), ("walkSide", Frames("Player/arman_side_walk", 4)));
        // Hero and blaster are drawn as one picture, so a tree cannot come between them.
        player.AddComponent<SortingGroup>().sortingOrder = 5;
        Set(player.AddComponent<PlayerHealth>(), ("config", config), ("spriteRenderer", picture));
        Save(player, "Player");
    }

    private static void CreateEnemy<T>(string name, string sprites, int moveFrames, float scale, LayerMask wall,
        GameObject spark, Projectile bullet = null) where T : EnemyBase
    {
        var root = new GameObject(name) { layer = LayerMask.NameToLayer("Enemy") };
        AddBody(root);
        AddBox(root, 0.95f, 1f, 0.15f, true); // gets hit by bullets and hurts the player
        var solid = root.AddComponent<CircleCollider2D>(); // stops at walls but does not push the player
        (solid.radius, solid.offset) = (0.38f, new Vector2(0f, 0.4f));
        solid.excludeLayers = LayerMask.GetMask("Player", "Enemy");

        GameObject look = Child(root, "Look");
        SpriteRenderer picture = AddSprite(look, Art($"Enemies/{sprites}_walk_0"), 5);
        Transform fill = CreateBar(root, 1.55f, out GameObject bar);

        var enemy = root.AddComponent<T>();
        Set(enemy, ("config", Data<EnemyConfig>("EnemyConfig_" + name)), ("wallMask", wall),
            ("spriteRenderer", picture), ("animator", look.AddComponent<SpriteAnimator>()),
            ("moveFrames", Frames($"Enemies/{sprites}_walk", moveFrames)),
            ("warningFrames", Frames($"Enemies/{sprites}_warn", 2)),
            ("attackFrames", Frames($"Enemies/{sprites}_attack", 2)),
            ("deadFrames", Frames($"Enemies/{sprites}_dead", 1)), ("deathEffect", spark),
            ("healthBar", bar), ("healthFill", fill));
        if (bullet != null) Set(enemy, ("bulletPrefab", bullet), ("playerMask", (LayerMask)LayerMask.GetMask("Player")));
        root.transform.localScale = Vector3.one * scale;
        Save(root, name);
    }

    /// <summary>A small bar over an object. Scale the returned transform by x to fill it from the left.</summary>
    private static Transform CreateBar(GameObject parent, float y, out GameObject bar)
    {
        bar = Child(parent, "Bar", y);
        AddSprite(bar, Art("Items/bar_back"), 11);
        GameObject fill = Child(bar, "Fill");
        Sprite green = Art("Items/bar_fill");
        fill.transform.localPosition = new Vector3(-green.bounds.extents.x, 0f);
        GameObject picture = Child(fill, "Picture");
        picture.transform.localPosition = new Vector3(green.bounds.extents.x, 0f);
        picture.transform.localScale = new Vector3(0.92f, 0.55f, 1f);
        AddSprite(picture, green, 12);
        return fill.transform;
    }

    private static void CreateItem(string name, int kind, GameObject spark, params Sprite[] frames)
    {
        // Every map object has its pivot at the bottom centre of the tile; the picture is in the middle.
        var item = new GameObject(name);
        AddBox(item, 0.9f, 0.9f, 0.05f, true);
        GameObject look = Child(item, "Look", 0.5f);
        AddSprite(look, frames[0], 2);
        if (frames.Length > 1) Set(look.AddComponent<SpriteAnimator>(), ("frames", frames), ("framesPerSecond", 7f));
        if (kind == 2)
        {
            // The tools are the main goal, so they must be noticed at once.
            GameObject light = Child(item, "Glow", 0.5f);
            AddSprite(light, Art("Items/glow"), 1);
            Set(item.AddComponent<FloatingItem>(), ("item", look.transform), ("glow", light.transform));
        }
        var collectible = item.AddComponent<Collectible>();
        Set(collectible, ("kind", kind), ("collectEffect", spark));
        if (kind == 2) Set(collectible, ("tool", (int)Enum.Parse<ToolType>(name.Substring(4))));
        Save(item, name);
    }

    private static void CreateStation()
    {
        var station = new GameObject("RepairStation");
        var near = station.AddComponent<CircleCollider2D>();
        (near.radius, near.offset, near.isTrigger) = (2f, new Vector2(0f, 0.4f), true);
        AddSprite(station, Art("Items/station_0"), 5);
        Set(station.AddComponent<SpriteAnimator>(), ("frames", Frames("Items/station", 2)), ("framesPerSecond", 2f));
        GameObject solid = Child(station, "Solid");
        solid.layer = LayerMask.NameToLayer("Wall");
        AddBox(solid, 1.2f, 0.7f, 0f, false);

        GameObject wave = Child(station, "Wave", 1.7f);
        AddSprite(wave, Art("Items/wave"), 9);
        Transform fill = CreateBar(station, -0.4f, out GameObject bar);
        TextMeshPro text = CreateBubble(station, 2.9f, new Vector2(6.4f, 1.2f), out GameObject bubble);
        Set(station.AddComponent<RepairStation>(), ("bubble", bubble), ("message", text), ("progressBar", bar),
            ("progressFill", fill), ("signalWave", wave));
        Save(station, "RepairStation");
    }

    private static void CreateTrap()
    {
        var trap = new GameObject("ElectricTrap");
        AddBox(trap, 0.7f, 0.6f, 0.2f, true);
        GameObject look = Child(trap, "Look", 0.5f);
        AddSprite(look, Art("Items/trap_safe_0"), 1);
        Set(trap.AddComponent<ElectricTrap>(), ("animator", look.AddComponent<SpriteAnimator>()),
            ("safeFrames", Frames("Items/trap_safe", 1)), ("warningFrames", Frames("Items/trap_warn", 2)),
            ("activeFrames", Frames("Items/trap_on", 2)));
        Save(trap, "ElectricTrap");
    }

    /// <summary>One prefab for all trees and rocks: LevelBuilder gives it the picture.</summary>
    private static void CreateTree()
    {
        var tree = new GameObject("Tree") { layer = LayerMask.NameToLayer("Wall") };
        AddSprite(tree, Art("Nature/valley_tree_0"), 5);
        var trunk = tree.AddComponent<CircleCollider2D>(); // only the trunk is solid, not the leaves
        (trunk.radius, trunk.offset) = (0.36f, new Vector2(0f, 0.38f));
        Save(tree, "Tree");
    }

    private static void CreateArrow()
    {
        var arrow = new GameObject("ObjectiveArrow");
        SpriteRenderer picture = AddSprite(arrow, Art("Items/arrow"), 16);
        Set(arrow.AddComponent<ObjectiveArrow>(), ("spriteRenderer", picture));
        Save(arrow, "ObjectiveArrow");
    }

    private static TextMeshPro CreateBubble(GameObject parent, float y, Vector2 size, out GameObject bubble)
    {
        bubble = Child(parent, "Bubble", y);
        SpriteRenderer paper = AddSprite(bubble, Art("UI/panel"), 20);
        paper.drawMode = SpriteDrawMode.Sliced;
        paper.size = size;
        var text = Child(bubble, "Text", 0.05f).AddComponent<TextMeshPro>();
        text.rectTransform.sizeDelta = size - new Vector2(0.7f, 0.5f);
        UIBuilder.Style(text, "", 4.4f, Dark);
        text.enableAutoSizing = true;
        (text.fontSizeMin, text.fontSizeMax) = (2.5f, 4.4f);
        text.GetComponent<MeshRenderer>().sortingOrder = 21;
        return text;
    }

    private static void CreateSign()
    {
        var sign = new GameObject("Sign");
        var near = sign.AddComponent<CircleCollider2D>();
        (near.radius, near.isTrigger) = (2.2f, true);
        AddSprite(Child(sign, "Look", 0.5f), Tile("Items/sign"), 1);
        CreateBubble(sign, 2.6f, new Vector2(7.6f, 1.9f), out GameObject bubble);
        Set(sign.AddComponent<TutorialSign>(), ("bubble", bubble));
        Save(sign, "Sign");
    }

    private static void CreateAudioManager()
    {
        AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}Audio/{name.ToLower()}.wav");

        var audio = new GameObject("AudioManager");
        var music = audio.AddComponent<AudioSource>();
        (music.loop, music.playOnAwake, music.volume) = (true, false, 0.45f);
        var sfx = audio.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        Set(audio.AddComponent<AudioManager>(), ("musicSource", music), ("sfxSource", sfx), ("menuMusic", Clip("music_menu")),
            ("levelMusic", Clip("music_level")), ("clips", Enum.GetNames(typeof(Sfx)).Select(Clip).ToArray()));
        PrefabUtility.SaveAsPrefabAsset(audio, Root + "Resources/AudioManager.prefab");
        Object.DestroyImmediate(audio);
    }
}
