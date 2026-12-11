using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.Tilemaps;
using static PrefabBuilder;

/// <summary>Builds the UI prefabs and the main menu scene. Called by PrefabBuilder.</summary>
public static class UIBuilder
{
    private static readonly Vector2 Middle = Vector2.one / 2f;
    private static readonly Vector2 TopLeft = new(0f, 1f);
    private static readonly Vector2 TopRight = Vector2.one;

    // ------------------------------------------------------------ helpers

    private static GameObject NewCanvas(string name, int order, out RectTransform safe)
    {
        var canvas = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.layer = LayerMask.NameToLayer("UI");
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.GetComponent<Canvas>().sortingOrder = order;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 1f;
        safe = AddRect(canvas.transform, "SafeArea", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        safe.gameObject.AddComponent<SafeArea>();
        return canvas;
    }

    private static RectTransform AddRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = LayerMask.NameToLayer("UI");
        rect.SetParent(parent, false);
        (rect.anchorMin, rect.anchorMax, rect.anchoredPosition, rect.sizeDelta) = (anchorMin, anchorMax, position, size);
        return rect;
    }

    private static Image AddImage(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var image = AddRect(parent, name, anchor, anchor, position, size).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        if (sprite.border != Vector4.zero)
        {
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1.4f;
        }
        return image;
    }

    public static void Style(TMP_Text text, string content, float size, Color color, bool outline = false)
    {
        text.font = GameFont;
        if (outline) text.fontSharedMaterial = OutlinedText;
        (text.text, text.fontSize, text.color) = (content, size, color);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
    }

    private static TMP_Text AddText(Transform parent, string name, string content, float size, Color color,
        Vector2 anchor, Vector2 position, Vector2 area, bool outline = false)
    {
        var text = AddRect(parent, name, anchor, anchor, position, area).gameObject.AddComponent<TextMeshProUGUI>();
        Style(text, content, size, color, outline);
        return text;
    }

    private static Button AddButton(Transform parent, string name, string label, string color, Vector2 anchor, Vector2 position, Vector2 size)
    {
        Image image = AddImage(parent, name, Art("UI/button_" + color), anchor, position, size);
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
        colors.disabledColor = new Color(0.6f, 0.6f, 0.65f);
        button.colors = colors;
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None; // otherwise Space would press the last button again
        button.navigation = navigation;
        if (label != null)
            AddText(button.transform, "Label", label, 40f, color == "yellow" ? Dark : Color.white, Middle, new Vector2(0f, 4f), size);
        return button;
    }

    private static Button AddIconButton(Transform parent, string name, string icon, Vector2 anchor, Vector2 position, Vector2 size)
    {
        Button button = AddButton(parent, name, null, "grey", anchor, position, size);
        AddImage(button.transform, "Icon", Art("UI/icon_" + icon), Middle, new Vector2(0f, 4f), new Vector2(54f, 54f));
        return button;
    }

    private static void AddSoundButton(Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        Button button = AddIconButton(parent, "SoundButton", "sound_on", anchor, position, size);
        Set(button.gameObject.AddComponent<SoundButton>(), ("icon", button.transform.Find("Icon").GetComponent<Image>()),
            ("soundOn", Art("UI/icon_sound_on")), ("soundOff", Art("UI/icon_sound_off")));
    }

    private static RectTransform AddDialog(GameObject canvas, Vector2 size)
    {
        // The dark sheet over the whole screen also blocks touches to the game below.
        RectTransform sheet = AddRect(canvas.transform, "Panel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        sheet.gameObject.AddComponent<Image>().color = new Color(0.13f, 0.15f, 0.25f, 0.65f);
        AddImage(sheet, "Frame", Art("UI/panel"), Middle, Vector2.zero, size);
        return sheet;
    }

    private static Image[] AddStars(Transform parent, Vector2 center, float size) =>
        Enumerable.Range(0, 3).Select(i => AddImage(parent, "Star" + (i + 1), Art("UI/star_empty"), Middle,
            center + new Vector2((i - 1) * size * 1.1f, 0f), Vector2.one * size)).ToArray();

    // ------------------------------------------------------------ screens

    public static void CreateUIPrefabs()
    {
        CreateHud();
        CreateControls();
        CreateLevelIntro();
        CreatePauseMenu();
        CreateWinLoseScreen();
        CreateLevelSelect();

        var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        Save(events, "UI/EventSystem");
    }

    private static void CreateHud()
    {
        GameObject hud = NewCanvas("HUD", 1, out RectTransform safe);
        int heartCount = AssetDatabase.LoadAssetAtPath<PlayerConfig>(Root + "Data/PlayerConfig.asset").hearts;
        Image[] hearts = Enumerable.Range(0, heartCount).Select(i => AddImage(safe, "Heart" + (i + 1), Tile("Items/heart_full"),
            TopLeft, new Vector2(52f + i * 54f, -46f), new Vector2(54f, 54f))).ToArray();
        var icon = new Vector2(50f, 50f);
        AddImage(safe, "PartIcon", Art("Items/part_0"), TopLeft, new Vector2(365f, -46f), icon);
        TMP_Text parts = AddText(safe, "Parts", "0", 40f, Color.white, TopLeft, new Vector2(450f, -46f), new Vector2(100f, 60f), true);
        AddImage(safe, "BatteryIcon", Art("Items/battery"), TopLeft, new Vector2(515f, -46f), icon);
        TMP_Text batteries = AddText(safe, "Batteries", "0/3", 40f, Color.white, TopLeft, new Vector2(606f, -46f), new Vector2(120f, 60f), true);
        parts.alignment = batteries.alignment = TextAlignmentOptions.Left;

        // The tools to find, next to the pause button.
        Image frame = AddImage(safe, "Tools", Art("UI/panel"), TopRight, new Vector2(-285f, -56f), new Vector2(300f, 84f));
        Image[] tools = System.Enum.GetNames(typeof(ToolType)).Select((name, i) => AddImage(frame.transform, name,
            Art("Items/tool_" + name.ToLower()), Middle, new Vector2((i - 1.5f) * 68f, 3f), new Vector2(56f, 56f))).ToArray();
        Button pause = AddIconButton(safe, "PauseButton", "pause", TopRight, new Vector2(-64f, -60f), new Vector2(88f, 88f));
        Set(hud.AddComponent<HUD>(), ("hearts", hearts), ("fullHeart", Tile("Items/heart_full")),
            ("emptyHeart", Tile("Items/heart_empty")), ("toolIcons", tools), ("partsText", parts), ("batteriesText", batteries), ("pauseButton", pause));
        Save(hud, "UI/HUD");
    }

    private static void CreateControls()
    {
        GameObject controls = NewCanvas("Controls", 2, out RectTransform safe);

        // The stick works anywhere in this area, not only on its picture.
        RectTransform stickArea = AddRect(safe, "Joystick", Vector2.zero, new Vector2(0.45f, 0.8f), Vector2.zero, Vector2.zero);
        stickArea.gameObject.AddComponent<Image>().color = Color.clear;
        Image stick = AddImage(stickArea, "Stick", Art("UI/round"), Vector2.zero, new Vector2(170f, 160f), new Vector2(210f, 210f));
        var stickGroup = stick.gameObject.AddComponent<CanvasGroup>();
        stickGroup.alpha = 0.6f;
        Image knob = AddImage(stick.transform, "Knob", Art("UI/knob"), Middle, Vector2.zero, new Vector2(100f, 100f));
        var joystick = stickArea.gameObject.AddComponent<Joystick>();
        Set(joystick, ("stick", stick.rectTransform), ("knob", knob.rectTransform), ("visual", stickGroup));

        // The touch area is a bit larger than the picture.
        RectTransform area = AddRect(safe, "Fire", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-150f, 145f), Vector2.one * 240f);
        area.gameObject.AddComponent<Image>().color = Color.clear;
        var fireGroup = area.gameObject.AddComponent<CanvasGroup>();
        AddImage(area, "Round", Art("UI/round"), Middle, Vector2.zero, Vector2.one * 190f);
        AddImage(area, "Icon", Art("UI/icon_fire"), Middle, new Vector2(0f, 4f), Vector2.one * 110f);
        var fire = area.gameObject.AddComponent<HoldButton>();
        Set(fire, ("visual", fireGroup));

        Set(controls.AddComponent<TouchInput>(), ("joystick", joystick), ("fire", fire));
        Save(controls, "UI/Controls");
    }

    private static void CreateLevelIntro()
    {
        GameObject intro = NewCanvas("LevelIntro", 3, out RectTransform safe);
        var group = intro.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        Image band = AddImage(safe, "Frame", Art("UI/panel"), new Vector2(0.5f, 1f), new Vector2(0f, -195f), new Vector2(820f, 170f));
        TMP_Text title = AddText(band.transform, "Title", "", 46f, Dark, Middle, new Vector2(0f, 42f), new Vector2(780f, 60f));
        TMP_Text story = AddText(band.transform, "Story", "", 28f, Dark, Middle, new Vector2(0f, -24f), new Vector2(760f, 80f));
        Set(intro.AddComponent<LevelIntro>(), ("group", group), ("title", title), ("story", story));
        Save(intro, "UI/LevelIntro");
    }

    private static void CreatePauseMenu()
    {
        GameObject canvas = NewCanvas("PauseMenu", 10, out _);
        RectTransform panel = AddDialog(canvas, new Vector2(520f, 560f));
        var size = new Vector2(380f, 100f);
        AddText(panel, "Title", "Pause", 64f, Dark, Middle, new Vector2(0f, 205f), new Vector2(400f, 80f));
        Button resume = AddButton(panel, "Resume", "Resume", "yellow", Middle, new Vector2(0f, 95f), size);
        Button restart = AddButton(panel, "Restart", "Restart", "blue", Middle, new Vector2(0f, -20f), size);
        Button menu = AddButton(panel, "Menu", "Menu", "blue", Middle, new Vector2(-54f, -135f), new Vector2(272f, 100f));
        AddSoundButton(panel, Middle, new Vector2(142f, -135f), new Vector2(96f, 100f));
        Set(canvas.AddComponent<PauseMenu>(), ("panel", panel.gameObject), ("resumeButton", resume), ("restartButton", restart),
            ("menuButton", menu));
        Save(canvas, "UI/PauseMenu");
    }

    private static void CreateWinLoseScreen()
    {
        GameObject canvas = NewCanvas("WinLoseScreen", 11, out _);
        RectTransform panel = AddDialog(canvas, new Vector2(760f, 540f));
        TMP_Text title = AddText(panel, "Title", "", 64f, Dark, Middle, new Vector2(0f, 195f), new Vector2(700f, 80f));
        Image[] stars = AddStars(panel, new Vector2(0f, 85f), 120f);
        TMP_Text details = AddText(panel, "Details", "", 38f, Dark, Middle, new Vector2(0f, -15f), new Vector2(700f, 60f));

        // The layout group closes the gap when the Next button is hidden.
        RectTransform row = AddRect(panel, "Buttons", Middle, Middle, new Vector2(0f, -150f), new Vector2(720f, 110f));
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        (layout.spacing, layout.childAlignment) = (16f, TextAnchor.MiddleCenter);
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        var size = new Vector2(214f, 100f);
        Button next = AddButton(row, "Next", "Next", "yellow", Middle, Vector2.zero, size);
        Button restart = AddButton(row, "Restart", "Restart", "blue", Middle, Vector2.zero, size);
        Button menu = AddButton(row, "Menu", "Menu", "blue", Middle, Vector2.zero, size);
        Set(canvas.AddComponent<WinLoseScreen>(), ("panel", panel.gameObject), ("title", title), ("details", details),
            ("stars", stars), ("fullStar", Art("UI/star_full")), ("emptyStar", Art("UI/star_empty")),
            ("nextButton", next), ("restartButton", restart), ("menuButton", menu));
        Save(canvas, "UI/WinLoseScreen");
    }

    private static void CreateLevelSelect()
    {
        GameObject canvas = NewCanvas("LevelSelect", 5, out _);
        RectTransform panel = AddDialog(canvas, new Vector2(960f, 580f));
        AddText(panel, "Title", "Levels", 64f, Dark, Middle, new Vector2(0f, 215f), new Vector2(400f, 80f));
        string[] names = { "Valley", "Pine Forest", "Radio Tower" };
        LevelButton[] cards = names.Select((name, i) =>
        {
            Button button = AddButton(panel, "Level" + (i + 1), null, "blue", Middle, new Vector2((i - 1) * 290f, 25f), new Vector2(264f, 270f));
            Transform card = button.transform;
            AddText(card, "Number", (i + 1).ToString(), 100f, Color.white, Middle, new Vector2(0f, 60f), new Vector2(200f, 110f), true);
            AddText(card, "Name", name, 34f, Color.white, Middle, new Vector2(0f, -22f), new Vector2(250f, 50f));
            Image[] stars = AddStars(card, new Vector2(0f, -82f), 58f);
            Image lockIcon = AddImage(card, "Lock", Art("UI/lock"), TopRight, new Vector2(-40f, -40f), new Vector2(64f, 64f));
            var levelButton = card.gameObject.AddComponent<LevelButton>();
            Set(levelButton, ("button", button), ("lockIcon", lockIcon.gameObject), ("stars", stars),
                ("fullStar", Art("UI/star_full")), ("emptyStar", Art("UI/star_empty")));
            return levelButton;
        }).ToArray();
        Button back = AddButton(panel, "Back", "Back", "yellow", Middle, new Vector2(0f, -205f), new Vector2(260f, 96f));
        Set(canvas.AddComponent<LevelSelect>(), ("levels", cards), ("backButton", back));
        Save(canvas, "UI/LevelSelect");
    }

    // ------------------------------------------------------------ main menu scene

    public static void CreateMainMenu()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        LevelBuilder.AddMainCamera();

        // An open field: the hero, the tower, a house and a few trees at the edges.
        var grid = new GameObject("Grid").AddComponent<Grid>();
        Tilemap floor = LevelBuilder.AddTilemap(grid, "Floor", -10);
        var random = new System.Random(3);
        for (int y = 6; y >= -7; y--)
        for (int x = -16; x < 16; x++)
            floor.SetTile(new Vector3Int(x, y), LevelBuilder.FloorTile("valley", random));
        foreach ((float x, float y, int kind) in new[] { (-12.2f, 1.5f, 0), (-10.4f, -5.6f, 1), (-12.6f, -4.2f, 2), (-8.3f, 3.6f, 3),
                     (12f, -5.4f, 0), (11.6f, 1.8f, 2), (4.4f, -5.7f, 4), (-4.8f, -5.2f, 4), (12.8f, 4f, 1) })
            AddProp("Tree", Art("Nature/valley_tree_" + kind), new Vector3(x, y), 1f, 5);
        AddProp("Rock", Art("Nature/valley_rock_1"), new Vector3(9.8f, -5.2f), 1f, 5);
        AddProp("Tower", Art("Items/tower"), new Vector3(7.5f, -3.5f), 1.1f, 5);
        AddProp("Arman", Art("Player/arman_down_idle_0"), new Vector3(-7.5f, -2.5f), 2.5f, 5);

        GameObject canvas = NewCanvas("MainMenu", 1, out RectTransform safe);
        AddText(safe, "Title", "LAST SIGNAL", 118f, new Color32(255, 226, 122, 255), Middle, new Vector2(0f, 220f), new Vector2(1000f, 140f), true);
        AddText(safe, "Subtitle", "Bring the radio tower back to life", 34f, Color.white, Middle, new Vector2(0f, 135f), new Vector2(900f, 50f), true);
        var size = new Vector2(380f, 104f);
        Button play = AddButton(safe, "Play", "Play", "yellow", Middle, new Vector2(0f, 35f), size);
        Button levels = AddButton(safe, "Levels", "Levels", "blue", Middle, new Vector2(0f, -85f), size);
        Button quit = AddButton(safe, "Quit", "Quit", "grey", Middle, new Vector2(0f, -205f), size);
        AddSoundButton(safe, TopRight, new Vector2(-64f, -60f), new Vector2(88f, 88f));

        GameObject select = AddPrefab("LevelSelect");
        Set(canvas.AddComponent<MainMenu>(), ("playButton", play), ("levelsButton", levels), ("quitButton", quit), ("levelSelect", select));
        select.SetActive(false);
        AddPrefab("EventSystem");
        EditorSceneManager.SaveScene(scene, Root + "Scenes/MainMenu.unity");
    }

    private static GameObject AddProp(string name, Sprite sprite, Vector3 position, float scale, int order)
    {
        var prop = new GameObject(name);
        AddSprite(prop, sprite, order);
        prop.transform.position = position;
        prop.transform.localScale = Vector3.one * scale;
        return prop;
    }

    private static GameObject AddPrefab(string name) =>
        (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}Prefabs/UI/{name}.prefab"));
}
