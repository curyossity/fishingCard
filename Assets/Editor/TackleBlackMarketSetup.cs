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
/// Authors the Black Market: imports its pixel art (Tools/Art/make_black_market_art.py), creates the prototype contract
/// content and pool, builds the contract screen shown between the Harbor and Set Sail, adds the contract tab to the
/// YOUR RIG cabinet of every Tackle phase, and binds the Harbor and controller in the comparison scene. Idempotent; the
/// phase tab is chained from TackleCardTooltipSetup.ConfigurePhase so phase regeneration keeps it.
/// </summary>
public static class TackleBlackMarketSetup
{
    public const string ArtRoot = TackleArtSetup.Root + "Art/BlackMarket/";
    /// <summary>The painted contract bills (Tools/Art/make_contract_bills.py), one per contract id.</summary>
    public const string BillRoot = ArtRoot + "Bills/";
    private const string CommonRoot = TackleArtSetup.Root + "Art/Common/";
    public const string PrefabPath = TackleArtSetup.Root + "Prefabs/BlackMarket.prefab";
    public const string ContentRoot = "Assets/BlackMarket/";
    public const string PoolPath = ContentRoot + "BlackMarketContractPool.asset";
    public const string TrackerName = "Contract Bookmark";
    /// <summary>
    /// The drawer when closed (top-left reference pixels): the bookmark ear on the right screen edge, between the lantern and the
    /// spool (its fold just past the edge), with the contract attached to its right, entirely off-screen; the contract's edge
    /// covers the ear's fold.
    /// </summary>
    public static readonly Rect DrawerBounds = new Rect(1860, 200, 62 + 440, 540);
    /// <summary>The ear and the contract inside the drawer.</summary>
    public static readonly Rect EarBounds = new Rect(0, 36, 68, 132), ContractBounds = new Rect(62, 0, 440, 540);
    /// <summary>How far past the right screen edge the slid-in contract's right border sits, so it stays glued to the edge.</summary>
    public const float OpenOverhang = 16;
    /// <summary>How far the drawer slides in: until the contract sits against the right edge, its right border just past it.</summary>
    public const float DrawerTravel = 1860 + 62 + 440 - (1920 + OpenOverhang);
    public static readonly float[] CardX = { 230, 740, 1250 };
    public const float CardY = 330, CardWidth = 440, CardHeight = 540;
    private static readonly string[] RigListNames = { "Rig Scroll", "CommittedRig", "Rig Viewport" };
    private static readonly Color Cream = new Color32(233, 220, 177, 255), Ink = new Color32(58, 46, 34, 255), Muted = new Color32(140, 120, 96, 255);
    private static readonly Color Brass = new Color32(238, 196, 102, 255), Shade = new Color32(200, 188, 150, 255);

    /// <summary>Builds everything and installs it into the open, saved comparison scene.</summary>
    [MenuItem("Fishing Cards/UI/Tackle Apparatus/Install Black Market")]
    public static void InstallCurrentScene()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty) throw new InvalidOperationException("Open a saved game scene outside Play Mode.");
        BuildAll();
        Install(scene); EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Black Market bindings.");
        AssetDatabase.SaveAssets();
    }

    /// <summary>Imports the art, authors content, builds the screen and adds the tab to every phase prefab.</summary>
    public static void BuildAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Author the Black Market outside Play Mode.");
        ImportArt(); AuthorContent(); BuildPrefab();
        foreach (string path in new[] { LandingChallengeSetup.PrefabPath, RigBuildingSetup.PrefabPath })
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
            var root = PrefabUtility.LoadPrefabContents(path);
            try { ConfigureTracker(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------------------------------------------------- art
    /// <summary>Imports the pixel art point-filtered and uncompressed; the soft glow and vignette are filtered smoothly.</summary>
    public static void ImportArt()
    {
        foreach (string file in Directory.GetFiles(ArtRoot, "*.png"))
        {
            string path = file.Replace('\\', '/');
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new InvalidOperationException("Generate the Black Market art first (Tools/Art/make_black_market_art.py): " + path);
            bool soft = IsSoft(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100; importer.spritePivot = new Vector2(.5f, .5f);
            // The corner marks are 9-sliced so they keep their pixel size around a card of any size.
            importer.spriteBorder = path.EndsWith("card-corners.png") ? new Vector4(14, 14, 14, 14) : Vector4.zero;
            importer.filterMode = soft ? FilterMode.Bilinear : FilterMode.Point; importer.wrapMode = TextureWrapMode.Clamp; importer.mipmapEnabled = false;
            importer.isReadable = false; importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings); importer.SaveAndReimport();
        }
        ImportBills();
    }

    /// <summary>
    /// Imports the painted bills: painted at twice their screen size, so filtered smoothly like the market's supplied plates,
    /// and compressed at high quality (twelve full-size paintings are too heavy to keep uncompressed).
    /// </summary>
    public static void ImportBills()
    {
        if (!AssetDatabase.IsValidFolder(BillRoot.TrimEnd('/'))) return;
        foreach (string file in Directory.GetFiles(BillRoot, "bill-*.png"))
        {
            string path = file.Replace('\\', '/');
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100; importer.spritePivot = new Vector2(.5f, .5f); importer.spriteBorder = Vector4.zero;
            importer.filterMode = FilterMode.Bilinear; importer.wrapMode = TextureWrapMode.Clamp; importer.mipmapEnabled = false;
            importer.isReadable = false; importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings); importer.SaveAndReimport();
        }
    }

    /// <summary>
    /// The contracts with a painted bill, and the requirement number and bonus lettered on each (read off the art). A contract
    /// whose threshold or bonus no longer matches its lettering fails BlackMarketChecks until the bill is regenerated.
    /// </summary>
    public static readonly (string id, int need, int percent)[] PaintedBills =
    {
        ("collector", 5, 70), ("predators-feast", 4, 60), ("schooling-shipment", 3, 50), ("armored-collection", 4, 60),
        ("oceans-extremes", 2, 60), ("reef-cuttings", 3, 50), ("ghost-catch", 4, 55), ("hunter-and-prey", 2, 60),
        ("full-ledger", 8, 65), ("prize-specimen", 3, 60), ("rare-haul", 2, 65), ("tight-school", 3, 65),
    };

    /// <summary>The signed contract's selection ring traced on the painted bills' shared torn edge.</summary>
    public static Sprite BillOutline()
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BillRoot + "bill-outline.png");
        return sprite != null ? sprite : throw new InvalidOperationException("Missing the painted bills' outline (Tools/Art/make_contract_bills.py).");
    }

    /// <summary>A contract's painted bill sprite.</summary>
    public static Sprite Bill(string id)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BillRoot + "bill-" + id + ".png");
        return sprite != null ? sprite : throw new InvalidOperationException("Missing painted bill (Tools/Art/make_contract_bills.py): " + id);
    }

    /// <summary>
    /// Art filtered smoothly instead of point-sampled: the soft glows, outline and vignette, the supplied HUD plates
    /// (Docs/UIThemes/TackleApparatusConcept/BlackMarketButtons, and the active Set Sail face from
    /// Docs/UIThemes/BlackMarketConcept/BuyerFooter) and the supplied wax seal (Tools/Art/make_wax_seal.py), which are painted
    /// at twice their screen size.
    /// </summary>
    public static bool IsSoft(string path) => new[] { "contract-glow.png", "contract-outline.png", "back-room.png", "candle-glow.png",
        BackPlate + ".png", SailPlate + ".png", SailActivePlate + ".png", "wax-seal.png" }.Any(path.EndsWith);

    /// <summary>The title: its font (Alfa Slab One, OFL 1.1), text, the painted wordmark's rectangle it is fitted to, size,
    /// letter spacing and cream ink.</summary>
    public const string TitleFontSource = TackleArtSetup.Root + "Fonts/AlfaSlabOne-Regular.ttf", TitleFontPath = TackleArtSetup.Root + "Fonts/AlfaSlabOne.asset";
    public const string TitleText = "THE BLACK MARKET";
    public static readonly Rect TitleBounds = new Rect(608, 36, 704, 70);
    private const float TitleSize = 58, TitleSpacing = 14;
    private static readonly Color TitleInk = new Color32(230, 218, 184, 255);

    /// <summary>The supplied Back and Set Sail plates; Set Sail shows its active face once a buyer is chosen.</summary>
    public const string BackPlate = "market-back-button", SailPlate = "market-set-sail-button", SailActivePlate = "market-set-sail-active";
    /// <summary>The Set Sail caption once a buyer is chosen, and the Back lettering under the pointer or keyboard focus.</summary>
    public static readonly Color SailCaptionActive = new Color32(255, 240, 204, 255), BackHover = new Color32(255, 204, 98, 255);

    private static Sprite Art(string name)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + name + ".png") ?? AssetDatabase.LoadAssetAtPath<Sprite>(CommonRoot + name + ".png");
        return sprite != null ? sprite : throw new InvalidOperationException("Missing Black Market art: " + name);
    }

    // ------------------------------------------------------------------------------------------------------------- content
    /// <summary>
    /// The prototype pool: twelve contracts, each with one requirement and one bonus. Thresholds and percentages are balancing
    /// values sized so every contract is reachable with the starting biome's creatures on one descent.
    /// </summary>
    public static void AuthorContent()
    {
        if (!AssetDatabase.IsValidFolder("Assets/BlackMarket")) AssetDatabase.CreateFolder("Assets", "BlackMarket");
        const BlackMarketRequirement Tag = BlackMarketRequirement.SpeciesWithTag, Each = BlackMarketRequirement.EachTag;
        var none = new string[0]; const CardRarity Any = CardRarity.Common;
        var contracts = new[]
        {
            Contract("collector", "The Collector", "A private collector of unusual and diverse marine life.", "One of every tag", "emblem-collector",
                BlackMarketRequirement.DistinctTags, none, Any, 5, 70),
            Contract("predators-feast", "Predator's Feast", "A merchant of dangerous marine creatures.", "Predator creatures", "emblem-predator",
                Tag, new[] { "Predator" }, Any, 4, 60),
            Contract("schooling-shipment", "Schooling Shipment", "A merchant who buys schooling fish by the crate.", "Schooling creatures", "emblem-shipment",
                Tag, new[] { "Schooling" }, Any, 3, 50),
            Contract("armored-collection", "Armored Collection", "A specialist in shells and armored marine creatures.", "Armored creatures", "emblem-armored",
                Tag, new[] { "Armored" }, Any, 4, 60),
            Contract("oceans-extremes", "Ocean's Extremes", "A collector of contrasting marine characteristics.", "Anchored and Elusive together", "emblem-extremes",
                Each, new[] { "Anchored", "Elusive" }, Any, 2, 60),
            Contract("reef-cuttings", "Reef Cuttings", "An aquarium keeper who stocks living reefs.", "Anchored creatures", "emblem-reef",
                Tag, new[] { "Anchored" }, Any, 3, 50),
            Contract("ghost-catch", "Ghost Catch", "A collector of creatures that are rarely seen.", "Elusive creatures", "emblem-ghost",
                Tag, new[] { "Elusive" }, Any, 4, 55),
            Contract("hunter-and-prey", "Hunter and Prey", "A naturalist studying the food chain.", "Predators and their prey", "emblem-hunt",
                Each, new[] { "Predator", "Schooling" }, Any, 2, 60),
            Contract("full-ledger", "Full Ledger", "A fish market that wants a bit of everything.", "Many different species", "emblem-ledger",
                BlackMarketRequirement.DistinctSpecies, none, Any, 8, 65),
            Contract("prize-specimen", "Prize Specimen", "A breeder who pays for well-grown stock.", "One well-grown specimen", "emblem-prize",
                BlackMarketRequirement.SpeciesAtLevel, none, Any, 3, 60),
            Contract("rare-haul", "Rare Haul", "A dealer in creatures few have ever landed.", "Rare creatures", "emblem-rare",
                BlackMarketRequirement.SpeciesOfRarity, none, CardRarity.Rare, 2, 65),
            Contract("tight-school", "Tight School", "A showman who displays schools as they swim.", "A school, side by side", "emblem-school",
                BlackMarketRequirement.AdjacentTag, new[] { "Schooling" }, Any, 3, 65),
        };
        var pool = AssetDatabase.LoadAssetAtPath<BlackMarketContractPool>(PoolPath);
        if (pool == null) { pool = ScriptableObject.CreateInstance<BlackMarketContractPool>(); AssetDatabase.CreateAsset(pool, PoolPath); }
        pool.Author(contracts, 3); EditorUtility.SetDirty(pool);
        AssetDatabase.SaveAssets();
    }

    private static BlackMarketContractDefinition Contract(string id, string title, string buyer, string wanted, string emblem, BlackMarketRequirement kind,
        string[] tags, CardRarity rarity, int need, int percent)
    {
        string path = ContentRoot + title.Replace("'", "") + ".asset";
        var contract = AssetDatabase.LoadAssetAtPath<BlackMarketContractDefinition>(path);
        if (contract == null) { contract = ScriptableObject.CreateInstance<BlackMarketContractDefinition>(); AssetDatabase.CreateAsset(contract, path); }
        contract.Author(id, title, buyer, wanted, Art(emblem), kind, tags, rarity, need, percent);
        var painted = PaintedBills.FirstOrDefault(b => b.id == id);
        contract.AuthorBill(painted.id != null ? Bill(id) : null, painted.need, painted.percent);
        EditorUtility.SetDirty(contract);
        return contract;
    }

    // ------------------------------------------------------------------------------------------------------------- screen
    /// <summary>Builds the 1920 x 1080 contract screen as a standalone canvas above the Harbor.</summary>
    public static void BuildPrefab()
    {
        var root = new GameObject("Tackle Black Market", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(TackleBlackMarketView));
        try
        {
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 500;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root.AddComponent<Image>().color = new Color32(14, 17, 15, 255);
            var stage = Rect(root.transform, "1920x1080 Stage", new Rect(0, 0, 1920, 1080));
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(.5f, .5f); stage.anchoredPosition = Vector2.zero;
            // The phases' world, one room further back: a smuggler's back-room table painted in the same style as the phases' desk
            // (Docs/UIThemes/BlackMarketConcept/Backgrounds), with the phases' header plaque. No machine housing, console or
            // machine buttons.
            Image(stage, "Desk", "market-back-room", new Rect(0, 0, 1920, 1080));
            BuildCandle(stage);
            // The title over the desk (Docs/UIThemes/BlackMarketConcept/BuyerFooter): live lettering in Alfa Slab One, the closest
            // free match to the approved painted wordmark, between its painted hook flourishes, with the rope-knot rule beneath and
            // no header plaque. A dark copy 3 px right and 4 px down is its shadow.
            Image(stage, "Title flourishes", "market-title-flourishes", new Rect(478, 57, 964, 44));
            Title(stage, "Heading shadow", new Rect(TitleBounds.x + 3, TitleBounds.y + 4, TitleBounds.width, TitleBounds.height), new Color(0, 0, 0, .82f));
            Title(stage, "Heading", TitleBounds, TitleInk);
            Image(stage, "Title divider", "market-title-divider", new Rect(639, 109, 642, 37));
            Text(stage, "Invitation", "Choose a buyer.", new Rect(400, 183, 1120, 54), 46, false, Cream);
            Text(stage, "Terms", "Bonuses are settled at expedition end, even on failure.", new Rect(240, 235, 1440, 40), 30, false, Shade);
            var view = new SerializedObject(root.GetComponent<TackleBlackMarketView>());
            var cards = view.FindProperty("cards"); cards.arraySize = CardX.Length;
            for (int i = 0; i < CardX.Length; i++) BuildCard(stage, i, cards.GetArrayElementAtIndex(i));
            Bind(view, "nativeOutline", Art("contract-outline")); Bind(view, "paintedOutline", BillOutline());
            // The footer: Back as painted lettering on the bare desk (its teal plate kept, hidden, under the hit area), the chosen
            // buyer and its bonus between, and Set Sail on the oxblood plate with the Black Market's wax seal, which takes its
            // lit face once a buyer is chosen.
            var back = Button(stage, "Back", new Rect(205, 942, 320, 92), BackPlate, out var backVisual, out _);
            backVisual.GetComponent<Image>().enabled = false;
            Image(backVisual, "Arrow", "market-back-arrow", new Rect(79, 28, 48, 37));
            var backLabel = Image(backVisual, "Label", "market-back-label", new Rect(137, 29, 103, 35));
            Shadowed(backLabel, 2, 3, .75f);
            var status = Text(stage, "Status", "", new Rect(610, 944, 700, 40), 26, true, Cream);
            status.enableAutoSizing = true; status.fontSizeMin = 16; status.fontSizeMax = 26; status.textWrappingMode = TextWrappingModes.NoWrap;
            var detail = Text(stage, "Status detail", "", new Rect(610, 990, 700, 32), 18, true, Brass);
            detail.textWrappingMode = TextWrappingModes.NoWrap;
            var confirm = Button(stage, "Set Sail", new Rect(1340, 926, 340, 129), SailPlate, out var confirmVisual, out _);
            Image(confirmVisual, "Seal", "wax-seal", new Rect(40, 36, 58, 58));
            var sailCaption = Text(confirmVisual, "Set Sail caption", "SET SAIL", new Rect(104, 42, 206, 44), 22, true, Cream);
            sailCaption.textWrappingMode = TextWrappingModes.NoWrap;
            Bind(view, "confirm", confirm); Bind(view, "back", back); Bind(view, "status", status); Bind(view, "statusDetail", detail);
            Bind(view, "backLabel", backLabel); Bind(view, "sailFace", confirmVisual.GetComponent<Image>()); Bind(view, "sailCaption", sailCaption);
            Bind(view, "sailRest", Art(SailPlate)); Bind(view, "sailActive", Art(SailActivePlate));
            view.FindProperty("sailCaptionRest").colorValue = Cream; view.FindProperty("sailCaptionActive").colorValue = SailCaptionActive;
            view.FindProperty("backHover").colorValue = BackHover;
            view.ApplyModifiedPropertiesWithoutUndo();
            DeepwaterAudioSetup.ConfigureBlackMarket(root);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        AssetDatabase.SaveAssets();
    }

    /// <summary>
    /// The background's candle burns: its painted flame was removed from the background (Tools/Art/make_black_market_candle.py),
    /// and an animated pixel flame stands on the wick over a soft warm glow, placed from the art's candle-layout.json.
    /// </summary>
    private static void BuildCandle(RectTransform stage)
    {
        string layoutPath = ArtRoot + "candle-layout.json";
        if (!File.Exists(layoutPath)) throw new InvalidOperationException("Generate the candle first (Tools/Art/make_black_market_candle.py).");
        var layout = JsonUtility.FromJson<CandleLayout>(File.ReadAllText(layoutPath));
        var candle = Rect(stage, "Candle", new Rect(0, 0, 1920, 1080));
        var flicker = candle.gameObject.AddComponent<CandleFlicker>();
        // The candle lights its corner: a wide, edgeless warm light, then a small core at the flame. Both centre on the flame's
        // middle with a centred pivot, so the light breathes around the flame.
        Vector2 middle = new Vector2(layout.flameBase[0], layout.flameBase[1] - layout.frameSize[1] * .45f);
        var glowGroup = CandleLight(candle, "Candle light", middle, CandleLightSize);
        var coreGroup = CandleLight(candle, "Candle core", middle, CandleCoreSize);
        var flame = Image(candle, "Candle flame", "candle-flame-0",
            new Rect(Mathf.Round(layout.flameBase[0] - layout.frameSize[0] / 2f), Mathf.Round(layout.flameBase[1] - layout.frameSize[1]), layout.frameSize[0], layout.frameSize[1]));
        var data = new SerializedObject(flicker);
        Bind(data, "flame", flame); Bind(data, "glow", glowGroup); Bind(data, "core", coreGroup);
        var frames = data.FindProperty("frames"); frames.arraySize = layout.frames;
        for (int i = 0; i < layout.frames; i++) frames.GetArrayElementAtIndex(i).objectReferenceValue = Art("candle-flame-" + i);
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private const float CandleLightSize = 760, CandleCoreSize = 170;

    private const string CandleLightMaterialPath = "Assets/UIThemes/TackleApparatus/Materials/CandleLight.mat";

    /// <summary>The additive UI material candle and lamp lights draw with, so they brighten the painting instead of hazing it.</summary>
    internal static Material CandleLightMaterial()
    {
        var shader = Shader.Find("Deepwater/UI Light") ?? throw new InvalidOperationException("Missing shader Deepwater/UI Light.");
        var material = AssetDatabase.LoadAssetAtPath<Material>(CandleLightMaterialPath);
        if (material == null) { material = new Material(shader) { name = "CandleLight" }; AssetDatabase.CreateAsset(material, CandleLightMaterialPath); }
        else if (material.shader != shader) { material.shader = shader; EditorUtility.SetDirty(material); }
        return material;
    }

    /// <summary>One soft light layer (candle-glow) centred on a stage point, faded through its own canvas group.</summary>
    private static CanvasGroup CandleLight(RectTransform parent, string name, Vector2 centre, float size)
    {
        var image = Image(parent, name, "candle-glow", new Rect(centre.x - size / 2, centre.y - size / 2, size, size));
        image.material = CandleLightMaterial();
        var rect = image.rectTransform; rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = new Vector2(centre.x, -centre.y);
        var group = image.gameObject.AddComponent<CanvasGroup>(); group.interactable = group.blocksRaycasts = false;
        return group;
    }

    /// <summary>candle-layout.json: the flame's base on the 1920 x 1080 stage and the shared frame size.</summary>
    [Serializable] private sealed class CandleLayout { public float[] flameBase; public int[] frameSize; public int frames; }

    /// <summary>
    /// One contract: a button over the hanging bill, its lifted face (the painted bill, or the native bill with its text, emblem and
    /// seal for a contract without one) and the state layers above both.
    /// </summary>
    private static void BuildCard(RectTransform stage, int index, SerializedProperty card)
    {
        var rect = new Rect(CardX[index], CardY, CardWidth, CardHeight);
        var button = Button(stage, "Contract " + (index + 1), rect, null, out var press, out _);
        var lift = (RectTransform)press.parent; // Button() nests: root > Lift > Press
        // Hover raises the bill a little (a Hover layer between Lift and Press) over a soft shadow that deepens beneath it.
        // The glow keeps a flat core and fades over its outer 15%; this size keeps the flat core under the bill, so only the
        // fade shows past its torn edge, a little down and to the right as a lifted card's shadow would fall (a larger rect
        // pushed the dark core past the bottom edge, where it read as a thick black border).
        var hoverShadow = Image(lift, "Hover shadow", "contract-glow", new Rect(-30, -14, CardWidth + 70, CardHeight + 70));
        hoverShadow.color = new Color32(0, 0, 0, 255); hoverShadow.transform.SetAsFirstSibling();
        var shadowGroup = hoverShadow.gameObject.AddComponent<CanvasGroup>(); shadowGroup.alpha = 0; shadowGroup.blocksRaycasts = false; shadowGroup.interactable = false;
        var hoverLayer = Rect(lift, "Hover", new Rect(0, 0, CardWidth, CardHeight));
        press.SetParent(hoverLayer, false);
        var hoverLift = new SerializedObject(button.gameObject.AddComponent<TackleHoverLift>());
        hoverLift.FindProperty("face").objectReferenceValue = hoverLayer; hoverLift.FindProperty("shadow").objectReferenceValue = shadowGroup;
        hoverLift.FindProperty("shadowAlpha").floatValue = .7f;
        hoverLift.ApplyModifiedPropertiesWithoutUndo();
        var face = Rect(press, "Native face", new Rect(0, 0, CardWidth, CardHeight));
        Image(face, "Bill", "contract-card", new Rect(0, 0, CardWidth, CardHeight));
        var name = Text(face, "Name", "CONTRACT", new Rect(32, 26, 376, 40), 18, true, Cream); name.enableAutoSizing = true; name.fontSizeMin = 12; name.fontSizeMax = 18;
        var emblem = Image(face, "Emblem", "emblem-collector", new Rect(188, 84, 64, 64));
        var buyer = Text(face, "Buyer", "Buyer", new Rect(32, 158, 376, 56), 25, false, Ink); buyer.lineSpacing = -18;
        Text(face, "Wanted label", "WANTED", new Rect(32, 226, 376, 20), 10, true, Muted);
        var wanted = Text(face, "Wanted", "Wanted", new Rect(28, 244, 384, 40), 31, false, Ink); wanted.enableAutoSizing = true; wanted.fontSizeMin = 24; wanted.fontSizeMax = 31;
        Box(face, "Counting chip", new Rect(80, 306, 280, 26), Ink, 2);
        var counting = Text(face, "Counting", "COUNTS UNIQUE SPECIES", new Rect(80, 308, 280, 24), 10, true, Ink);
        NeedRow(face, true, out var need);
        BonusRow(face, out var reward);
        Image(face, "Seal", "wax-seal", new Rect(336, 444, 72, 72));
        var painted = PaintedBill(press);
        // The signed contract is outlined like a selected item in the tackle shop: the same thin ring in the same yellow,
        // hugging the bill's deckled edge and riding on it.
        var outlineSprite = Art("contract-outline"); float pad = (outlineSprite.rect.width - CardWidth) / 2;
        var outline = Image(press, "Signed outline", "contract-outline", new Rect(-pad, -pad, CardWidth + 2 * pad, CardHeight + 2 * pad));
        outline.color = TackleShopSetup.SelectionOutline; outline.gameObject.SetActive(false);
        // The SIGNED stamp lands on the bill's empty lower-left strip, left of the seal.
        var stampSprite = Art("signed-stamp");
        var stampImage = Image(press, "Signed stamp", "signed-stamp", new Rect(34, 446, stampSprite.rect.width * 1.5f, stampSprite.rect.height * 1.5f));
        // Pivot on its centre (same place) so the signing animation scales and twists it about its middle.
        var stampRect = stampImage.rectTransform; stampRect.pivot = new Vector2(.5f, .5f);
        stampRect.anchoredPosition += new Vector2(stampRect.sizeDelta.x / 2, -stampRect.sizeDelta.y / 2);
        var stamp = stampImage.gameObject; stamp.SetActive(false);
        var dim = Rect(press, "Passed over", new Rect(0, 0, CardWidth, CardHeight)).gameObject; var dimImage = dim.AddComponent<UnityEngine.UI.Image>();
        dimImage.color = new Color32(24, 20, 16, 118); dimImage.raycastTarget = false; dim.SetActive(false);
        // Keyboard/gamepad focus corners use the contract's sliced corner marks; the signed contract itself has no frame.
        var hover = button.transform.Find("Focus") as RectTransform;
        if (hover != null) { UnityEngine.Object.DestroyImmediate(hover.GetComponent<Image>()); var marks = hover.gameObject.AddComponent<Image>(); marks.sprite = Art("card-corners");
            marks.type = UnityEngine.UI.Image.Type.Sliced; marks.raycastTarget = false; Place(hover, new Rect(-8, -8, CardWidth + 16, CardHeight + 16)); }
        Bind(card, "button", button); Bind(card, "lift", lift); Bind(card, "dim", dim); Bind(card, "stamp", stamp); Bind(card, "signedOutline", outline.gameObject);
        Bind(card, "name", name); Bind(card, "buyer", buyer); Bind(card, "wanted", wanted); Bind(card, "counting", counting); Bind(card, "emblem", emblem);
        Bind(card, "need", need); Bind(card, "reward", reward); Bind(card, "paintedBill", painted); Bind(card, "nativeFace", face.gameObject);
    }

    /// <summary>The painted bill layer over the whole card; the view fills it for a contract with a painted bill.</summary>
    private static Image PaintedBill(Transform parent)
    {
        var image = Rect(parent, "Painted bill", new Rect(0, 0, CardWidth, CardHeight)).gameObject.AddComponent<Image>();
        image.raycastTarget = false; image.enabled = false; return image;
    }

    /// <summary>
    /// The painted bills' empty strip, below the bonus ribbon and left of the seal (card pixels): the drawer writes the live
    /// progress there, and the SIGNED stamp lands there.
    /// </summary>
    public static readonly Rect ProgressStrip = new Rect(30, 468, 300, 44);

    /// <summary>The requirement over the native bill's first dark slot: an optional checkbox and the need.</summary>
    private static GameObject NeedRow(RectTransform parent, bool checkbox, out TMP_Text need)
    {
        var row = Rect(parent, "Need row", new Rect(28, 352, 384, 44));
        if (checkbox) Box(row, "Checkbox", new Rect(10, 15, 14, 14), Cream, 2);
        var label = Text(row, "Label", "NEED", new Rect(32, 10, 72, 26), 11, true, Cream); label.alignment = TextAlignmentOptions.MidlineLeft;
        need = Text(row, "Need", "", new Rect(100, 6, 272, 34), 27, false, Cream); need.alignment = TextAlignmentOptions.MidlineLeft;
        need.enableAutoSizing = true; need.fontSizeMin = 16; need.fontSizeMax = 27; need.textWrappingMode = TextWrappingModes.NoWrap;
        return row.gameObject;
    }

    /// <summary>The reward over the bill's second dark slot: the share of the haul paid when the requirement is met.</summary>
    private static GameObject BonusRow(RectTransform parent, out TMP_Text reward)
    {
        var row = Rect(parent, "Bonus row", new Rect(28, 404, 384, 44));
        var label = Text(row, "Label", "BONUS", new Rect(32, 10, 72, 26), 11, true, Cream); label.alignment = TextAlignmentOptions.MidlineLeft;
        var of = Text(row, "Of haul", "of the whole haul", new Rect(100, 6, 188, 34), 24, false, Cream); of.alignment = TextAlignmentOptions.MidlineLeft;
        of.enableAutoSizing = true; of.fontSizeMin = 16; of.fontSizeMax = 24;
        reward = Text(row, "Reward", "", new Rect(288, 8, 84, 30), 14, true, Brass); reward.alignment = TextAlignmentOptions.MidlineRight;
        return row.gameObject;
    }

    // ------------------------------------------------------------------------------------------------------------- bookmark
    /// <summary>
    /// Adds (or rebuilds) the contract's bookmark ear on the right edge of a phase's stage, with the contract that slides out
    /// of it, and binds it to the phase view. Called for every Tackle phase prefab, including from
    /// TackleCardTooltipSetup.ConfigurePhase so regeneration keeps it. Removes the earlier rig-cabinet tab.
    /// </summary>
    public static void ConfigureTracker(GameObject root)
    {
        var stage = root.transform.Find("1920x1080 Stage") as RectTransform;
        if (stage == null || !RigListNames.Any(n => stage.Find(n) != null)) return;
        if (AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + "contract-bookmark.png") == null) ImportArt();
        foreach (string retired in new[] { "Contract Tracker", TrackerName })
        {
            var old = stage.Find(retired); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        // A full-stage layer above everything else on the stage; only the ear and the open contract take input.
        var holder = Rect(stage, TrackerName, new Rect(0, 0, 1920, 1080)); holder.SetAsLastSibling();
        // Clip to the stage so the closed contract stays hidden past the right edge, even on ultrawide screens.
        holder.gameObject.AddComponent<RectMask2D>();
        var tracker = holder.gameObject.AddComponent<BlackMarketTracker>();

        // The drawer slides as one piece: its shadow, the ear, then the contract on top (its edge covers the ear's fold).
        var drawer = Rect(holder, "Drawer", DrawerBounds);
        var shadow = Image(drawer, "Shadow", "contract-glow", new Rect(ContractBounds.x - 40, -20, ContractBounds.width + 60, ContractBounds.height + 60));
        shadow.color = new Color32(0, 0, 0, 160);
        var ear = Button(drawer, "Ear", EarBounds, "contract-bookmark", out var earFace, out _);
        var earFocus = ear.transform.Find("Focus") as RectTransform;
        if (earFocus != null) { var marks = earFocus.GetComponent<Image>(); marks.sprite = Art("card-corners"); marks.type = UnityEngine.UI.Image.Type.Sliced; Place(earFocus, new Rect(-6, -6, EarBounds.width + 6, EarBounds.height + 12)); }
        Image(earFace, "Seal", "wax-seal", new Rect(8, 12, 48, 48));
        var count = Text(earFace, "Count", "0/3", new Rect(2, 68, 56, 30), 28, false, Cream);

        var card = Rect(drawer, "Contract", ContractBounds);
        var group = card.gameObject.AddComponent<CanvasGroup>(); group.alpha = 1; group.blocksRaycasts = group.interactable = false;
        var hit = card.gameObject.AddComponent<Image>(); hit.color = Color.clear;
        var close = card.gameObject.AddComponent<UnityEngine.UI.Button>(); close.targetGraphic = hit; close.transition = Selectable.Transition.None;
        // The painted bill, or for a contract without one the native bill and its fields; the progress line and its met box sit
        // on top of either, in the bills' empty strip below the bonus.
        var face = Rect(card, "Native face", new Rect(0, 0, ContractBounds.width, ContractBounds.height));
        Image(face, "Bill", "contract-card", new Rect(0, 0, ContractBounds.width, ContractBounds.height));
        var title = Text(face, "Name", "CONTRACT", new Rect(32, 26, 376, 40), 18, true, Cream); title.enableAutoSizing = true; title.fontSizeMin = 12; title.fontSizeMax = 18;
        var emblem = Image(face, "Emblem", "emblem-collector", new Rect(188, 84, 64, 64));
        var buyer = Text(face, "Buyer", "", new Rect(32, 158, 376, 56), 25, false, Ink); buyer.lineSpacing = -18;
        Text(face, "Wanted label", "WANTED", new Rect(32, 226, 376, 20), 10, true, Muted);
        var wanted = Text(face, "Wanted", "", new Rect(28, 244, 384, 40), 31, false, Ink); wanted.enableAutoSizing = true; wanted.fontSizeMin = 24; wanted.fontSizeMax = 31;
        Box(face, "Counting chip", new Rect(80, 306, 280, 26), Ink, 2);
        var counting = Text(face, "Counting", "COUNTS UNIQUE SPECIES", new Rect(80, 308, 280, 24), 10, true, Ink);
        NeedRow(face, false, out var need);
        BonusRow(face, out var reward);
        Image(face, "Seal", "wax-seal", new Rect(336, 444, 72, 72));
        var painted = PaintedBill(card);
        var strip = Rect(card, "Progress strip", ProgressStrip);
        Box(strip, "Met box", new Rect(6, 14, 16, 16), Ink, 2);
        var metMark = Image(strip, "Met", "pip-full", new Rect(9, 17, 10, 10));
        var progress = Text(strip, "Progress", "", new Rect(30, 4, ProgressStrip.width - 30, 36), 26, false, Ink); progress.alignment = TextAlignmentOptions.MidlineLeft;
        progress.textWrappingMode = TextWrappingModes.NoWrap;
        drawer.gameObject.SetActive(false);

        var data = new SerializedObject(tracker);
        Bind(data, "drawer", drawer); Bind(data, "shadow", shadow); data.FindProperty("travel").floatValue = DrawerTravel;
        Bind(data, "ear", ear); Bind(data, "earCount", count); Bind(data, "card", close); Bind(data, "cardRect", card); Bind(data, "cardGroup", group);
        Bind(data, "title", title); Bind(data, "buyer", buyer); Bind(data, "wanted", wanted); Bind(data, "counting", counting);
        Bind(data, "need", need); Bind(data, "reward", reward);
        Bind(data, "progress", progress); Bind(data, "emblem", emblem); Bind(data, "metMark", metMark);
        Bind(data, "paintedBill", painted); Bind(data, "nativeFace", face.gameObject);
        data.ApplyModifiedPropertiesWithoutUndo();
        foreach (var view in new MonoBehaviour[] { root.GetComponentInChildren<LandingChallengeView>(true), root.GetComponentInChildren<RigBuildingView>(true), root.GetComponentInChildren<DescentMapView>(true) })
        {
            if (view == null) continue;
            var viewData = new SerializedObject(view); var field = viewData.FindProperty("contractTracker");
            if (field == null) continue;
            field.objectReferenceValue = tracker; viewData.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // ------------------------------------------------------------------------------------------------------------- scene
    /// <summary>Instantiates the screen beside the Harbor, binds it, and gives the controller the contract pool.</summary>
    public static void Install(Scene scene)
    {
        var harbor = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<JournalHarborFlow>(true)).Single();
        var market = harbor.BlackMarket ?? scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TackleBlackMarketView>(true)).SingleOrDefault();
        if (market == null) market = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), scene)).GetComponent<TackleBlackMarketView>();
        if (market.transform.parent != null) market.transform.SetParent(null, false);
        var harborData = new SerializedObject(harbor); harborData.FindProperty("blackMarket").objectReferenceValue = market;
        var hub = (GameObject)harborData.FindProperty("hubContent").objectReferenceValue;
        var blocker = hub.GetComponent<CanvasGroup>() ?? hub.AddComponent<CanvasGroup>();
        var data = new SerializedObject(market); Bind(data, "blockedHarborContent", blocker); data.ApplyModifiedPropertiesWithoutUndo();
        harborData.ApplyModifiedPropertiesWithoutUndo();
        var controllerData = new SerializedObject(harbor.Controller);
        controllerData.FindProperty("blackMarketPool").objectReferenceValue = AssetDatabase.LoadAssetAtPath<BlackMarketContractPool>(PoolPath);
        controllerData.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.RecordPrefabInstancePropertyModifications(harbor); PrefabUtility.RecordPrefabInstancePropertyModifications(market);
        PrefabUtility.RecordPrefabInstancePropertyModifications(harbor.Controller);
        market.gameObject.SetActive(false);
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
        var image = Rect(parent, name, bounds).gameObject.AddComponent<Image>(); image.sprite = Art(sprite); image.raycastTarget = false; return image;
    }

    /// <summary>A thin ink rectangle from four solid edges (the counting chip and the checkboxes).</summary>
    private static void Box(Transform parent, string name, Rect bounds, Color color, float thickness)
    {
        var box = Rect(parent, name, bounds);
        foreach (var edge in new[] { new Rect(0, 0, bounds.width, thickness), new Rect(0, bounds.height - thickness, bounds.width, thickness),
                     new Rect(0, 0, thickness, bounds.height), new Rect(bounds.width - thickness, 0, thickness, bounds.height) })
        {
            var line = Rect(box, "Edge", edge).gameObject.AddComponent<Image>(); line.color = color; line.raycastTarget = false;
        }
    }

    /// <summary>The title's live lettering: one line in the title font, fitted to the painted wordmark's width and centred on it.</summary>
    private static TMP_Text Title(Transform parent, string name, Rect bounds, Color color)
    {
        var text = Text(parent, name, TitleText, bounds, TitleSize, true, color);
        text.font = TitleFont(); text.characterSpacing = TitleSpacing; text.textWrappingMode = TextWrappingModes.NoWrap;
        text.enableAutoSizing = true; text.fontSizeMin = 24; text.fontSizeMax = TitleSize;
        return text;
    }

    /// <summary>
    /// The title font's TMP asset, created once from the bundled Alfa Slab One (OFL 1.1; see Docs/ThirdPartyLicenses.md) as a
    /// static SDF atlas holding printable ASCII and typographic quotes, so it never changes at runtime.
    /// </summary>
    public static TMP_FontAsset TitleFont()
    {
        var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontPath);
        if (asset != null) return asset;
        var source = AssetDatabase.LoadAssetAtPath<Font>(TitleFontSource) ?? throw new InvalidOperationException("Missing the title font " + TitleFontSource);
        asset = TMP_FontAsset.CreateFontAsset(source, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic, false);
        asset.name = "AlfaSlabOne";
        AssetDatabase.CreateAsset(asset, TitleFontPath);
        asset.atlasTextures[0].name = "AlfaSlabOne Atlas"; AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
        asset.material.name = "AlfaSlabOne Material"; AssetDatabase.AddObjectToAsset(asset.material, asset);
        var characters = new string(Enumerable.Range(32, 95).Select(c => (char)c).ToArray()) + "\u2018\u2019\u201C\u201D\u2013\u2014";
        if (!asset.TryAddCharacters(characters, out string missing) && !string.IsNullOrEmpty(missing.Trim()))
            Debug.LogWarning("Alfa Slab One has no glyphs for: " + missing);
        asset.atlasPopulationMode = AtlasPopulationMode.Static;
        EditorUtility.SetDirty(asset); AssetDatabase.SaveAssets();
        return asset;
    }

    private static TMP_Text Text(Transform parent, string name, string content, Rect bounds, float size, bool display, Color color)
    {
        var text = Rect(parent, name, bounds).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TackleArtSetup.Root + "Fonts/" + (display ? "PressStart2P" : "VT323") + ".asset");
        text.text = content; text.fontSize = size; text.color = color; text.raycastTarget = false; text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal; return text;
    }

    /// <summary>
    /// A button with the expedition's press feedback and focus corners. With a sprite, the sprite is the pressed face; without
    /// one (a contract), the face is an empty Press layer nested in a Lift layer the view raises for the signed contract.
    /// </summary>
    private static Button Button(Transform parent, string name, Rect bounds, string sprite, out RectTransform visual, out TackleButtonFeedback feedback)
    {
        var rect = Rect(parent, name, bounds); var hit = rect.gameObject.AddComponent<Image>(); hit.color = Color.clear;
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = hit; button.transition = Selectable.Transition.None;
        if (sprite != null) visual = Image(rect, "Visual", sprite, new Rect(0, 0, bounds.width, bounds.height)).rectTransform;
        else { var lift = Rect(rect, "Lift", new Rect(0, 0, bounds.width, bounds.height)); visual = Rect(lift, "Press", new Rect(0, 0, bounds.width, bounds.height)); }
        visual.gameObject.AddComponent<CanvasGroup>();
        var focus = Image(rect, "Focus", "focus-corners", new Rect(-6, -6, bounds.width + 12, bounds.height + 12)); focus.gameObject.SetActive(false);
        feedback = rect.gameObject.AddComponent<TackleButtonFeedback>(); var data = new SerializedObject(feedback);
        data.FindProperty("visual").objectReferenceValue = visual; data.FindProperty("focusCorners").objectReferenceValue = focus.gameObject; data.ApplyModifiedPropertiesWithoutUndo();
        return button;
    }

    /// <summary>Gives a graphic a hard dark drop shadow (right, down, black opacity).</summary>
    private static void Shadowed(Graphic graphic, float right, float down, float opacity)
    {
        var shadow = graphic.gameObject.AddComponent<Shadow>();
        shadow.effectDistance = new Vector2(right, -down); shadow.effectColor = new Color(0, 0, 0, opacity); shadow.useGraphicAlpha = true;
    }

    private static void Bind(SerializedObject data, string property, UnityEngine.Object value) => data.FindProperty(property).objectReferenceValue = value;
    private static void Bind(SerializedProperty data, string property, UnityEngine.Object value) => data.FindPropertyRelative(property).objectReferenceValue = value;
}
