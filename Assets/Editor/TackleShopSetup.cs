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
/// Authors the walrus's tackle shop, the Harbor's first screen: imports its art, builds the 1920 x 1080 shop canvas and binds
/// it to JournalHarborFlow in the comparison scene. The shop scene (room, walrus, hanging lamp, light and dust) comes from
/// Tools/Art/make_walrus_shop_idle.py (Scene/ and scene.json: ChatGPT's 1672 x 941 renders, scaled smoothly to the stage).
/// The stock hangs on nails on the room's wooden wall, laid out after the clickable mockup in
/// Docs/UIThemes/FishingShop/NewDirection/HangingMockup; its art comes from Tools/Art/make_shop_hanging_items.py (Hanging/
/// and items.json). Idempotent; SlotMachineSetup.Install re-applies the scene binding when the game scene is regenerated.
/// </summary>
public static class TackleShopSetup
{
    public const string ArtRoot = TackleDiscoverArtSetup.Root + "Art/Shop/";
    public const string SceneRoot = ArtRoot + "Scene/";
    public const string HangingRoot = ArtRoot + "Hanging/";
    public const string PrefabPath = TackleDiscoverArtSetup.Root + "Prefabs/TackleShop.prefab";
    /// <summary>Above the Harbor (80) and the phase canvases, below the transition overlay and Prepare the Reels (500).</summary>
    public const int SortingOrder = 200;
    /// <summary>Reference size of the inspection card's 9-slice border (the deckled edge of tip-paper).</summary>
    public const int TipBorder = 16;
    /// <summary>Reference size of the lamp's soft light (the edgeless candle-glow sprite).</summary>
    private const float LightSize = 1300;
    /// <summary>Reference size of the small glow on the lamp's chimney glass.</summary>
    private const float GlassGlowSize = 150;
    private static readonly Color DustColor = new Color32(240, 214, 160, 0);
    /// <summary>Reference size of a dust mote: a few screen pixels, about the size of the art's own pixel clusters.</summary>
    private const float MoteSize = 3;
    private const string CommonRoot = TackleDiscoverArtSetup.Root + "Art/Common/";

    // The stock on the wall, in reference pixels (top-left origin), measured from the mockup at 1920 x 1080.
    private static readonly float[] Columns = { 1336, 1536, 1736 };
    /// <summary>The two rows of nails (six items per category); a category with three items uses the first row only.</summary>
    private static readonly float[] Rows = { 268, 586 };
    private const float ColumnWidth = 195, TabTop = 155, TabHeight = 47, UnderlineTop = 195, NailBelowPegTop = 40, PegHeight = 318;
    /// <summary>Where the inspection card goes: its top under the first row's items, or its bottom above the second row's.</summary>
    private const float TipTopBelowFirstRow = 536, TipBottomAboveSecondRow = 548;
    private static readonly Rect Title = new Rect(1240, 109, 420, 30), GoldBox = new Rect(1582, 104, 220, 40);
    private static readonly Rect Tip = new Rect(1230, TipTopBelowFirstRow, 615, 0), Caption = new Rect(1242, 903, 320, 24), Selection = new Rect(1242, 932, 320, 22);
    private static readonly Rect ActionBox = new Rect(1571, 906, 267, 55), SetOutBox = new Rect(62, 985, 173, 47);
    private const float NailSize = 15.3f;
    /// <summary>The ownership bow: its sprite's square, where its knot sits in it, and how far below the nail the knot is tied.</summary>
    private const float RibbonSize = 46, RibbonKnotY = .32f, RibbonBelowNail = 20;
    /// <summary>Images in the purchase/equip flourish pool.</summary>
    private const int EffectPool = 48;
    private static readonly Color Cream = new Color32(244, 223, 181, 255), TitleShadow = new Color32(39, 24, 14, 255), GoldText = new Color32(237, 193, 122, 255);
    private static readonly Color TabRest = new Color32(212, 186, 151, 255), TabOpen = new Color32(246, 206, 135, 255);
    private static readonly Color Ink = new Color32(64, 43, 30, 255), RoleInk = new Color32(112, 75, 51, 255), PriceInk = new Color32(103, 67, 33, 255);
    private static readonly Color CaptionText = new Color32(192, 163, 131, 255), SelectionText = new Color32(246, 223, 182, 255);
    private static readonly Color ButtonText = new Color32(255, 224, 168, 255), ButtonShadow = new Color32(56, 35, 18, 255), ButtonPrice = new Color32(255, 220, 158, 255);
    /// <summary>The selected item's outline (a warm brass yellow that stands off the dark walnut wall) and the keyboard focus
    /// outline (the title's pale cream, so focus and selection read apart when both are shown).</summary>
    private static readonly Color OutlineSelected = new Color32(244, 198, 90, 255), OutlineFocus = new Color32(244, 223, 181, 255);
    private static readonly Color PromptBack = new Color32(33, 23, 18, 233), PromptKey = new Color32(238, 193, 138, 255);

#pragma warning disable 0649
    [Serializable] private sealed class HangingData { public HangingItem[] items; }
    /// <summary>One item of items.json: its id, the eye that rests on the nail (fractions of the sprite), its size in texels
    /// and the reference pixels per texel it is shown at.</summary>
    [Serializable] private sealed class HangingItem { public string id; public float[] eye; public int[] size; public float pixel; }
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
            importer.spriteBorder = path == HangingRoot + "tip-paper.png" ? Vector4.one * TipBorder : Vector4.zero;
            importer.filterMode = IsPixelArt(path) ? FilterMode.Point : FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp; importer.mipmapEnabled = false;
            importer.isReadable = false; importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings); importer.SaveAndReimport();
        }
        foreach (string json in new[] { HangingRoot + "items.json", SceneRoot + "scene.json" })
            AssetDatabase.ImportAsset(json, ImportAssetOptions.ForceSynchronousImport);
    }

    /// <summary>True for the shop's pixel art, shown point-filtered: the 6 px coin (everything outside Scene/ and Hanging/).</summary>
    public static bool IsPixelArt(string path) => !path.StartsWith(SceneRoot) && !path.StartsWith(HangingRoot);

    private static Sprite Art(string name)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + name + ".png") ?? AssetDatabase.LoadAssetAtPath<Sprite>(HangingRoot + name + ".png")
            ?? AssetDatabase.LoadAssetAtPath<Sprite>(CommonRoot + name + ".png")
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
    /// <summary>Builds the shop canvas: the animated scene and the stock hanging on its wall, bound to TackleShopView.</summary>
    public static void BuildPrefab()
    {
        var hanging = Json<HangingData>(HangingRoot + "items.json");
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
            // The stock, straight on the room's wooden wall.
            var shop = Rect(stage, "Stock", new Rect(0, 0, 1920, 1080));
            Shadowed(shop, "Title", "TACKLE SHOP", Title, 24, true, Cream, TitleShadow, TextAlignmentOptions.MidlineLeft);
            BuildGold(shop, view);
            var tabs = view.FindProperty("tabs"); tabs.arraySize = Columns.Length;
            for (int i = 0; i < Columns.Length; i++) BuildTab(shop, i, tabs.GetArrayElementAtIndex(i));
            var pegs = view.FindProperty("pegs"); pegs.arraySize = Columns.Length * Rows.Length;
            for (int i = 0; i < pegs.arraySize; i++) BuildPeg(shop, i, pegs.GetArrayElementAtIndex(i));
            BuildPurchase(shop, view);
            BuildTip(shop, view);
            BuildEffects(shop, view);
            Bind(view, "ribbonOwned", Art("ribbon-owned")); Bind(view, "ribbonEquipped", Art("ribbon-equipped"));
            Bind(view, "nailRest", Art("nail")); Bind(view, "nailLit", Art("nail-lit"));
            BindItemArt(view, hanging);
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

    /// <summary>The Gold balance, right-aligned with its coin before it.</summary>
    private static void BuildGold(RectTransform shop, SerializedObject view)
    {
        var box = Rect(shop, "Gold", GoldBox);
        var row = box.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.childAlignment = TextAnchor.MiddleRight; row.spacing = 7; row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        var coin = Image(box, "Coin", "coin", new Rect(0, 0, 15, 15)); Fixed(coin.gameObject, 15, 15);
        var gold = Text(box, "Amount", "0", new Rect(0, 0, 60, 40), 28, false, GoldText); gold.textWrappingMode = TextWrappingModes.NoWrap;
        Bind(view, "goldLabel", gold);
    }

    /// <summary>A category tab: its name centred over its column, with the underline the open tab shows.</summary>
    private static void BuildTab(RectTransform shop, int index, SerializedProperty data)
    {
        var bounds = new Rect(Columns[index] - ColumnWidth / 2, TabTop, ColumnWidth, TabHeight);
        var button = Button(shop, "Tab " + (EquipmentSlot)index, bounds, null, out var face, out _);
        var label = Text(face, "Label", new[] { "RODS", "REELS", "HOOKS" }[index], new Rect(0, 0, ColumnWidth, TabHeight), 12.5f, true, TabRest);
        var underline = Image(face, "Underline", (Sprite)null, new Rect(0, UnderlineTop - TabTop, 70, 2)); underline.color = TabOpen; underline.enabled = false;
        underline.rectTransform.anchorMin = underline.rectTransform.anchorMax = new Vector2(.5f, 1); underline.rectTransform.pivot = new Vector2(.5f, 1);
        underline.rectTransform.anchoredPosition = new Vector2(0, -(UnderlineTop - TabTop));
        Bind(data, "button", button); Bind(data, "label", label); Bind(data, "underline", underline);
    }

    /// <summary>
    /// One nail and its hanging item: the hit area covers the column under the nail. The item and its outlines sit on a
    /// swing pivoted on the nail (HangingItemSwing rocks it and pops it on selection), so the nail stays put while they move;
    /// a press does not move the face. The view hangs each item by its eye on the nail and sizes it from its art.
    /// </summary>
    private static void BuildPeg(RectTransform shop, int index, SerializedProperty data)
    {
        float nailRow = Rows[index / Columns.Length];
        var bounds = new Rect(Columns[index % Columns.Length] - ColumnWidth / 2, nailRow - NailBelowPegTop, ColumnWidth, PegHeight);
        var button = Button(shop, "Peg " + (index + 1), bounds, null, out var face, out var feedback);
        float cx = ColumnWidth / 2, nailY = NailBelowPegTop;
        // The swing covers the face with its pivot on the nail, so the item keeps the face's top-left coordinates.
        var swingRect = Rect(face, "Swing", new Rect(0, 0, ColumnWidth, PegHeight));
        swingRect.pivot = new Vector2(cx / ColumnWidth, 1 - nailY / PegHeight); swingRect.anchoredPosition = new Vector2(cx, -nailY);
        var art = Image(swingRect, "Item", (Sprite)null, new Rect(0, 0, 180, 180));
        var outline = Image(swingRect, "Selected outline", (Sprite)null, new Rect(0, 0, 180, 180)); outline.color = OutlineSelected; outline.enabled = false;
        // The keyboard/gamepad focus outline replaces the shared focus corners: TackleButtonFeedback shows it for navigation only.
        var corners = button.transform.Find("Focus").gameObject; UnityEngine.Object.DestroyImmediate(corners);
        var focusOutline = Image(swingRect, "Focus outline", (Sprite)null, new Rect(0, 0, 180, 180)); focusOutline.color = OutlineFocus;
        focusOutline.gameObject.SetActive(false);
        // The ownership bow is tied on the item's eye, just under the nail, and swings with it.
        var ribbon = Image(swingRect, "Ribbon", "ribbon-owned", new Rect(0, 0, RibbonSize, RibbonSize));
        ribbon.rectTransform.pivot = new Vector2(.5f, 1 - RibbonKnotY);
        ribbon.rectTransform.anchoredPosition = new Vector2(cx, -(nailY + RibbonBelowNail)); ribbon.enabled = false;
        var nail = Image(face, "Nail", "nail", new Rect(cx - NailSize / 2, nailY - NailSize / 2, NailSize, NailSize));
        nail.rectTransform.pivot = new Vector2(.5f, .5f); nail.rectTransform.anchoredPosition = new Vector2(cx, -nailY);
        var feedbackData = new SerializedObject(feedback); feedbackData.FindProperty("focusCorners").objectReferenceValue = focusOutline.gameObject;
        feedbackData.FindProperty("pressMoves").boolValue = false;
        feedbackData.ApplyModifiedPropertiesWithoutUndo();
        var swing = button.gameObject.AddComponent<HangingItemSwing>(); var swingData = new SerializedObject(swing);
        swingData.FindProperty("swing").objectReferenceValue = swingRect;
        swingData.FindProperty("idlePhase").floatValue = new[] { 0f, .37f, .71f, .55f, .12f, .86f }[index % 6];
        swingData.ApplyModifiedPropertiesWithoutUndo();
        Bind(data, "button", button); Bind(data, "feedback", feedback); Bind(data, "swing", swing); Bind(data, "art", art); Bind(data, "nail", nail);
        Bind(data, "outline", outline); Bind(data, "focusOutline", focusOutline); Bind(data, "ribbon", ribbon);
    }

    /// <summary>The purchase rail: the selected item's caption and name, and the wooden Purchase / Equip button with its price.</summary>
    private static void BuildPurchase(RectTransform shop, SerializedObject view)
    {
        var caption = Text(shop, "Selected caption", "Selected hook", Caption, 19.8f, false, CaptionText); caption.alignment = TextAlignmentOptions.MidlineLeft;
        var name = Text(shop, "Selected name", "Choose a hook", Selection, 12.1f, true, SelectionText); name.alignment = TextAlignmentOptions.MidlineLeft;
        var action = Button(shop, "Action", ActionBox, null, out var face, out _);
        Image(face, "Plank", "buy-plank", new Rect(0, 0, ActionBox.width, ActionBox.height));
        var content = Rect(face, "Content", new Rect(0, 0, ActionBox.width, ActionBox.height));
        var row = content.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.childAlignment = TextAnchor.MiddleCenter; row.spacing = 9; row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        // The label's shadow is the laid-out text; the label itself rides on it two pixels higher, drawn after it.
        var shadow = Text(content, "Label", "PURCHASE", default, 12.5f, true, ButtonShadow);
        var label = Text(shadow.transform, "Text", "PURCHASE", default, 12.5f, true, ButtonText);
        shadow.textWrappingMode = label.textWrappingMode = TextWrappingModes.NoWrap;
        Stretch(label.rectTransform); label.rectTransform.anchoredPosition = new Vector2(0, 2);
        var price = Rect(content, "Price", new Rect(0, 0, 60, 30));
        var priceRow = price.gameObject.AddComponent<HorizontalLayoutGroup>();
        priceRow.childAlignment = TextAnchor.MiddleLeft; priceRow.spacing = 5; priceRow.childControlWidth = priceRow.childControlHeight = true;
        priceRow.childForceExpandWidth = priceRow.childForceExpandHeight = false;
        var coin = Image(price, "Coin", "coin", new Rect(0, 0, 15, 15)); Fixed(coin.gameObject, 15, 15);
        var amount = Text(price, "Amount", "0", new Rect(0, 0, 40, 30), 26, false, ButtonPrice); amount.textWrappingMode = TextWrappingModes.NoWrap;
        price.gameObject.SetActive(false);
        Bind(view, "selectedCaption", caption); Bind(view, "selectedName", name);
        Bind(view, "action", action); Bind(view, "actionFace", face.GetComponent<CanvasGroup>());
        Bind(view, "actionLabel", label); Bind(view, "actionLabelShadow", shadow); Bind(view, "actionPrice", amount); Bind(view, "actionPriceGroup", price.gameObject);
    }

    /// <summary>
    /// The inspection card: deckled paper (9-sliced) that grows with its text, pointing up at the inspected item, holding the
    /// name, the phase its category shapes, the ability and the price row. It never takes pointer hits, so it cannot steal
    /// the hover from the items above it.
    /// </summary>
    private static void BuildTip(RectTransform shop, SerializedObject view)
    {
        var tip = Image(shop, "Inspection card", "tip-paper", new Rect(Tip.x, Tip.y, Tip.width, 200));
        tip.type = UnityEngine.UI.Image.Type.Sliced;
        var group = tip.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = group.interactable = false;
        var column = tip.gameObject.AddComponent<VerticalLayoutGroup>();
        column.padding = new RectOffset(19, 19, 18, 14); column.spacing = 0;
        column.childControlWidth = column.childControlHeight = true; column.childForceExpandWidth = true; column.childForceExpandHeight = false;
        tip.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var point = Image(tip.transform, "Point", "tip-point", new Rect(0, 0, 24, 12));
        point.rectTransform.pivot = new Vector2(.5f, 0); point.rectTransform.anchoredPosition = new Vector2(Tip.width / 2, -2);
        point.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        var name = Text(tip.transform, "Name", "ITEM", default, 16, true, Ink); name.alignment = TextAlignmentOptions.TopLeft;
        var role = Text(tip.transform, "Role", "", default, 9.4f, true, RoleInk); role.alignment = TextAlignmentOptions.TopLeft;
        role.margin = new Vector4(0, 12, 0, 4);
        var description = Text(tip.transform, "Ability", "", default, 27, false, Ink); description.alignment = TextAlignmentOptions.TopLeft;
        description.lineSpacing = -8; description.margin = new Vector4(0, 4, 0, 8);
        var price = Rect(tip.transform, "Price", default);
        var row = price.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.childAlignment = TextAnchor.MiddleLeft; row.spacing = 6; row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        var coin = Image(price, "Coin", "coin", new Rect(0, 0, 15, 15)); Fixed(coin.gameObject, 15, 15);
        var amount = Text(price, "Amount", "", default, 26, false, PriceInk); amount.textWrappingMode = TextWrappingModes.NoWrap;
        tip.gameObject.SetActive(false);
        Bind(view, "tip", tip.rectTransform); Bind(view, "tipPoint", point.rectTransform);
        view.FindProperty("tipTopBelowFirstRow").floatValue = TipTopBelowFirstRow;
        view.FindProperty("tipBottomAboveSecondRow").floatValue = TipBottomAboveSecondRow;
        view.FindProperty("pegsPerRow").intValue = Columns.Length;
        Bind(view, "tipName", name); Bind(view, "tipRole", role); Bind(view, "tipDescription", description);
        Bind(view, "tipCoin", coin); Bind(view, "tipPrice", amount);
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

    /// <summary>Matches each catalogue item to its hanging sprite, outline, size and eye by the item's stable id.</summary>
    private static void BindItemArt(SerializedObject view, HangingData hanging)
    {
        var catalog = AssetDatabase.FindAssets("t:TackleShopCatalog").Select(g => AssetDatabase.LoadAssetAtPath<TackleShopCatalog>(AssetDatabase.GUIDToAssetPath(g))).Single();
        var items = catalog.Items;
        var art = view.FindProperty("itemArt"); art.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
        {
            var entry = art.GetArrayElementAtIndex(i);
            var data = hanging.items.SingleOrDefault(h => h.id == items[i].Id) ?? throw new InvalidOperationException("No hanging art for " + items[i].Id);
            entry.FindPropertyRelative("id").stringValue = items[i].Id;
            entry.FindPropertyRelative("sprite").objectReferenceValue = Art("item-" + items[i].Id);
            entry.FindPropertyRelative("outline").objectReferenceValue = Art("outline-" + items[i].Id);
            entry.FindPropertyRelative("size").vector2Value = new Vector2(data.size[0], data.size[1]) * data.pixel;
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

    /// <summary>A line of text with a hard drop shadow: a darker copy of it two pixels lower, drawn first.</summary>
    private static TMP_Text Shadowed(Transform parent, string name, string content, Rect bounds, float size, bool display, Color color, Color shadow, TextAlignmentOptions alignment)
    {
        var back = Text(parent, name + " shadow", content, new Rect(bounds.x, bounds.y + 2, bounds.width, bounds.height), size, display, shadow);
        var text = Text(parent, name, content, bounds, size, display, color);
        back.alignment = text.alignment = alignment;
        return text;
    }

    /// <summary>Gives a layout child a fixed size.</summary>
    private static void Fixed(GameObject child, float width, float height)
    {
        var element = child.AddComponent<LayoutElement>(); element.minWidth = element.preferredWidth = width; element.minHeight = element.preferredHeight = height;
    }

    /// <summary>Stretches a rectangle over its parent.</summary>
    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, .5f); rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void Bind(SerializedObject data, string property, UnityEngine.Object value)
    {
        var field = data.FindProperty(property) ?? throw new InvalidOperationException("Missing serialized field: " + property);
        field.objectReferenceValue = value;
    }

    private static void Bind(SerializedProperty data, string property, UnityEngine.Object value) => data.FindPropertyRelative(property).objectReferenceValue = value;
}
