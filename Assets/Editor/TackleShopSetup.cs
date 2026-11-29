using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Authors the walrus's tackle shop, the Harbor's first screen: imports its pixel art (Tools/Art/make_shop_ui.py and
/// make_keeper_idle.py write it, with layout.json and keeper-idle.json), builds the 1920 x 1080 shop canvas from those native
/// rectangles at 4x, and binds it to JournalHarborFlow in the comparison scene. Idempotent; SlotMachineSetup.Install re-applies
/// the scene binding when the game scene is regenerated.
/// </summary>
public static class TackleShopSetup
{
    public const string ArtRoot = TackleDiscoverArtSetup.Root + "Art/Shop/";
    public const string IdleRoot = ArtRoot + "KeeperIdle/";
    public const string PrefabPath = TackleDiscoverArtSetup.Root + "Prefabs/TackleShop.prefab";
    /// <summary>Above the Harbor (80) and the phase canvases, below the transition overlay and Prepare the Reels (500).</summary>
    public const int SortingOrder = 200;
    /// <summary>Reference pixels per native art pixel: the shop art is drawn on a 480 x 270 grid.</summary>
    public const int Scale = 4;
    private const string CommonRoot = TackleDiscoverArtSetup.Root + "Art/Common/";
    private static readonly Color Cream = new Color32(222, 211, 165, 255), Ink = new Color32(58, 46, 34, 255), Brass = new Color32(238, 196, 102, 255);
    private static readonly Color Gold = new Color32(196, 152, 66, 255), TextCream = new Color32(222, 210, 182, 255), Muted = new Color32(190, 178, 152, 255);

#pragma warning disable 0649
    [Serializable] private sealed class Layout
    {
        public int[] scene, board, plankHeader, plankAction, header, button;
        public int sceneShift, lift;
        public TabLayout[] tabs;
        public SheetLayout sheet;
        public CellLayout[] cells;
    }
    [Serializable] private sealed class TabLayout { public int[] rect, rest, open, icon; }
    [Serializable] private sealed class SheetLayout { public int[] rect, sprite, art, nameBand, priceBand; public int textX; }
    [Serializable] private sealed class CellLayout { public int[] rect, icon, band, pin, rest, lifted; }
    [Serializable] private sealed class Idle { public int fps, frames; public int[] box, lampDim; }
#pragma warning restore 0649

    /// <summary>Builds the shop and installs it into the open, saved comparison scene.</summary>
    [MenuItem("Fishing Cards/UI/Tackle Apparatus/Install Tackle Shop")]
    public static void InstallCurrentScene()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty) throw new InvalidOperationException("Open a saved game scene outside Play Mode.");
        BuildAll();
        Install(scene); EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the Tackle Shop binding.");
        AssetDatabase.SaveAssets();
    }

    /// <summary>Imports the art and builds the shop prefab.</summary>
    public static void BuildAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Author the Tackle Shop outside Play Mode.");
        ImportArt(); BuildPrefab(); AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------------------------------------------------- art
    /// <summary>Imports every shop sprite point-filtered, uncompressed and without mipmaps, so the 4x pixel grid stays crisp.</summary>
    public static void ImportArt()
    {
        foreach (string file in Directory.GetFiles(ArtRoot, "*.png", SearchOption.AllDirectories))
        {
            string path = file.Replace('\\', '/');
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new InvalidOperationException("Generate the shop art first (Tools/Art/make_shop_ui.py): " + path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100; importer.spritePivot = new Vector2(.5f, .5f); importer.spriteBorder = Vector4.zero;
            importer.filterMode = FilterMode.Point; importer.wrapMode = TextureWrapMode.Clamp; importer.mipmapEnabled = false;
            importer.isReadable = false; importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings); importer.SaveAndReimport();
        }
        foreach (string json in new[] { ArtRoot + "layout.json", IdleRoot + "keeper-idle.json" })
            AssetDatabase.ImportAsset(json, ImportAssetOptions.ForceSynchronousImport);
    }

    private static Sprite Art(string name)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + name + ".png") ?? AssetDatabase.LoadAssetAtPath<Sprite>(CommonRoot + name + ".png")
            ?? AssetDatabase.LoadAssetAtPath<Sprite>(TackleBlackMarketSetup.ArtRoot + name + ".png");
        return sprite != null ? sprite : throw new InvalidOperationException("Missing Tackle Shop art: " + name);
    }

    private static T Json<T>(string path)
    {
        var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
        if (asset == null) throw new InvalidOperationException("Missing shop layout data: " + path);
        return JsonUtility.FromJson<T>(asset.text);
    }

    // ------------------------------------------------------------------------------------------------------------- screen
    /// <summary>Builds the shop canvas: the animated scene, the board and its native text, bound to TackleShopView.</summary>
    public static void BuildPrefab()
    {
        var layout = Json<Layout>(ArtRoot + "layout.json");
        var idle = Json<Idle>(IdleRoot + "keeper-idle.json");
        var root = new GameObject("Tackle Shop", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(TackleShopView));
        try
        {
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = SortingOrder;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root.AddComponent<Image>().color = new Color32(16, 13, 22, 255);
            var stage = Rect(root.transform, "1920x1080 Stage", new Rect(0, 0, 1920, 1080));
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(.5f, .5f); stage.anchoredPosition = Vector2.zero;
            var view = new SerializedObject(root.GetComponent<TackleShopView>());

            // The shop scene: room, the animated keeper, then the counter front over his lower body.
            var scene = Rect(stage, "Shop Scene", Native(layout.scene));
            var room = Image(scene, "Room", "shop-room", Native(layout.scene));
            int[] box = idle.box;
            var keeper = Image(scene, "Keeper", null, Native(new[] { box[0] - layout.sceneShift, box[1], box[2] - box[0], box[3] - box[1] }));
            var counter = Image(scene, "Counter", "shop-counter", Native(layout.scene));
            var frames = Enumerable.Range(0, idle.frames).Select(i => AssetDatabase.LoadAssetAtPath<Sprite>(IdleRoot + $"keeper-{i:000}.png")).ToArray();
            if (frames.Any(f => f == null)) throw new InvalidOperationException("Missing keeper idle frames; run Tools/Art/make_keeper_idle.py.");
            keeper.sprite = frames[0];
            var keeperIdle = new SerializedObject(scene.gameObject.AddComponent<ShopKeeperIdle>());
            Bind(keeperIdle, "keeper", keeper); Bind(keeperIdle, "room", room); Bind(keeperIdle, "counter", counter);
            Bind(keeperIdle, "roomLit", Art("shop-room")); Bind(keeperIdle, "roomDim", Art("shop-room-dim"));
            Bind(keeperIdle, "counterLit", Art("shop-counter")); Bind(keeperIdle, "counterDim", Art("shop-counter-dim"));
            keeperIdle.FindProperty("framesPerSecond").floatValue = idle.fps;
            var frameList = keeperIdle.FindProperty("frames"); frameList.arraySize = frames.Length;
            for (int i = 0; i < frames.Length; i++) frameList.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
            var lamp = keeperIdle.FindProperty("lampDim"); lamp.arraySize = idle.lampDim.Length;
            for (int i = 0; i < idle.lampDim.Length; i++) lamp.GetArrayElementAtIndex(i).boolValue = idle.lampDim[i] != 0;
            keeperIdle.ApplyModifiedPropertiesWithoutUndo();
            // The Set Out prompt on the counter front; Space does the same.
            var setOut = Button(scene, "Set Out", new Rect(176, 1004, 800, 52), null, out var setOutFace, out _);
            Text(setOutFace, "Prompt", "PRESS SPACE TO PREPARE THE REELS", new Rect(0, 0, 800, 52), 16, true, Muted);

            // The board and everything pinned inside its frame.
            Image(stage, "Board", "board", Box(layout.board));
            var tabs = view.FindProperty("tabs"); tabs.arraySize = layout.tabs.Length;
            for (int i = 0; i < layout.tabs.Length; i++) BuildTab(stage, i, layout.tabs[i], tabs.GetArrayElementAtIndex(i));
            Image(stage, "Header plank", "plank-header", Native(layout.plankHeader));
            int[] h = layout.header;
            var category = Text(stage, "Category", "RODS", Native(new[] { h[0] + 6, h[1], 60, h[3] - h[1] }), 20, true, Gold); category.alignment = TextAlignmentOptions.MidlineLeft;
            var gold = Text(stage, "Gold", "0", Native(new[] { h[2] - 60, h[1], 45, h[3] - h[1] }), 36, false, TextCream); gold.alignment = TextAlignmentOptions.MidlineRight;
            Image(stage, "Gold coin", "coin", Native(new[] { h[2] - 13, (h[1] + h[3]) / 2 - 3, 6, 6 }));
            BuildSheet(stage, layout.sheet, view);
            var cards = view.FindProperty("cards"); cards.arraySize = layout.cells.Length;
            for (int i = 0; i < layout.cells.Length; i++) BuildCard(stage, i, layout.cells[i], cards.GetArrayElementAtIndex(i));
            var action = Button(stage, "Action", Box(layout.button), null, out var actionFace, out _);
            int[] b = layout.button, p = layout.plankAction;
            var plank = Image(actionFace, "Plank", "plank-action", Native(new[] { p[0] - b[0], p[1] - b[1], p[2], p[3] }));
            var actionLabel = Text(actionFace, "Label", "PURCHASE", Native(new[] { 0, 0, b[2] - b[0], b[3] - b[1] }), 24, true, Cream);
            actionLabel.rectTransform.anchoredPosition += new Vector2(0, -2);

            Bind(view, "categoryLabel", category); Bind(view, "goldLabel", gold);
            Bind(view, "action", action); Bind(view, "setOut", setOut); Bind(view, "actionPlank", plank); Bind(view, "actionLabel", actionLabel);
            Bind(view, "actionLit", Art("plank-action")); Bind(view, "actionDim", Art("plank-action-dim"));
            view.FindProperty("lift").floatValue = layout.lift * Scale;
            BindItemArt(view);
            view.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        AssetDatabase.SaveAssets();
    }

    /// <summary>A category tab: resting and lifted paper inside the pressable face, and the icon that lifts with the tab.</summary>
    private static void BuildTab(RectTransform stage, int index, TabLayout tab, SerializedProperty data)
    {
        var button = Button(stage, "Tab " + (EquipmentSlot)index, Native(tab.rect), "card-corners", out var press, out _);
        var rest = Image(press, "Rest paper", $"tab-{index}-rest", Native(tab.rest)).gameObject;
        var open = Image(press, "Open paper", $"tab-{index}-open", Native(tab.open)).gameObject; open.SetActive(false);
        var face = Rect(press, "Face", Native(new[] { 0, 0, tab.rect[2], tab.rect[3] }));
        var icon = Image(face, "Icon", $"tab-{index}-icon-dim", Native(new[] { tab.icon[0], tab.icon[1], tab.icon[2], tab.icon[2] }));
        Bind(data, "button", button); Bind(data, "restPaper", rest); Bind(data, "openPaper", open); Bind(data, "face", face); Bind(data, "icon", icon);
        Bind(data, "iconLit", Art($"tab-{index}-icon")); Bind(data, "iconDim", Art($"tab-{index}-icon-dim"));
    }

    /// <summary>The selected item's sheet: large art, the name in the dark title band, the ability in ink, the price row.</summary>
    private static void BuildSheet(RectTransform stage, SheetLayout sheet, SerializedObject view)
    {
        Image(stage, "Sheet", "sheet", Native(sheet.sprite));
        var art = Image(stage, "Preview art", "item-driftwood_rod-40", Native(new[] { sheet.art[0], sheet.art[1], sheet.art[2], sheet.art[2] }));
        int[] n = sheet.nameBand, p = sheet.priceBand, r = sheet.rect;
        var name = Text(stage, "Name", "ITEM", Native(new[] { n[0], n[1], n[2] - n[0], n[3] - n[1] }), 16, true, Cream);
        name.rectTransform.anchoredPosition += new Vector2(0, -2); name.enableAutoSizing = true; name.fontSizeMin = 10; name.fontSizeMax = 16;
        var ability = Text(stage, "Ability", "", Native(new[] { sheet.textX, r[1] + 16, r[2] - sheet.textX - 5, p[1] - r[1] - 17 }), 26, false, Ink);
        ability.alignment = TextAlignmentOptions.TopLeft; ability.lineSpacing = -22; ability.overflowMode = TextOverflowModes.Ellipsis;
        var coin = Image(stage, "Price coin", "coin", Native(new[] { p[0] + 6, (p[1] + p[3]) / 2 - 3, 6, 6 }));
        var price = Text(stage, "Price", "0", Native(new[] { p[0] + 15, p[1], p[2] - p[0] - 17, p[3] - p[1] }), 32, false, Cream);
        price.alignment = TextAlignmentOptions.MidlineLeft;
        var state = Text(stage, "State", "OWNED", Native(new[] { p[0], p[1], p[2] - p[0], p[3] - p[1] }), 12, true, Brass);
        state.rectTransform.anchoredPosition += new Vector2(0, -2);
        Bind(view, "previewArt", art); Bind(view, "previewCoin", coin); Bind(view, "previewName", name); Bind(view, "previewAbility", ability);
        Bind(view, "previewPrice", price); Bind(view, "previewState", state);
    }

    /// <summary>One item place: the card (resting and lifted paper) with its art and price row, and the lone pin for empty places.</summary>
    private static void BuildCard(RectTransform stage, int index, CellLayout cell, SerializedProperty data)
    {
        var pin = Image(stage, "Pin " + (index + 1), "pin", Native(new[] { cell.rect[0] + cell.pin[0], cell.rect[1] + cell.pin[1], 3, 3 })).gameObject;
        var button = Button(stage, "Card " + (index + 1), Native(cell.rect), "card-corners", out var press, out _);
        var rest = Image(press, "Rest paper", $"card-{index}-rest", Native(cell.rest)).gameObject;
        var lifted = Image(press, "Lifted paper", $"card-{index}-lifted", Native(cell.lifted)).gameObject; lifted.SetActive(false);
        var face = Rect(press, "Face", Native(new[] { 0, 0, cell.rect[2], cell.rect[3] }));
        var art = Image(face, "Art", "item-driftwood_rod-26", Native(new[] { cell.icon[0], cell.icon[1], cell.icon[2], cell.icon[2] }));
        int[] band = cell.band;
        var coin = Image(face, "Coin", "coin", Native(new[] { band[0] + 9, (band[1] + band[3]) / 2 - 3, 6, 6 }));
        var price = Text(face, "Price", "0", Native(new[] { band[0] + 17, band[1], band[2] - band[0] - 17, band[3] - band[1] }), 30, false, Cream);
        price.alignment = TextAlignmentOptions.MidlineLeft;
        var state = Text(face, "State", "OWNED", Native(new[] { band[0], band[1], band[2] - band[0], band[3] - band[1] }), 10, true, Cream);
        state.rectTransform.anchoredPosition += new Vector2(0, -2);
        Bind(data, "button", button); Bind(data, "restPaper", rest); Bind(data, "liftedPaper", lifted); Bind(data, "pin", pin);
        Bind(data, "face", face); Bind(data, "art", art); Bind(data, "coin", coin); Bind(data, "price", price); Bind(data, "state", state);
    }

    /// <summary>Matches each catalogue item to its card and preview sprites by the item's stable id.</summary>
    private static void BindItemArt(SerializedObject view)
    {
        var catalog = AssetDatabase.FindAssets("t:TackleShopCatalog").Select(g => AssetDatabase.LoadAssetAtPath<TackleShopCatalog>(AssetDatabase.GUIDToAssetPath(g))).Single();
        var items = catalog.Items;
        var art = view.FindProperty("itemArt"); art.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
        {
            var entry = art.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("id").stringValue = items[i].Id;
            entry.FindPropertyRelative("card").objectReferenceValue = Art($"item-{items[i].Id}-26");
            entry.FindPropertyRelative("preview").objectReferenceValue = Art($"item-{items[i].Id}-40");
        }
    }

    // ------------------------------------------------------------------------------------------------------------- scene
    /// <summary>Instantiates the shop beside the Harbor (hidden; the Harbor opens it) and binds it as the Harbor's first screen.</summary>
    public static void Install(Scene scene)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null) return;
        var harbor = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<JournalHarborFlow>(true)).SingleOrDefault();
        if (harbor == null) return;
        var shop = harbor.Shop ?? scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TackleShopView>(true)).SingleOrDefault();
        if (shop == null) shop = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, scene)).GetComponent<TackleShopView>();
        if (shop.transform.parent != null) shop.transform.SetParent(null, false);
        var harborData = new SerializedObject(harbor); harborData.FindProperty("shop").objectReferenceValue = shop; harborData.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.RecordPrefabInstancePropertyModifications(harbor);
        shop.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------------------------------------------------- helpers
    /// <summary>A native (x, y, w, h) rectangle in reference pixels.</summary>
    private static Rect Native(int[] r) => new Rect(r[0] * Scale, r[1] * Scale, r[2] * Scale, r[3] * Scale);

    /// <summary>A native (x0, y0, x1, y1) box in reference pixels (layout.json's board, header, button and sheet boxes).</summary>
    private static Rect Box(int[] r) => new Rect(r[0] * Scale, r[1] * Scale, (r[2] - r[0]) * Scale, (r[3] - r[1]) * Scale);

    private static RectTransform Rect(Transform parent, string name, Rect bounds)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; rect.SetParent(parent, false);
        Place(rect, bounds); return rect;
    }

    /// <summary>Top-left reference geometry inside the 1920 x 1080 stage (or a parent laid out the same way).</summary>
    private static void Place(RectTransform rect, Rect bounds)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); rect.anchoredPosition = new Vector2(bounds.x, -bounds.y); rect.sizeDelta = bounds.size;
        rect.localScale = Vector3.one; rect.localRotation = Quaternion.identity;
    }

    private static Image Image(Transform parent, string name, string sprite, Rect bounds)
    {
        var image = Rect(parent, name, bounds).gameObject.AddComponent<Image>(); image.raycastTarget = false;
        if (sprite != null) image.sprite = Art(sprite);
        return image;
    }

    private static TMP_Text Text(Transform parent, string name, string content, Rect bounds, float size, bool display, Color color)
    {
        var text = Rect(parent, name, bounds).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TackleDiscoverArtSetup.Root + "Fonts/" + (display ? "PressStart2P" : "VT323") + ".asset");
        text.text = content; text.fontSize = size; text.color = color; text.raycastTarget = false; text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal; return text;
    }

    /// <summary>
    /// A button with the Tackle press feedback: the face moves down on press while the hit area stays put; focus marks show on
    /// hover or keyboard/gamepad focus. corners names a 9-sliced corner sprite drawn around the button; null uses the shared marks.
    /// </summary>
    private static Button Button(Transform parent, string name, Rect bounds, string corners, out RectTransform press, out TackleButtonFeedback feedback)
    {
        var rect = Rect(parent, name, bounds); var hit = rect.gameObject.AddComponent<Image>(); hit.color = Color.clear;
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = hit; button.transition = Selectable.Transition.None;
        press = Rect(rect, "Press", new Rect(0, 0, bounds.width, bounds.height)); press.gameObject.AddComponent<CanvasGroup>();
        var focus = Image(rect, "Focus", corners ?? "focus-corners", new Rect(-8, -8, bounds.width + 16, bounds.height + 16));
        if (corners != null) focus.type = UnityEngine.UI.Image.Type.Sliced;
        focus.gameObject.SetActive(false);
        feedback = rect.gameObject.AddComponent<TackleButtonFeedback>(); var data = new SerializedObject(feedback);
        data.FindProperty("visual").objectReferenceValue = press; data.FindProperty("focusCorners").objectReferenceValue = focus.gameObject; data.ApplyModifiedPropertiesWithoutUndo();
        return button;
    }

    private static void Bind(SerializedObject data, string property, UnityEngine.Object value)
    {
        var field = data.FindProperty(property) ?? throw new InvalidOperationException("Missing serialized field: " + property);
        field.objectReferenceValue = value;
    }

    private static void Bind(SerializedProperty data, string property, UnityEngine.Object value) => data.FindPropertyRelative(property).objectReferenceValue = value;
}
