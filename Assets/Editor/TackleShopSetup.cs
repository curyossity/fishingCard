using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Authors the walrus's tackle shop, the Harbor's first screen: imports its art, builds the 1920 x 1080 shop canvas and binds
/// it to JournalHarborFlow in the comparison scene. The shop scene (room, walrus, hanging lamp, light and dust) comes from
/// Tools/Art/make_walrus_shop_idle.py (Scene/ and scene.json: ChatGPT's 1672 x 941 renders, scaled smoothly to the stage).
/// The stock is the hanging shop board from the Hanging Shop Pack (Docs/UIThemes/FishingShop/HangingShopPack): Board/ holds
/// its sprites and layout.json, which places every layer in the board's 1060 x 1484 pixels; the board is scaled uniformly
/// onto the stage beside the walrus. Board/stock.json (Tools/Art/make_shop_board_stock.py) says how each catalogue item
/// hangs. Categories of more than three items use the six-slot board from the Six Reel Update
/// (Docs/UIThemes/FishingShop/SixReelUpdate): layout.six.json gives its compact header, two rows of nails, the per-slot
/// statuses, the selection light group and the fixed details panel; the builder records where each shared element sits in
/// both arrangements and the view moves them. Idempotent; TackleApparatusSetup.Install re-applies the scene binding when the game scene is regenerated.
/// </summary>
public static class TackleShopSetup
{
    public const string ArtRoot = TackleArtSetup.Root + "Art/Shop/";
    public const string SceneRoot = ArtRoot + "Scene/";
    public const string HangingRoot = ArtRoot + "Hanging/";
    public const string PrefabPath = TackleArtSetup.Root + "Prefabs/TackleShop.prefab";
    /// <summary>Above the Harbor (80) and the phase canvases, below the transition overlay and the Black Market (500).</summary>
    public const int SortingOrder = 200;
    /// <summary>Reference size of the lamp's soft light (the edgeless candle-glow sprite).</summary>
    private const float LightSize = 1300;
    /// <summary>Reference size of the small glow on the lamp's chimney glass.</summary>
    private const float GlassGlowSize = 150;
    private static readonly Color DustColor = new Color32(240, 214, 160, 0);
    /// <summary>Reference size of a dust mote: a few screen pixels, about the size of the art's own pixel clusters.</summary>
    private const float MoteSize = 3;
    private const string CommonRoot = TackleArtSetup.Root + "Art/Common/";

    /// <summary>The Hanging Shop Pack's board: its art, layout.json (every layer's rectangle in board pixels) and stock.json.</summary>
    public const string BoardRoot = ArtRoot + "Board/";
    /// <summary>The board's own size, in its pixels, and where it sits on the 1920 x 1080 stage (scaled uniformly to 720 x 1008).</summary>
    public static readonly Vector2 BoardSize = new Vector2(1060, 1484);
    public static readonly Rect BoardOnStage = new Rect(1192, 36, 720, 1008);
    /// <summary>The six-slot board's layout (the Six Reel Update), beside the pack's one-row layout.json.</summary>
    public const string SixLayoutPath = BoardRoot + "layout.six.json";
    /// <summary>On the one-row board an item reaches at most this far below its eye (board px).</summary>
    public const float ReachOneRow = 360;
    /// <summary>A one-row slot's hit area: its width and how far its top sits above the nail row (board px).</summary>
    private const float SlotWidth = 316, SlotTopAboveNail = 32;
    /// <summary>Slots on the board: two rows of three on the six-slot board.</summary>
    public const int Slots = 6;
    /// <summary>The six-slot board's fixed nail stem, from just under the nail: its width and height (board px).</summary>
    private const float SixStemWidth = 20, SixStemHeight = 32;
    /// <summary>The six-slot board's peg head (Hardware/reel-peg) as drawn, and how far its top rises above the nail.</summary>
    private static readonly Vector2 SixPegSize = new Vector2(42, 44);
    private const float SixPegRise = 21;
    /// <summary>Drop shadows (right, down, opacity) of the six-slot board's statuses, peg heads and items.</summary>
    private static readonly float[] StatusShadow = { 2, 3, .76f }, SixItemShadow = { 6, 8, .63f };
    /// <summary>Sprite Editor borders (left, bottom, right, top) of the pack's resizable parts, in source pixels.</summary>
    public static readonly (string sprite, Vector4 border)[] BoardBorders =
    {
        ("Tabs/rail", new Vector4(67, 22, 67, 22)), ("Tabs/active", new Vector4(33, 30, 33, 38)),
        ("States/equipped-cloth", new Vector4(55, 23, 55, 23)), ("Tooltip/paper", new Vector4(76, 46, 76, 49)),
        ("Action/buy", new Vector4(86, 51, 86, 51)),
    };
    private static readonly Rect SetOutBox = new Rect(62, 985, 173, 47);
    /// <summary>Images in the purchase/equip flourish pool.</summary>
    private const int EffectPool = 48;
    private static readonly Color Cream = new Color32(244, 223, 181, 255);
    private static readonly Color BalanceGold = new Color32(240, 188, 76, 255), Ink = new Color32(58, 33, 18, 255), ButtonInk = new Color32(52, 29, 12, 255);
    private static readonly Color Emphasis = new Color32(46, 98, 44, 255);
    /// <summary>The six-slot details' highlight teal and the slot prices' cream.</summary>
    private static readonly Color SixEmphasis = new Color32(17, 74, 62, 255), PriceCream = new Color32(240, 210, 158, 255);
    /// <summary>The selection yellow, shared with the Black Market's signed contract outline.</summary>
    public static readonly Color SelectionOutline = new Color32(244, 198, 90, 255);
    private static readonly Color PromptBack = new Color32(33, 23, 18, 233), PromptKey = new Color32(238, 193, 138, 255);

#pragma warning disable 0649
    [Serializable] private sealed class BoardLayout { public float[] tabCenters, slotCenters; public BoardLayer[] layers; }
    /// <summary>layout.six.json, as far as JsonUtility reads it (the statuses' parts and the light offsets are mixed or nested
    /// arrays, read by SixPart and SixLights).</summary>
    [Serializable] private sealed class SixLayout
    {
        public float[] tabCenters, slotCenters;
        public float activeTabCenter, nailRow, rowPitch, reachTwoRows, slotWidth, slotTopAboveNail, slotHeight;
        public SixPeg[] pegs; public SixMotion motion; public SixStatuses statuses; public SixSelection selection; public SixText textRects;
        public BoardLayer[] header, footer, pricedAction;
    }
    [Serializable] private sealed class SixPeg { public string id; public float[] nail, eye, stateCenter, hit; }
    [Serializable] private sealed class SixMotion { public float maxAngle, idleDegrees, popScale; }
    [Serializable] private sealed class SixStatuses { public SixStatus owned, equipped, price; }
    [Serializable] private sealed class SixStatus { public float width; }
    [Serializable] private sealed class SixSelection { public string left, right; public float[] size; public float gap, offsetY; }
    [Serializable] private sealed class SixText { public float[] balance, name, description, buttonAlone, buttonPriced, buttonAmount; }
    /// <summary>One layer of layout.json: its sprite, its rectangle (x, y, width, height from the board's top left) and its
    /// optional drop shadow (right, down, black opacity).</summary>
    [Serializable] private sealed class BoardLayer { public string sprite, blend; public float[] rect, shadow; }
    [Serializable] private sealed class StockData { public StockItem[] items; }
    /// <summary>One item of stock.json: its sprite (under Art/Shop/), size in board px, pivot (its eye) and the eye's offset
    /// from its slot; interim marks older art reused until the item's board art is supplied.</summary>
    [Serializable] private sealed class StockItem { public string id, sprite; public float[] size, pivot, eye; public bool interim; }
    [Serializable] private sealed class SceneData
    {
        public int fps, frames;
        public int[] source, keeperUpper, keeperLower, lids, lid;
        public float[] lamp, flameOnLamp, glassGlowOnLamp, lampPivot, light, breath, flicker;
        public int flameFrames;
        public float flameFps, breathPixels, swayDegrees, swayCycles, dustSway, dustRise, dustAlpha;
        public DustMote[] dust;
    }
    /// <summary>One dust mote of scene.json: origin (source px), cycles per loop and phase.</summary>
    [Serializable] private sealed class DustMote { public float x, y, cycles, phase; }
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
    /// <summary>
    /// Imports every shop sprite uncompressed and without mipmaps: the scene's full-resolution renders (Scene/) and the hanging
    /// stock (Hanging/, drawn at twice the stage's resolution) filtered smoothly as they are scaled to the stage, the 6 px
    /// pixel-art coin point-filtered so it stays crisp. The inspection card's paper is 9-sliced.
    /// </summary>
    public static void ImportArt()
    {
        foreach (string file in Directory.GetFiles(ArtRoot, "*.png", SearchOption.AllDirectories))
        {
            string path = file.Replace('\\', '/');
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new InvalidOperationException("Generate the shop art first (Tools/Art/make_shop_hanging_items.py): " + path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100; importer.spritePivot = new Vector2(.5f, .5f);
            importer.spriteBorder = BoardBorder(path);
            importer.filterMode = IsPixelArt(path) ? FilterMode.Point : FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp; importer.mipmapEnabled = false;
            importer.isReadable = false; importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings); importer.SaveAndReimport();
        }
        foreach (string json in new[] { BoardRoot + "layout.json", SixLayoutPath, BoardRoot + "stock.json", SceneRoot + "scene.json" })
            AssetDatabase.ImportAsset(json, ImportAssetOptions.ForceSynchronousImport);
    }

    /// <summary>True for the shop's pixel art, shown point-filtered: the small coin sprites outside Scene/, Hanging/ and
    /// Board/. The painted board is reduced to well under its source size, so it is filtered smoothly.</summary>
    public static bool IsPixelArt(string path) => !path.StartsWith(SceneRoot) && !path.StartsWith(HangingRoot) && !path.StartsWith(BoardRoot);

    /// <summary>The 9-slice border a board sprite is imported with (zero for everything that is drawn at its own aspect).</summary>
    public static Vector4 BoardBorder(string path)
    {
        foreach (var (sprite, border) in BoardBorders) if (path == BoardRoot + sprite + ".png") return border;
        return Vector4.zero;
    }

    private static Sprite Art(string name)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + name + ".png") ?? AssetDatabase.LoadAssetAtPath<Sprite>(HangingRoot + name + ".png")
            ?? AssetDatabase.LoadAssetAtPath<Sprite>(CommonRoot + name + ".png")
            ?? AssetDatabase.LoadAssetAtPath<Sprite>(TackleBlackMarketSetup.ArtRoot + name + ".png");
        return sprite != null ? sprite : throw new InvalidOperationException("Missing Tackle Shop art: " + name);
    }

    private static T Json<T>(string path) => JsonUtility.FromJson<T>(JsonText(path));

    private static string JsonText(string path)
    {
        var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
        if (asset == null) throw new InvalidOperationException("Missing shop layout data: " + path);
        return asset.text;
    }

    /// <summary>A six-slot status part from layout.six.json (["sprite", dx, dy, width, height] from the status centre, dy
    /// down), or the price amount's rectangle for "amount".</summary>
    public static Rect SixPart(string sprite)
    {
        string json = JsonText(SixLayoutPath), number = @"\s*(-?[\d.]+)\s*";
        var match = sprite == "amount"
            ? Regex.Match(json, "\"amount\"\\s*:\\s*\\[" + number + "," + number + "," + number + "," + number + "\\]")
            : Regex.Match(json, "\\[\\s*\"" + Regex.Escape(sprite) + "\"\\s*," + number + "," + number + "," + number + "," + number + "\\]");
        if (!match.Success) throw new InvalidOperationException("layout.six.json has no status part " + sprite);
        float Value(int i) => float.Parse(match.Groups[i].Value, System.Globalization.CultureInfo.InvariantCulture);
        return new Rect(Value(1), Value(2), Value(3), Value(4));
    }

    /// <summary>The selection light group's rectangles from layout.six.json, relative to the selected nail (x, y down).</summary>
    public static Rect[] SixLights()
    {
        string json = JsonText(SixLayoutPath);
        int start = json.IndexOf("\"lightOffsets\"", StringComparison.Ordinal), end = json.IndexOf("\"lightReference\"", StringComparison.Ordinal);
        if (start < 0 || end < start) throw new InvalidOperationException("layout.six.json has no selection light offsets.");
        return Regex.Matches(json.Substring(start, end - start), @"\[\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*\]")
            .Cast<Match>().Select(m => new Rect(F(m, 1), F(m, 2), F(m, 3), F(m, 4))).ToArray();
        float F(Match m, int i) => float.Parse(m.Groups[i].Value, System.Globalization.CultureInfo.InvariantCulture);
    }

    private static Rect R(float[] r) => new Rect(r[0], r[1], r[2], r[3]);

    // ------------------------------------------------------------------------------------------------------------- screen
    /// <summary>Builds the shop canvas: the animated scene and the hanging shop board beside it, bound to TackleShopView.</summary>
    public static void BuildPrefab()
    {
        var layout = Json<BoardLayout>(BoardRoot + "layout.json");
        var six = Json<SixLayout>(SixLayoutPath);
        var stock = Json<StockData>(BoardRoot + "stock.json");
        var data = Json<SceneData>(SceneRoot + "scene.json");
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

            // The shop scene, full-stage: the room, the walrus (planted forearms, a breathing upper body with blink lids),
            // drifting dust, and the hanging lamp that swings about its chain top, with its light in front.
            var scene = Rect(stage, "Shop Scene", new Rect(0, 0, 1920, 1080));
            BuildScene(scene, data);
            BuildSetOut(stage, view);
            // The board, in its own pixels, scaled uniformly onto the stage beside the walrus.
            var shop = Rect(stage, "Stock", new Rect(0, 0, 1920, 1080));
            var board = Rect(shop, "Board", new Rect(BoardOnStage.x, BoardOnStage.y, BoardSize.x, BoardSize.y));
            board.localScale = new Vector3(BoardOnStage.width / BoardSize.x, BoardOnStage.height / BoardSize.y, 1);
            var sixLayers = new BoardLayout { layers = six.header.Concat(six.footer).Concat(six.pricedAction).ToArray() };
            var art = new Placer(new BoardArt(layout), new BoardArt(sixLayers), view.FindProperty("placements"));
            BuildHeader(board, art, six, view);
            BuildTabs(board, art, layout, six, view);
            var light = Group(board, "Selection light");
            Additive(art.One.Image(light, "Light", "States/selection-light"));
            var pegs = view.FindProperty("pegs"); pegs.arraySize = Slots;
            for (int i = 0; i < pegs.arraySize; i++) BuildPeg(board, art.One, layout, six, i, pegs.GetArrayElementAtIndex(i));
            BuildMarks(board, art.One, light, view);
            BuildTip(board, art, six, view);
            BuildPurchase(board, art, six, view);
            BuildEffects(shop, view);
            BindLayout(view, layout, six);
            BindItemArt(view, stock);
            view.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        AssetDatabase.SaveAssets();
    }

    /// <summary>The Set Out prompt in the bottom-left corner (the SPACE key cap and its label on a dark plate); Space does the same.</summary>
    private static void BuildSetOut(RectTransform stage, SerializedObject view)
    {
        var setOut = Button(stage, "Set Out", SetOutBox, null, out var face, out _);
        var plate = Image(face, "Plate", (Sprite)null, new Rect(0, 0, SetOutBox.width, SetOutBox.height)); plate.color = PromptBack;
        Text(face, "Key", "SPACE", new Rect(13, 0, 52, SetOutBox.height), 8.8f, true, PromptKey);
        var label = Text(face, "Label", "Set out", new Rect(77, 0, 90, SetOutBox.height), 28, false, Cream); label.alignment = TextAlignmentOptions.MidlineLeft;
        Bind(view, "setOut", setOut);
    }

    /// <summary>Places a board layout's layers by sprite name (and occurrence, for sprites drawn more than once).</summary>
    private sealed class BoardArt
    {
        private readonly BoardLayout layout;
        public BoardArt(BoardLayout layout) { this.layout = layout; }

        /// <summary>A layer's rectangle in board pixels (from the top left).</summary>
        public Rect Bounds(string sprite, int occurrence = 0) => R(Layer(sprite, occurrence).rect);

        /// <summary>A layer's drop shadow (right, down, opacity), or null.</summary>
        public float[] Shadow(string sprite, int occurrence = 0) => Layer(sprite, occurrence).shadow;

        /// <summary>
        /// A layer's image at its layout rectangle, offset by its parent's board origin: 9-sliced when the sprite has a border,
        /// with its drop shadow (Unity's Shadow, the layout's downward offset negated) when the layout gives one.
        /// </summary>
        public Image Image(Transform parent, string name, string sprite, int occurrence = 0, Vector2 origin = default)
        {
            var layer = Layer(sprite, occurrence); var bounds = Bounds(sprite, occurrence);
            var image = TackleShopSetup.Image(parent, name, Art("Board/" + sprite), new Rect(bounds.x - origin.x, bounds.y - origin.y, bounds.width, bounds.height));
            if (BoardBorder(BoardRoot + sprite + ".png") != Vector4.zero) { image.type = UnityEngine.UI.Image.Type.Sliced; image.fillCenter = true; }
            AddShadow(image, layer.shadow);
            return image;
        }

        private BoardLayer Layer(string sprite, int occurrence)
        {
            var matches = layout.layers.Where(l => l.sprite == sprite).ToArray();
            return occurrence < matches.Length ? matches[occurrence] : throw new InvalidOperationException("Board layout has no layer " + sprite + " #" + occurrence);
        }
    }

    /// <summary>
    /// Builds elements in the one-row arrangement (layout.json) and records where each sits on the six-slot board
    /// (layout.six.json) as a TackleShopView placement, which the view applies when the arrangement changes.
    /// </summary>
    private sealed class Placer
    {
        public readonly BoardArt One, Six;
        private readonly SerializedProperty list;
        public Placer(BoardArt one, BoardArt six, SerializedProperty list) { One = one; Six = six; this.list = list; list.arraySize = 0; }

        /// <summary>A layer drawn on both boards: built at its one-row rectangle and placed at its six-slot one (each relative
        /// to the parent's board origin in that arrangement).</summary>
        public Image Image(Transform parent, string name, string sprite, int oneOccurrence = 0, int sixOccurrence = 0, Vector2 oneOrigin = default, Vector2 sixOrigin = default)
        {
            var image = One.Image(parent, name, sprite, oneOccurrence, oneOrigin);
            Rect one = One.Bounds(sprite, oneOccurrence), six = Six.Bounds(sprite, sixOccurrence);
            Add(image.rectTransform, Offset(one, oneOrigin), Offset(six, sixOrigin), One.Shadow(sprite, oneOccurrence), Six.Shadow(sprite, sixOccurrence));
            return image;
        }

        /// <summary>Records an element's rectangle in both arrangements (top-left, in its parent) and its shadows, adding a
        /// shadow component when only one arrangement has one.</summary>
        public void Add(RectTransform rect, Rect one, Rect six, float[] oneShadow = null, float[] sixShadow = null)
        {
            int index = list.arraySize; list.arraySize = index + 1;
            var entry = list.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("rect").objectReferenceValue = rect;
            entry.FindPropertyRelative("oneRowPosition").vector2Value = new Vector2(one.x, -one.y);
            entry.FindPropertyRelative("oneRowSize").vector2Value = one.size;
            entry.FindPropertyRelative("sixPosition").vector2Value = new Vector2(six.x, -six.y);
            entry.FindPropertyRelative("sixSize").vector2Value = six.size;
            Shadow shadow = null;
            if (oneShadow != null || sixShadow != null)
            {
                shadow = rect.GetComponent<Shadow>();
                if (shadow == null) { shadow = rect.gameObject.AddComponent<Shadow>(); shadow.useGraphicAlpha = true; shadow.enabled = oneShadow != null; }
            }
            entry.FindPropertyRelative("shadow").objectReferenceValue = shadow;
            entry.FindPropertyRelative("oneRowShadow").vector3Value = Vector(oneShadow);
            entry.FindPropertyRelative("sixShadow").vector3Value = Vector(sixShadow);
        }

        /// <summary>A button's hit area, its press face and its focus corners in both arrangements.</summary>
        public void Button(Button button, Rect one, Rect six)
        {
            var root = (RectTransform)button.transform;
            Add(root, one, six);
            Add((RectTransform)root.Find("Press"), new Rect(0, 0, one.width, one.height), new Rect(0, 0, six.width, six.height));
            Add((RectTransform)root.Find("Focus"), new Rect(-8, -8, one.width + 16, one.height + 16), new Rect(-8, -8, six.width + 16, six.height + 16));
        }

        private static Rect Offset(Rect rect, Vector2 origin) => new Rect(rect.x - origin.x, rect.y - origin.y, rect.width, rect.height);
        private static Vector3 Vector(float[] shadow) => shadow != null && shadow.Length >= 3 ? new Vector3(shadow[0], shadow[1], shadow[2]) : Vector3.zero;
    }

    /// <summary>Adds a drop shadow (right, down, black opacity in board px) to a graphic; null or empty adds none.</summary>
    private static void AddShadow(Graphic graphic, float[] shadow)
    {
        if (shadow == null || shadow.Length < 3) return;
        var effect = graphic.gameObject.AddComponent<Shadow>();
        effect.effectDistance = new Vector2(shadow[0], -shadow[1]); effect.effectColor = new Color(0, 0, 0, shadow[2]); effect.useGraphicAlpha = true;
    }

    /// <summary>A full-board rectangle whose children keep board coordinates; the view moves it to carry them together.</summary>
    private static RectTransform Group(Transform board, string name) => Rect(board, name, new Rect(0, 0, BoardSize.x, BoardSize.y));

    /// <summary>
    /// The wall; the six-slot board's selection light group (three additive lights drawn for the first nail, behind the tabs
    /// and every item, moved by the view to the selected nail); the crossed hooks, title lettering and coin stack; and the
    /// Gold balance (live, right-aligned, after the coin stack), each placed for both arrangements.
    /// </summary>
    private static void BuildHeader(RectTransform board, Placer art, SixLayout six, SerializedObject view)
    {
        art.One.Image(board, "Wall", "Wall/wood-and-float");
        var sixLight = Group(board, "Selection light (six slots)");
        var nail = new Vector2(six.pegs[0].nail[0], six.pegs[0].nail[1]);
        var lights = SixLights();
        for (int i = 0; i < lights.Length; i++)
            Additive(Image(sixLight, "Light " + (i + 1), Art("Board/States/selection-light"),
                new Rect(nail.x + lights[i].x, nail.y + lights[i].y, lights[i].width, lights[i].height)));
        sixLight.gameObject.SetActive(false);
        Bind(view, "sixLight", sixLight);
        view.FindProperty("lightNail").vector2Value = nail;
        art.Image(board, "Crossed hooks", "Header/crossed-hooks");
        art.Image(board, "Title", "Lettering/shop-title");
        art.Image(board, "Coin stack", "Header/coin-stack");
        Rect box = new Rect(843, 70, 139, 70), sixBox = R(six.textRects.balance);
        var shadowBox = new Rect(box.x + 3, box.y + 4, box.width, box.height);
        var shadow = Text(board, "Gold shadow", "0", shadowBox, 44, true, new Color(0, 0, 0, .6f));
        var gold = Text(board, "Gold", "0", box, 44, true, BalanceGold);
        foreach (var text in new[] { shadow, gold }) { text.alignment = TextAlignmentOptions.MidlineRight; text.textWrappingMode = TextWrappingModes.NoWrap; }
        art.Add(shadow.rectTransform, shadowBox, new Rect(sixBox.x + 3, sixBox.y + 4, sixBox.width, sixBox.height));
        art.Add(gold.rectTransform, box, sixBox);
        Bind(view, "goldLabel", gold); Bind(view, "goldShadow", shadow);
    }

    /// <summary>The rail, the raised active tab (on its own group, moved under the open category) and the three tab buttons
    /// over their painted lettering, each placed for both arrangements.</summary>
    private static void BuildTabs(RectTransform board, Placer art, BoardLayout layout, SixLayout six, SerializedObject view)
    {
        art.Image(board, "Rail", "Tabs/rail");
        var active = Group(board, "Active tab");
        art.Image(active, "Tab", "Tabs/active");
        Rect rail = art.One.Bounds("Tabs/rail"), sixRail = art.Six.Bounds("Tabs/rail");
        string[] letters = { "Lettering/rods", "Lettering/reels", "Lettering/hooks" };
        var tabs = view.FindProperty("tabs"); tabs.arraySize = letters.Length;
        for (int i = 0; i < letters.Length; i++)
        {
            var bounds = new Rect(layout.tabCenters[i] - 140, rail.y, 280, rail.height);
            var sixBounds = new Rect(six.tabCenters[i] - 140, sixRail.y, 280, sixRail.height);
            var button = Button(board, "Tab " + (EquipmentSlot)i, bounds, null, out var face, out _);
            art.Button(button, bounds, sixBounds);
            art.Image(face, "Lettering", letters[i], 0, 0, bounds.position, sixBounds.position);
            Bind(tabs.GetArrayElementAtIndex(i), "button", button);
        }
        Bind(view, "activeTab", active);
    }

    /// <summary>
    /// One slot and its hanging item: a stable hit area (pivoted at its top centre, which the view places under the slot's
    /// nail for the open arrangement), a swing pivoted on the item's eye with the item on it (HangingItemSwing rocks and pops
    /// it), then the nail's stem and head drawn over the item, then the six-slot status under the item, which never swings.
    /// A press does not move the face; keyboard focus is shown by the details it opens, so the slot draws no focus frame.
    /// </summary>
    private static void BuildPeg(RectTransform board, BoardArt art, BoardLayout layout, SixLayout six, int index, SerializedProperty data)
    {
        int perRow = layout.slotCenters.Length, row = index / perRow;
        float firstNail = art.Bounds("Hardware/nail-head").y + 21, slot = layout.slotCenters[index % perRow], nail = firstNail + row * six.rowPitch;
        float height = art.Bounds("States/equipped-cloth").y - firstNail + SlotTopAboveNail;
        var button = Button(board, "Peg " + (index + 1), new Rect(slot - SlotWidth / 2, nail - SlotTopAboveNail, SlotWidth, height), null, out var face, out var feedback);
        var root = (RectTransform)button.transform;
        root.pivot = new Vector2(.5f, 1); root.anchoredPosition = new Vector2(slot, -(nail - SlotTopAboveNail));
        var swingRect = Rect(face, "Swing", new Rect(0, 0, 0, 0));
        TopCentre(swingRect, new Vector2(.5f, .5f), new Vector2(0, -(SlotTopAboveNail + 40)));
        var item = Image(swingRect, "Item", (Sprite)null, new Rect(0, 0, 200, 300));
        item.rectTransform.anchorMin = item.rectTransform.anchorMax = new Vector2(.5f, .5f); item.rectTransform.anchoredPosition = Vector2.zero;
        AddShadow(item, new[] { 7f, 10f, .8f });
        var stemBounds = art.Bounds("Hardware/nail-stem"); var headBounds = art.Bounds("Hardware/nail-head");
        var stem = Image(face, "Nail stem", Art("Board/Hardware/nail-stem"), new Rect(0, 0, stemBounds.width, 52));
        TopCentre(stem.rectTransform, new Vector2(.5f, 1), new Vector2(0, -(stemBounds.y - (firstNail - SlotTopAboveNail))));
        var head = Image(face, "Nail head", Art("Board/Hardware/nail-head"), new Rect(0, 0, headBounds.width, headBounds.height));
        TopCentre(head.rectTransform, new Vector2(.5f, 1), new Vector2(0, -(headBounds.y - (firstNail - SlotTopAboveNail))));
        AddShadow(head, new[] { 3f, 4f, .6f });
        // Keyboard focus opens the details, which mark the slot; the focus object stays as an empty placeholder.
        UnityEngine.Object.DestroyImmediate(button.transform.Find("Focus").GetComponent<Image>());
        var feedbackData = new SerializedObject(feedback); feedbackData.FindProperty("pressMoves").boolValue = false; feedbackData.ApplyModifiedPropertiesWithoutUndo();
        var swing = button.gameObject.AddComponent<HangingItemSwing>(); var swingData = new SerializedObject(swing);
        swingData.FindProperty("swing").objectReferenceValue = swingRect;
        // The pendulum's reference reach is in board pixels, the same distance a hook hung on the old stage-sized wall.
        swingData.FindProperty("referenceReach").floatValue = 150 * BoardSize.x / BoardOnStage.width;
        swingData.FindProperty("idlePhase").floatValue = new[] { 0f, .37f, .71f, .55f, .12f, .86f }[index % 6];
        swingData.ApplyModifiedPropertiesWithoutUndo();
        Bind(data, "button", button); Bind(data, "feedback", feedback); Bind(data, "swing", swing);
        Bind(data, "art", item); Bind(data, "stem", stem); Bind(data, "nail", head);
        Bind(data, "artShadow", item.GetComponent<Shadow>()); Bind(data, "nailShadow", head.GetComponent<Shadow>());
        BuildStatus(root, six, data);
    }

    /// <summary>
    /// The six-slot status under a slot, its parts drawn about its centre as layout.six.json gives them: the OWNED plate, the
    /// mint EQUIPPED check and lettering (one group the equip flourish fades in), the slot coin with the live price and its
    /// shadow (the view centres them together for the price's digits), and the selection triangles (the view sets their x
    /// from the shown status's width).
    /// </summary>
    private static void BuildStatus(RectTransform peg, SixLayout six, SerializedProperty data)
    {
        var status = Rect(peg, "Status", new Rect(0, 0, 0, 0));
        TopCentre(status, new Vector2(.5f, .5f), Vector2.zero);
        var owned = Part(status, "Owned", "States/owned", SixPart("States/owned"));
        var equipped = Centre(Rect(status, "Equipped", new Rect(0, 0, 0, 0)));
        var equippedGroup = equipped.gameObject.AddComponent<CanvasGroup>(); equippedGroup.blocksRaycasts = equippedGroup.interactable = false;
        Part(equipped, "Check", "States/check-mint", SixPart("States/check-mint"));
        Part(equipped, "Lettering", "States/equipped-mint", SixPart("States/equipped-mint"));
        var price = Centre(Rect(status, "Price", new Rect(0, 0, 0, 0)));
        var coin = Part(price, "Coin", "Money/slot-coin", SixPart("Money/slot-coin"));
        var amountBox = SixPart("amount");
        var shadow = Text(price, "Amount shadow", "0", new Rect(0, 0, amountBox.width, amountBox.height), 28, true, new Color(0, 0, 0, StatusShadow[2]));
        var amount = Text(price, "Amount", "0", new Rect(0, 0, amountBox.width, amountBox.height), 28, true, PriceCream);
        foreach (var text in new[] { shadow, amount })
        {
            float drop = text == shadow ? StatusShadow[1] : 0, across = text == shadow ? StatusShadow[0] : 0;
            var rect = text.rectTransform; rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(amountBox.x + across, -(amountBox.y + drop));
            text.alignment = TextAlignmentOptions.MidlineLeft; text.textWrappingMode = TextWrappingModes.NoWrap;
        }
        var size = six.selection.size;
        var left = Part(status, "Select left", six.selection.left, new Rect(-size[0], six.selection.offsetY, size[0], size[1]));
        var right = Part(status, "Select right", six.selection.right, new Rect(0, six.selection.offsetY, size[0], size[1]));
        left.gameObject.SetActive(false); right.gameObject.SetActive(false);
        status.gameObject.SetActive(false);
        Bind(data, "status", status); Bind(data, "owned", owned.gameObject); Bind(data, "equipped", equippedGroup);
        Bind(data, "price", price); Bind(data, "priceCoin", coin.rectTransform);
        Bind(data, "priceAmount", amount); Bind(data, "priceShadow", shadow);
        Bind(data, "selectLeft", left.rectTransform); Bind(data, "selectRight", right.rectTransform);
    }

    /// <summary>Centres an empty group on its parent's centre.</summary>
    private static RectTransform Centre(RectTransform rect)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = Vector2.zero;
        return rect;
    }

    /// <summary>A status part: its sprite at a rectangle about the parent's centre (x right, y down to its top), with the
    /// statuses' drop shadow.</summary>
    private static Image Part(RectTransform parent, string name, string sprite, Rect part)
    {
        var image = Image(parent, name, Art("Board/" + sprite), new Rect(0, 0, part.width, part.height));
        var rect = image.rectTransform; rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(part.x, -part.y);
        AddShadow(image, StatusShadow);
        return image;
    }

    /// <summary>Anchors a rectangle to its parent's top centre with a pivot and offset.</summary>
    private static void TopCentre(RectTransform rect, Vector2 pivot, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1); rect.pivot = pivot; rect.anchoredPosition = position;
    }

    /// <summary>
    /// The one-row board's EQUIPPED cloth (cloth, check and lettering on one non-blocking group) and selected marker, each
    /// drawn where the pack shows it (under the first and middle slots) and moved by the view; the selection light was built
    /// behind the items.
    /// </summary>
    private static void BuildMarks(RectTransform board, BoardArt art, RectTransform light, SerializedObject view)
    {
        var badge = Group(board, "Equipped");
        var badgeGroup = badge.gameObject.AddComponent<CanvasGroup>(); badgeGroup.blocksRaycasts = badgeGroup.interactable = false;
        art.Image(badge, "Cloth", "States/equipped-cloth");
        art.Image(badge, "Check", "States/check");
        art.Image(badge, "Lettering", "Lettering/equipped");
        badge.gameObject.SetActive(false);
        var marker = Group(board, "Selected");
        art.Image(marker, "Marker", "States/selected");
        marker.gameObject.SetActive(false); light.gameObject.SetActive(false);
        Bind(view, "equippedBadge", badge); Bind(view, "equippedBadgeGroup", badgeGroup);
        Bind(view, "selectedMarker", marker); Bind(view, "selectionLight", light);
    }

    /// <summary>
    /// The item details, on one group that never takes pointer hits (so it cannot steal the hover from the items above it):
    /// the parchment and rule, the live name and the ability below the rule, placed for both arrangements, and the one-row
    /// tooltip's movable pointer, coin and price (the six-slot panel shows each price under its item instead).
    /// </summary>
    private static void BuildTip(RectTransform board, Placer art, SixLayout six, SerializedObject view)
    {
        var tip = Group(board, "Tooltip");
        var group = tip.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = group.interactable = false;
        art.Image(tip, "Paper", "Tooltip/paper");
        var pointer = art.One.Image(tip, "Pointer", "Tooltip/pointer");
        var bounds = art.One.Bounds("Tooltip/pointer"); pointer.rectTransform.pivot = new Vector2(.5f, .5f);
        pointer.rectTransform.anchoredPosition = new Vector2(bounds.center.x, -bounds.center.y);
        art.Image(tip, "Rule", "Tooltip/rule");
        var nameBox = new Rect(77, 912, 693, 72);
        var name = Text(tip, "Name", "ITEM", nameBox, 40, true, Ink);
        name.alignment = TextAlignmentOptions.MidlineLeft; Fit(name, 24, 40);
        art.Add(name.rectTransform, nameBox, R(six.textRects.name));
        var coin = art.One.Image(tip, "Coin", "Money/coin");
        var price = Text(tip, "Price", "0", new Rect(864, 912, 121, 72), 40, true, Ink);
        price.alignment = TextAlignmentOptions.MidlineRight; Fit(price, 18, 40);
        var abilityBox = new Rect(73, 1032, 928, 118);
        var ability = Text(tip, "Ability", "", abilityBox, 52, false, Ink);
        ability.alignment = TextAlignmentOptions.MidlineLeft; ability.lineSpacing = -14; ability.enableAutoSizing = true;
        ability.fontSizeMin = 30; ability.fontSizeMax = 52;
        art.Add(ability.rectTransform, abilityBox, R(six.textRects.description));
        tip.gameObject.SetActive(false);
        Bind(view, "tip", tip); Bind(view, "tipPointer", pointer.rectTransform);
        Bind(view, "tipName", name); Bind(view, "tipPrice", price); Bind(view, "tipDescription", ability); Bind(view, "tipCoin", coin);
        view.FindProperty("tipPointerBelow").vector2Value = new Vector2(bounds.center.x, -bounds.center.y);
        view.FindProperty("tipPriceSpan").vector2Value = new Vector2(864, 985);
        view.FindProperty("tipStatusSpan").vector2Value = new Vector2(art.One.Bounds("Money/coin").x, 985);
    }

    /// <summary>
    /// The brass purchase button: its face, the live caption (fitted to its span), and the divider, coin and price on one
    /// group the view hides for an action without a price, each placed for both arrangements (the six-slot text rectangles
    /// are in board pixels, so the button's origin is subtracted).
    /// </summary>
    private static void BuildPurchase(RectTransform board, Placer art, SixLayout six, SerializedObject view)
    {
        Rect bounds = art.One.Bounds("Action/buy"), sixBounds = art.Six.Bounds("Action/buy");
        var action = Button(board, "Action", bounds, null, out var face, out _);
        art.Button(action, bounds, sixBounds);
        art.Image(face, "Face", "Action/buy", 0, 0, bounds.position, sixBounds.position);
        Rect Local(float[] r) => new Rect(r[0] - sixBounds.x, r[1] - sixBounds.y, r[2], r[3]);
        var captionBox = new Rect(90 - bounds.x, 1292 - bounds.y, 614, 76);
        var label = Text(face, "Caption", "BUY", captionBox, 42, true, ButtonInk);
        Fit(label, 20, 42);
        art.Add(label.rectTransform, captionBox, Local(six.textRects.buttonPriced));
        var price = Rect(face, "Price", new Rect(0, 0, bounds.width, bounds.height));
        art.Add(price, new Rect(0, 0, bounds.width, bounds.height), new Rect(0, 0, sixBounds.width, sixBounds.height));
        art.Image(price, "Divider", "Action/divider", 0, 0, bounds.position, sixBounds.position);
        art.Image(price, "Coin", "Money/coin", 1, 0, bounds.position, sixBounds.position);
        var amountBox = new Rect(834 - bounds.x, 1292 - bounds.y, 122, 76);
        var amount = Text(price, "Amount", "0", amountBox, 42, true, ButtonInk);
        Fit(amount, 20, 42);
        art.Add(amount.rectTransform, amountBox, Local(six.textRects.buttonAmount));
        Bind(view, "action", action); Bind(view, "actionFace", face.GetComponent<CanvasGroup>());
        Bind(view, "actionLabel", label); Bind(view, "actionPrice", amount); Bind(view, "actionPriceGroup", price.gameObject);
    }

    /// <summary>Fits a one-line text to its rectangle between two sizes.</summary>
    private static void Fit(TMP_Text text, float min, float max)
    {
        text.textWrappingMode = TextWrappingModes.NoWrap; text.enableAutoSizing = true; text.fontSizeMin = min; text.fontSizeMax = max;
    }

    /// <summary>
    /// Writes both arrangements the view lays the board out by: the one-row board from layout.json (nails on the pack's nail
    /// row, hit areas down to the cloth), the six-slot board from layout.six.json (its nails, pitch, reach, peg heads, fixed
    /// stems, shadows, swing tuning and caption spans), and each six-slot status centre relative to its nail.
    /// </summary>
    private static void BindLayout(SerializedObject view, BoardLayout layout, SixLayout six)
    {
        var art = new BoardArt(layout);
        var head = art.Bounds("Hardware/nail-head"); var buy = art.Bounds("Action/buy");
        float nailRow = head.y + 21, inner = BoardBorders.Single(b => b.sprite == "Action/buy").border.x;
        var one = view.FindProperty("oneRow");
        Arrangement(one, layout.tabCenters, layout.tabCenters[layout.tabCenters.Length - 1], layout.slotCenters, nailRow, 0, ReachOneRow,
            SlotWidth, SlotTopAboveNail, art.Bounds("States/equipped-cloth").y - nailRow + SlotTopAboveNail);
        Hardware(one, Art("Board/Hardware/nail-head"), head.size, nailRow - head.y, art.Bounds("Hardware/nail-stem").width, 12,
            new Vector3(3, 4, .6f), new Vector3(7, 10, .8f));
        Motion(one, 11, .35f, .1f, Emphasis);
        one.FindPropertyRelative("labelSpan").vector2Value = new Vector2(90 - buy.x, 704 - buy.x);
        one.FindPropertyRelative("labelAloneSpan").vector2Value = new Vector2(inner, buy.width - inner);

        var first = six.pegs[0];
        float eye = first.eye[1] - first.nail[1], sixButton = six.footer.Single(l => l.sprite == "Action/buy").rect[0];
        var slots = view.FindProperty("sixSlots");
        Arrangement(slots, six.tabCenters, six.activeTabCenter, six.slotCenters, six.nailRow, six.rowPitch, six.reachTwoRows,
            six.slotWidth, six.slotTopAboveNail, six.slotHeight);
        // The reel peg is centred over the stem with its top nailRise above the nail; the stem stays fixed from just under
        // the nail to SixStemHeight below it, past the eye.
        Hardware(slots, Art("Board/Hardware/reel-peg"), SixPegSize, SixPegRise, SixStemWidth, SixStemHeight - eye,
            new Vector3(StatusShadow[0], StatusShadow[1], StatusShadow[2]), new Vector3(SixItemShadow[0], SixItemShadow[1], SixItemShadow[2]));
        Motion(slots, six.motion.maxAngle, six.motion.idleDegrees, six.motion.popScale, SixEmphasis);
        float[] priced = six.textRects.buttonPriced, alone = six.textRects.buttonAlone;
        slots.FindPropertyRelative("labelSpan").vector2Value = new Vector2(priced[0] - sixButton, priced[0] + priced[2] - sixButton);
        slots.FindPropertyRelative("labelAloneSpan").vector2Value = new Vector2(alone[0] - sixButton, alone[0] + alone[2] - sixButton);

        Fill(view.FindProperty("statusOffsets"), six.pegs.Length, (p, i) =>
            p.vector2Value = new Vector2(six.pegs[i].stateCenter[0] - six.pegs[i].nail[0], six.pegs[i].stateCenter[1] - six.pegs[i].nail[1]));
        view.FindProperty("ownedWidth").floatValue = six.statuses.owned.width;
        view.FindProperty("equippedWidth").floatValue = six.statuses.equipped.width;
        view.FindProperty("priceGap").floatValue = SixPart("amount").x - SixPart("Money/slot-coin").xMax;
        view.FindProperty("triangleGap").floatValue = six.selection.gap;
        view.FindProperty("equippedCenter").floatValue = layout.slotCenters[0];
        view.FindProperty("selectedCenter").floatValue = layout.slotCenters[1];
        view.FindProperty("tipPointerCenter").floatValue = layout.slotCenters[2];
    }

    /// <summary>Writes an arrangement's tab and slot geometry.</summary>
    private static void Arrangement(SerializedProperty arrangement, float[] tabCenters, float activeTab, float[] slotCenters, float nailRow,
        float rowPitch, float reach, float slotWidth, float slotTopAboveNail, float slotHeight)
    {
        Fill(arrangement.FindPropertyRelative("tabCenters"), tabCenters.Length, (p, i) => p.floatValue = tabCenters[i]);
        Fill(arrangement.FindPropertyRelative("slotCenters"), slotCenters.Length, (p, i) => p.floatValue = slotCenters[i]);
        arrangement.FindPropertyRelative("activeTabCenter").floatValue = activeTab;
        arrangement.FindPropertyRelative("nailRow").floatValue = nailRow;
        arrangement.FindPropertyRelative("rowPitch").floatValue = rowPitch;
        arrangement.FindPropertyRelative("reach").floatValue = reach;
        arrangement.FindPropertyRelative("slotWidth").floatValue = slotWidth;
        arrangement.FindPropertyRelative("slotTopAboveNail").floatValue = slotTopAboveNail;
        arrangement.FindPropertyRelative("slotHeight").floatValue = slotHeight;
    }

    /// <summary>Writes an arrangement's nail head, stem and shadows.</summary>
    private static void Hardware(SerializedProperty arrangement, Sprite nail, Vector2 nailSize, float nailRise, float stemWidth, float stemPastEye,
        Vector3 nailShadow, Vector3 itemShadow)
    {
        arrangement.FindPropertyRelative("nail").objectReferenceValue = nail;
        arrangement.FindPropertyRelative("nailSize").vector2Value = nailSize;
        arrangement.FindPropertyRelative("nailRise").floatValue = nailRise;
        arrangement.FindPropertyRelative("stemWidth").floatValue = stemWidth;
        arrangement.FindPropertyRelative("stemPastEye").floatValue = stemPastEye;
        arrangement.FindPropertyRelative("nailShadow").vector3Value = nailShadow;
        arrangement.FindPropertyRelative("itemShadow").vector3Value = itemShadow;
    }

    /// <summary>Writes an arrangement's swing tuning and the details' highlight colour.</summary>
    private static void Motion(SerializedProperty arrangement, float maxAngle, float idleDegrees, float popScale, Color emphasis)
    {
        arrangement.FindPropertyRelative("maxAngle").floatValue = maxAngle;
        arrangement.FindPropertyRelative("idleDegrees").floatValue = idleDegrees;
        arrangement.FindPropertyRelative("popScale").floatValue = popScale;
        arrangement.FindPropertyRelative("emphasis").colorValue = emphasis;
    }

    /// <summary>
    /// The animated shop scene from scene.json (source rectangles scaled to the stage), driven by ShopKeeperIdle. Draw order:
    /// room, keeper forearms, keeper upper body with its lids, dust, lamp with its flame and glass glow, then the lamp's light
    /// in front of everything, so the lamp itself is lit too (sprites at any resolution
    /// are stretched to their rectangles; the lamp and flame are drawn at twice the stage's resolution).
    /// </summary>
    private static void BuildScene(RectTransform scene, SceneData data)
    {
        float scale = 1920f / data.source[0];
        Rect Box(int[] r) => new Rect(r[0] * scale, r[1] * scale, r[2] * scale, r[3] * scale);
        Rect FloatBox(float[] r) => new Rect(r[0] * scale, r[1] * scale, r[2] * scale, r[3] * scale);
        Image(scene, "Room", SceneArt("room"), new Rect(0, 0, 1920, 1080));
        Image(scene, "Keeper forearms", SceneArt("keeper-lower"), Box(data.keeperLower));
        var upper = Image(scene, "Keeper upper body", SceneArt("keeper-upper"), Box(data.keeperUpper));
        var lids = Image(upper.transform, "Lids", SceneArt("lids-closed"),
            Box(new[] { data.lids[0] - data.keeperUpper[0], data.lids[1] - data.keeperUpper[1], data.lids[2], data.lids[3] }));
        lids.enabled = false;
        var dust = Rect(scene, "Dust", new Rect(0, 0, 1920, 1080));
        // The lamp pivots on the point where its chain leaves the ceiling; its rectangle stays where the art put it.
        var lamp = Image(scene, "Lamp", SceneArt("lamp"), FloatBox(data.lamp));
        var lampRect = lamp.rectTransform;
        lampRect.pivot = new Vector2((data.lampPivot[0] - data.lamp[0]) / data.lamp[2], 1 - (data.lampPivot[1] - data.lamp[1]) / data.lamp[3]);
        lampRect.anchoredPosition = new Vector2(data.lampPivot[0], -data.lampPivot[1]) * scale;
        // The flame stands on the wick and rides on the lamp; it plays its own loop of frames.
        var flameFrames = Enumerable.Range(0, data.flameFrames).Select(i => SceneArt($"flame-{i:00}")).ToArray();
        var flame = Image(lampRect, "Flame", flameFrames[0], FloatBox(data.flameOnLamp));
        // A small glow on the chimney glass, in front of the flame, riding on the lamp.
        var glass = Image(lampRect, "Glass glow", Art("candle-glow"), new Rect(data.glassGlowOnLamp[0] * scale - GlassGlowSize / 2,
            data.glassGlowOnLamp[1] * scale - GlassGlowSize / 2, GlassGlowSize, GlassGlowSize));
        var glassGroup = Additive(glass);
        // The lamp's light, in front of the lamp, so the room and the lamp are lit alike.
        var light = Image(scene, "Lamp light", Art("candle-glow"),
            new Rect(data.light[0] * scale - LightSize / 2, data.light[1] * scale - LightSize / 2, LightSize, LightSize));
        var lightGroup = Additive(light);

        var idle = new SerializedObject(scene.gameObject.AddComponent<ShopKeeperIdle>());
        Bind(idle, "upperBody", upper.rectTransform); Bind(idle, "lids", lids);
        Bind(idle, "lidsHalf", SceneArt("lids-half")); Bind(idle, "lidsClosed", SceneArt("lids-closed"));
        Bind(idle, "lamp", lampRect); Bind(idle, "flame", flame); Bind(idle, "glassGlow", glassGroup); Bind(idle, "light", lightGroup);
        Fill(idle.FindProperty("flameFrames"), flameFrames.Length, (p, i) => p.objectReferenceValue = flameFrames[i]);
        idle.FindProperty("flameFramesPerSecond").floatValue = data.flameFps;
        idle.FindProperty("breathRise").floatValue = data.breathPixels * scale;
        idle.FindProperty("swayDegrees").floatValue = data.swayDegrees; idle.FindProperty("swayCycles").floatValue = data.swayCycles;
        idle.FindProperty("framesPerSecond").floatValue = data.fps; idle.FindProperty("sourceScale").floatValue = scale;
        Fill(idle.FindProperty("breath"), data.frames, (p, i) => p.floatValue = data.breath[i]);
        Fill(idle.FindProperty("lid"), data.frames, (p, i) => p.intValue = data.lid[i]);
        Fill(idle.FindProperty("flicker"), data.frames, (p, i) => p.floatValue = data.flicker[i]);
        idle.FindProperty("dustSway").floatValue = data.dustSway; idle.FindProperty("dustRise").floatValue = data.dustRise;
        idle.FindProperty("dustAlpha").floatValue = data.dustAlpha;
        Fill(idle.FindProperty("motes"), data.dust.Length, (p, i) =>
        {
            var image = Rect(dust, "Mote " + i, new Rect(0, 0, MoteSize, MoteSize)).gameObject.AddComponent<Image>();
            image.color = DustColor; image.raycastTarget = false;
            var mote = data.dust[i];
            p.FindPropertyRelative("rect").objectReferenceValue = image.rectTransform; p.FindPropertyRelative("image").objectReferenceValue = image;
            p.FindPropertyRelative("origin").vector2Value = new Vector2(mote.x, mote.y);
            p.FindPropertyRelative("cycles").floatValue = mote.cycles; p.FindPropertyRelative("phase").floatValue = mote.phase;
        });
        idle.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Draws an image as additive light (Deepwater/UI Light), faded through its own non-blocking canvas group.</summary>
    private static CanvasGroup Additive(Image image)
    {
        image.material = TackleBlackMarketSetup.CandleLightMaterial();
        var group = image.gameObject.AddComponent<CanvasGroup>(); group.interactable = group.blocksRaycasts = false;
        return group;
    }

    private static Sprite SceneArt(string name)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SceneRoot + name + ".png");
        return sprite != null ? sprite : throw new InvalidOperationException("Missing shop scene art (Tools/Art/make_walrus_shop_idle.py): " + name);
    }

    /// <summary>Sizes a serialized array and fills each element.</summary>
    private static void Fill(SerializedProperty array, int count, Action<SerializedProperty, int> set)
    {
        array.arraySize = count;
        for (int i = 0; i < count; i++) set(array.GetArrayElementAtIndex(i), i);
    }

    /// <summary>The flourish layer over the stock: a pool of hidden, non-blocking images that ShopStockEffects animates.</summary>
    private static void BuildEffects(RectTransform shop, SerializedObject view)
    {
        var layer = Rect(shop, "Effects", new Rect(0, 0, 1920, 1080));
        layer.pivot = new Vector2(.5f, .5f); layer.anchoredPosition = new Vector2(960, -540);
        var effects = layer.gameObject.AddComponent<ShopStockEffects>(); var data = new SerializedObject(effects);
        Fill(data.FindProperty("pool"), EffectPool, (p, i) =>
        {
            var image = Image(layer, "Particle " + i, (Sprite)null, new Rect(0, 0, 16, 16)); image.enabled = false;
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = image.rectTransform.pivot = new Vector2(.5f, .5f);
            image.rectTransform.anchoredPosition = Vector2.zero;
            p.objectReferenceValue = image;
        });
        data.FindProperty("coin").objectReferenceValue = Art("coin-burst");
        data.FindProperty("sparkle").objectReferenceValue = Art("sparkle");
        data.FindProperty("ring").objectReferenceValue = Art("ring");
        data.ApplyModifiedPropertiesWithoutUndo();
        Bind(view, "effects", effects);
    }

    /// <summary>Matches each catalogue item to how it hangs on the board (stock.json), by the item's stable id.</summary>
    private static void BindItemArt(SerializedObject view, StockData stock)
    {
        var catalog = AssetDatabase.FindAssets("t:TackleShopCatalog").Select(g => AssetDatabase.LoadAssetAtPath<TackleShopCatalog>(AssetDatabase.GUIDToAssetPath(g))).Single();
        var items = catalog.Items;
        var art = view.FindProperty("itemArt"); art.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
        {
            var entry = art.GetArrayElementAtIndex(i);
            var data = stock.items.SingleOrDefault(h => h.id == items[i].Id) ?? throw new InvalidOperationException("No board art for " + items[i].Id + " in stock.json");
            entry.FindPropertyRelative("id").stringValue = items[i].Id;
            entry.FindPropertyRelative("sprite").objectReferenceValue = Art(data.sprite);
            entry.FindPropertyRelative("size").vector2Value = new Vector2(data.size[0], data.size[1]);
            entry.FindPropertyRelative("pivot").vector2Value = new Vector2(data.pivot[0], data.pivot[1]);
            entry.FindPropertyRelative("eye").vector2Value = new Vector2(data.eye[0], data.eye[1]);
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

    /// <summary>A non-interactive image showing a given sprite.</summary>
    private static Image Image(Transform parent, string name, Sprite sprite, Rect bounds)
    {
        var image = Rect(parent, name, bounds).gameObject.AddComponent<Image>(); image.raycastTarget = false; image.sprite = sprite;
        return image;
    }

    private static TMP_Text Text(Transform parent, string name, string content, Rect bounds, float size, bool display, Color color)
    {
        var text = Rect(parent, name, bounds).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TackleArtSetup.Root + "Fonts/" + (display ? "PressStart2P" : "VT323") + ".asset");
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
