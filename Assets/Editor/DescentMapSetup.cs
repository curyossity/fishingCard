using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Node = DescentMapTemplate.Node;

/// <summary>
/// Authors the Branching Descent (Docs/Branching Descent Mechanic.md): the placeholder tuning profile, Coastal Waters' handcrafted
/// map templates and their painted maps (Tools/Art/make_navigate_art.py), and the Navigate screen (the phases' desk, rig cabinet,
/// top bar and console around the Navigate machine, whose window holds the scrolling map), then binds them in the comparison
/// scene: the controller's descent profile and the run view's map.
/// Only painted layouts enter a biome's pool. Idempotent; TackleApparatusSetup.Install re-applies the binding when the game scene
/// is regenerated.
/// </summary>
public static class DescentMapSetup
{
    public const string Root = "Assets/Descent/";
    public const string ProfilePath = Root + "DescentMapProfile.asset";
    public const string CoastalRoot = Root + "Coastal/";
    public const string PrefabPath = TackleArtSetup.Root + "Prefabs/DescentMap.prefab";
    public const string CoastalBiomePath = "Assets/Biomes/Coastal Waters.asset";
    public const string ArtRoot = TackleArtSetup.Root + "Art/Navigate/";
    public const string MachinePath = ArtRoot + "navigate-machine.png";
    public const string KelpForkArtRoot = ArtRoot + "KelpFork/";
    public const string KelpForkArtPath = CoastalRoot + "KelpForkArt.asset";
    /// <summary>Painted encounter runes (Tools/Art/make_navigate_node_icons.py): node-&lt;label&gt;.png for each node label that has one,
    /// the stones they are laid on (Stones/stone-&lt;stone&gt;.png) and each rune's fit on each stone (node-fit.json).</summary>
    public const string NodeIconRoot = ArtRoot + "Nodes/";
    /// <summary>The chosen node's glow (Tools/Art/make_navigate_selection.py): selection-glow.png.</summary>
    public const string SelectionRoot = ArtRoot + "Selection/";
    /// <summary>The material the chosen link's drifting light is drawn with (Deepwater/UI Route Flow).</summary>
    public const string RouteFlowMaterialPath = TackleArtSetup.Root + "Materials/RouteFlow.mat";
    /// <summary>The name scroll's unroll frames (Tools/Art/make_navigate_name_scroll.py): name-scroll-00..11.png and name-scroll.json.</summary>
    public const string NameScrollRoot = ArtRoot + "NameScroll/";
    /// <summary>Map content units per name-scroll frame pixel: the open strip is about 1.6 icons wide, as in the owner's preview.</summary>
    public const float NameScrollScale = .357f;
    /// <summary>How far right of the node's centre the frame's left edge sits (content units); the strip unrolls rightward from there.</summary>
    public const float NameScrollOffset = 37;
    /// <summary>The node labels (DescentGuarantee.Label) with a painted icon; a node with any other label (Treasure) keeps its coloured marker.</summary>
    public static readonly string[] IconLabels =
    {
        CreatureTagVocabulary.Schooling, CreatureTagVocabulary.Predator, CreatureTagVocabulary.Anchored, CreatureTagVocabulary.Armored, CreatureTagVocabulary.Elusive,
        nameof(CardRarity.Common), nameof(CardRarity.Uncommon), nameof(CardRarity.Rare), nameof(CardRarity.Legendary),
        "Upgrade", "New species", "High value", "Unknown", "Apex"
    };
    /// <summary>The painted maps' content: 800 x 3070 units, a 0.4 scale of the 2000 x 7675 paintings.</summary>
    public static readonly Vector2 ContentSize = new Vector2(800, 3070);
    /// <summary>The machine window the map fills (stage pixels), just past the housing's opened recess so the frame covers its edge.</summary>
    public static Rect MapWindow { get; private set; } = new Rect(608, 218, 1064, 581);
    /// <summary>Above the Harbor, below Build, Landing and the transition.</summary>
    public const int SortingOrder = 70;
    private static readonly Color Cream = new Color32(233, 220, 177, 255), Brass = new Color32(238, 196, 102, 255);
    private static readonly Color Ink = new Color32(55, 59, 44, 255), Readout = new Color32(175, 203, 167, 255);
    /// <summary>The name's dark brown ink on the parchment.</summary>
    private static readonly Color ScrollInk = new Color32(52, 34, 20, 255);

    /// <summary>Authors everything and installs it into the open, saved comparison scene.</summary>
    [MenuItem("Fishing Cards/Branching Descent/Install")]
    public static void InstallCurrentScene()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty) throw new InvalidOperationException("Open a saved game scene outside Play Mode.");
        BuildAll();
        Install(scene); EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the Branching Descent bindings.");
        AssetDatabase.SaveAssets();
    }

    /// <summary>Authors the profile and templates and builds the map screen.</summary>
    public static void BuildAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Author the Branching Descent outside Play Mode.");
        ImportArt(); AuthorContent(); BuildPrefab(); AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------------------------------------------------- content
    /// <summary>The placeholder tuning and Coastal Waters' three handcrafted layouts, assigned to the biome.</summary>
    public static void AuthorContent()
    {
        Folder("Assets", "Descent"); Folder("Assets/Descent", "Coastal");
        var profile = Load<DescentMapProfile>(ProfilePath);
        // Placeholder weights (Tag, Rarity, Duplicate, New, High value, Unknown); refined later per the specification.
        profile.Author(30, 15, 15, 15, 10, 15, new[] { 0, 60, 30, 10 }, new[] { 60, 28, 10, 2 }, new[] { 45, 35, 17, 3 }, 1.5f, 10);
        EditorUtility.SetDirty(profile);
        var templates = new[]
        {
            Template("reef-shelf", "Reef Shelf", ReefShelf()),
            Template("kelp-fork", "Kelp Fork", KelpFork()),
            Template("trench-spiral", "Trench Spiral", TrenchSpiral()),
        };
        foreach (var template in templates)
        {
            string error = template.Validate(profile.MinimumEncounters);
            if (error != null) throw new InvalidOperationException(error);
        }
        // Only Kelp Fork is painted so far; Reef Shelf and Trench Spiral stay authored but out of the pool until their maps exist.
        var kelpFork = templates[1];
        kelpFork.AuthorArt(AuthorKelpForkArt(kelpFork)); EditorUtility.SetDirty(kelpFork);
        foreach (var unpainted in new[] { templates[0], templates[2] }) { unpainted.AuthorArt(null); EditorUtility.SetDirty(unpainted); }
        var biome = AssetDatabase.LoadAssetAtPath<BiomeDefinition>(CoastalBiomePath) ?? throw new InvalidOperationException("Missing " + CoastalBiomePath);
        biome.AuthorDescentMaps(templates.Where(t => t.Art != null).ToArray()); EditorUtility.SetDirty(biome);
        AssetDatabase.SaveAssets();
    }

    private static DescentMapTemplate Template(string id, string name, Node[] nodes)
    {
        var template = Load<DescentMapTemplate>(CoastalRoot + name.Replace(" ", "") + ".asset");
        template.Author(id, name, nodes); EditorUtility.SetDirty(template);
        return template;
    }

    /// <summary>11 depths; alternating two- and three-way rows, the Apex beside a quieter route on depth 10, one landing at the end.</summary>
    private static Node[] ReefShelf() => new[]
    {
        N("A0", 0, .30f, "A1", "B1"), N("B0", 0, .70f, "B1", "C1"),
        N("A1", 1, .15f, "A2"), N("B1", 1, .50f, "A2", "B2"), N("C1", 1, .85f, "B2"),
        N("A2", 2, .30f, "A3", "B3"), N("B2", 2, .75f, "B3", "C3"),
        N("A3", 3, .15f, "A4"), N("B3", 3, .50f, "A4", "B4"), N("C3", 3, .88f, "B4"),
        N("A4", 4, .35f, "A5", "B5"), N("B4", 4, .70f, "B5"),
        N("A5", 5, .20f, "A6"), N("B5", 5, .60f, "A6", "B6"),
        N("A6", 6, .40f, "A7", "B7"), N("B6", 6, .85f, "B7", "C7"),
        N("A7", 7, .15f, "A8"), N("B7", 7, .55f, "A8", "B8"), N("C7", 7, .90f, "B8"),
        N("A8", 8, .35f, "A9"), N("B8", 8, .70f, "A9", "B9"),
        N("A9", 9, .30f, "A10"), Apex("B9", 9, .75f, "A10"),
        N("A10", 10, .50f),
    };

    /// <summary>15 depths opening three ways, weaving between two- and three-way depths, the Apex among three choices on depth 14
    /// (the owner's drawing), converging to one final encounter.</summary>
    private static Node[] KelpFork() => new[]
    {
        N("A0", 0, .40f, "A1"), N("B0", 0, .56f, "A1", "B1"), N("C0", 0, .71f, "B1"),
        N("A1", 1, .42f, "A2", "B2"), N("B1", 1, .63f, "B2", "C2"),
        N("A2", 2, .29f, "A3", "B3"), N("B2", 2, .50f, "B3"), N("C2", 2, .68f, "B3", "C3"),
        N("A3", 3, .36f, "A4"), N("B3", 3, .54f, "A4", "B4"), N("C3", 3, .69f, "B4"),
        N("A4", 4, .39f, "A5", "B5"), N("B4", 4, .61f, "B5", "C5"),
        N("A5", 5, .27f, "A6"), N("B5", 5, .45f, "A6", "B6"), N("C5", 5, .61f, "B6"),
        N("A6", 6, .40f, "A7", "B7"), N("B6", 6, .61f, "B7"),
        N("A7", 7, .28f, "A8"), N("B7", 7, .56f, "A8", "B8", "C8"),
        N("A8", 8, .33f, "A9"), N("B8", 8, .51f, "A9", "B9"), N("C8", 8, .69f, "B9"),
        N("A9", 9, .41f, "A10", "B10"), N("B9", 9, .63f, "B10", "C10"),
        N("A10", 10, .26f, "A11"), N("B10", 10, .48f, "A11", "B11"), N("C10", 10, .73f, "B11", "C11"),
        N("A11", 11, .35f, "A12"), N("B11", 11, .56f, "A12", "B12"), N("C11", 11, .74f, "B12"),
        N("A12", 12, .43f, "A13", "B13"), N("B12", 12, .64f, "B13", "C13"),
        N("A13", 13, .30f, "A14"), Apex("B13", 13, .50f, "A14"), N("C13", 13, .68f, "A14"),
        N("A14", 14, .47f),
    };

    /// <summary>10 depths that spiral between narrow and wide rows, the Apex among three choices on depth 9 and two endings.</summary>
    private static Node[] TrenchSpiral() => new[]
    {
        N("A0", 0, .25f, "A1", "B1"), N("B0", 0, .75f, "B1"),
        N("A1", 1, .15f, "A2"), N("B1", 1, .60f, "A2", "B2", "C2"),
        N("A2", 2, .30f, "A3", "B3"), N("B2", 2, .60f, "B3"), N("C2", 2, .90f, "C3"),
        N("A3", 3, .20f, "A4"), N("B3", 3, .55f, "A4", "B4"), N("C3", 3, .85f, "B4"),
        N("A4", 4, .40f, "A5", "B5"), N("B4", 4, .80f, "B5"),
        N("A5", 5, .15f, "A6"), N("B5", 5, .55f, "A6", "B6", "C6"),
        N("A6", 6, .30f, "A7"), N("B6", 6, .60f, "A7", "B7"), N("C6", 6, .90f, "B7"),
        N("A7", 7, .20f, "A8", "B8"), N("B7", 7, .70f, "B8", "C8"),
        N("A8", 8, .15f, "A9"), Apex("B8", 8, .50f, "A9", "B9"), N("C8", 8, .85f, "B9"),
        N("A9", 9, .35f), N("B9", 9, .70f),
    };

    private static Node N(string id, int row, float x, params string[] next) => new Node(id, row, x, false, next);
    private static Node Apex(string id, int row, float x, params string[] next) => new Node(id, row, x, true, next);

    // ------------------------------------------------------------------------------------------------------------- art
    [Serializable] private sealed class MapLayout { public int[] imageSize; public float contentScale; public int[] housingWindow; public LayoutNode[] nodes; public LayoutRoute[] routes; }
    [Serializable] private sealed class LayoutNode { public string id; public float[] center; }
    [Serializable] private sealed class LayoutRoute { public string from, to, sprite; public float[] rect; }

    /// <summary>
    /// Imports the Navigate art made by Tools/Art/make_navigate_art.py: the housing like the Landing housing (point-filtered at
    /// its own pixels), the two map layers at their full 2000 x 7675 resolution and the per-link highlights, smoothly filtered.
    /// Every texture is uncompressed and without mipmaps.
    /// </summary>
    public static void ImportArt()
    {
        if (!File.Exists(MachinePath) || !File.Exists(KelpForkArtRoot + "kelp-fork-layout.json"))
            throw new InvalidOperationException("Generate the Navigate art first (Tools/Art/make_navigate_art.py).");
        Import(MachinePath, FilterMode.Point, 2048);
        Import(KelpForkArtRoot + "kelp-fork-background.png", FilterMode.Bilinear, 8192);
        Import(KelpForkArtRoot + "kelp-fork-connections.png", FilterMode.Bilinear, 8192);
        foreach (string file in Directory.GetFiles(KelpForkArtRoot + "Routes", "route-*.png")) Import(file.Replace('\\', '/'), FilterMode.Bilinear, 2048);
        if (!File.Exists(NameScrollRoot + "name-scroll.json")) throw new InvalidOperationException("Generate the name scroll first (Tools/Art/make_navigate_name_scroll.py).");
        foreach (string frame in NameScrollFrames()) Import(frame, FilterMode.Bilinear, 2048);
        if (!File.Exists(SelectionRoot + "selection-glow.png"))
            throw new InvalidOperationException("Generate the selection glow first (Tools/Art/make_navigate_selection.py).");
        Import(SelectionRoot + "selection-glow.png", FilterMode.Bilinear, 2048);
        if (!File.Exists(NodeFitPath)) throw new InvalidOperationException("Generate the Navigate node icons first (Tools/Art/make_navigate_node_icons.py).");
        foreach (string path in IconLabels.Select(NodeIconPath).Concat(NodeStonePaths()))
        {
            if (!File.Exists(path)) throw new InvalidOperationException("Generate the Navigate node icons first (Tools/Art/make_navigate_node_icons.py).");
            Import(path, FilterMode.Bilinear, 2048);
        }
        var layout = Layout();
        var machine = AssetDatabase.LoadAssetAtPath<Sprite>(MachinePath);
        // The housing draws at the shared machine bounds; the map window is its open window in stage pixels, grown by 2 px a side.
        float scale = TackleMachineGeometry.StageBounds.width / machine.rect.width;
        var w = layout.housingWindow;
        float left = TackleMachineGeometry.StageBounds.x + w[0] * scale, top = TackleMachineGeometry.StageBounds.y + w[1] * scale;
        MapWindow = UnityEngine.Rect.MinMaxRect(Mathf.Floor(left) - 2, Mathf.Floor(top) - 2, Mathf.Ceil(left + w[2] * scale) + 2, Mathf.Ceil(top + w[3] * scale) + 2);
    }

    /// <summary>The prepared rune file for nodes with this label.</summary>
    public static string NodeIconPath(string label) => NodeIconRoot + "node-" + label.ToLowerInvariant().Replace(' ', '-') + ".png";

    /// <summary>Each rune's fit on each stone, written by the art script.</summary>
    public const string NodeFitPath = NodeIconRoot + "node-fit.json";

    /// <summary>The stone files, in the order nodes cycle through them.</summary>
    public static string[] NodeStonePaths() => NodeFit().stones.Select(s => NodeIconRoot + "Stones/stone-" + s + ".png").ToArray();

    /// <summary>The art script's stone order and rune fits.</summary>
    public static NodeFitFile NodeFit() => JsonUtility.FromJson<NodeFitFile>(File.ReadAllText(NodeFitPath));

    [Serializable] public sealed class NodeFitFile { public string[] stones; public RuneFits[] runes; }
    [Serializable] public sealed class RuneFits { public string label; public StoneFit[] fits; }
    [Serializable] public sealed class StoneFit { public string stone; public float scale, x, y; }

    /// <summary>The name scroll's frame files, in order.</summary>
    public static string[] NameScrollFrames() =>
        Enumerable.Range(0, NameScrollLayout().frames).Select(i => NameScrollRoot + "name-scroll-" + i.ToString("00") + ".png").ToArray();

    private static ScrollLayout NameScrollLayout() => JsonUtility.FromJson<ScrollLayout>(File.ReadAllText(NameScrollRoot + "name-scroll.json"));

    [Serializable] private sealed class ScrollLayout { public int frames; public int[] cell; public int[] open; public int[] reveal; }

    private static MapLayout Layout() => JsonUtility.FromJson<MapLayout>(File.ReadAllText(KelpForkArtRoot + "kelp-fork-layout.json"));

    /// <summary>Single sprite, uncompressed, no mipmaps, full-rect mesh; re-imports only when a setting differs.</summary>
    private static void Import(string path, FilterMode filter, int maxSize)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path) ?? throw new InvalidOperationException("Missing Navigate art: " + path);
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
        bool same = importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single && importer.filterMode == filter
            && !importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed && importer.maxTextureSize == maxSize
            && importer.npotScale == TextureImporterNPOTScale.None && importer.wrapMode == TextureWrapMode.Clamp && settings.spriteMeshType == SpriteMeshType.FullRect;
        if (same) return;
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.spritePixelsPerUnit = 100;
        importer.spritePivot = new Vector2(.5f, .5f); importer.spriteBorder = Vector4.zero;
        importer.filterMode = filter; importer.wrapMode = TextureWrapMode.Clamp; importer.mipmapEnabled = false; importer.isReadable = false;
        importer.sRGBTexture = true; importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = maxSize; importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }

    /// <summary>The chosen link's drifting-light material, created once and kept on its shader.</summary>
    private static Material RouteFlowMaterial()
    {
        var shader = Shader.Find("Deepwater/UI Route Flow") ?? throw new InvalidOperationException("Missing shader Deepwater/UI Route Flow.");
        var material = AssetDatabase.LoadAssetAtPath<Material>(RouteFlowMaterialPath);
        if (material == null) { material = new Material(shader) { name = "RouteFlow" }; AssetDatabase.CreateAsset(material, RouteFlowMaterialPath); }
        else if (material.shader != shader) { material.shader = shader; EditorUtility.SetDirty(material); }
        return material;
    }

    /// <summary>
    /// The chosen node's marker in the icon layer: a warm additive glow, moved just behind the chosen node and animated by
    /// DescentNodeSelectionMarker, which also bobs the stone and gives the chosen link its drifting light.
    /// </summary>
    private static DescentNodeSelectionMarker SelectionMarker(RectTransform layer)
    {
        var glow = Rect(layer, "Selection glow", new Rect(0, 0, 170, 170)).gameObject.AddComponent<Image>();
        glow.raycastTarget = false; glow.sprite = AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(SelectionRoot + "selection-glow.png");
        glow.material = TackleBlackMarketSetup.CandleLightMaterial(); glow.rectTransform.pivot = new Vector2(.5f, .5f); glow.enabled = false;
        var marker = glow.gameObject.AddComponent<DescentNodeSelectionMarker>();
        var data = new SerializedObject(marker);
        Bind(data, "glow", glow); Bind(data, "routeFlow", RouteFlowMaterial());
        data.ApplyModifiedPropertiesWithoutUndo();
        return marker;
    }

    /// <summary>
    /// Kelp Fork's painted map: both layers, each node's authored icon centre and each link's highlight, from the art's layout
    /// in image pixels scaled by 0.4 into the 800 x 3070 map content. Checked against the template, so the painted routes and the
    /// game's graph cannot drift apart.
    /// </summary>
    private static DescentMapArt AuthorKelpForkArt(DescentMapTemplate template)
    {
        var layout = Layout();
        if (Mathf.Abs(layout.imageSize[0] * layout.contentScale - ContentSize.x) > .01f || Mathf.Abs(layout.imageSize[1] * layout.contentScale - ContentSize.y) > .01f)
            throw new InvalidOperationException("Kelp Fork's painting does not scale to the 800 x 3070 map content.");
        float k = layout.contentScale;
        var spots = layout.nodes.Select(n => new DescentMapArt.NodeSpot(n.id, new Vector2(n.center[0] * k, n.center[1] * k))).ToArray();
        var routes = layout.routes.Select(r => new DescentMapArt.Route(r.from, r.to,
            AssetDatabase.LoadAssetAtPath<Sprite>(KelpForkArtRoot + "Routes/" + r.sprite + ".png") ?? throw new InvalidOperationException("Missing route " + r.sprite),
            new Rect(r.rect[0] * k, r.rect[1] * k, r.rect[2] * k, r.rect[3] * k))).ToArray();
        var art = Load<DescentMapArt>(KelpForkArtPath);
        art.Author(AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(KelpForkArtRoot + "kelp-fork-background.png"),
            AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(KelpForkArtRoot + "kelp-fork-connections.png"), ContentSize, spots, routes);
        EditorUtility.SetDirty(art);
        string error = art.Validate(template);
        if (error != null) throw new InvalidOperationException(error);
        return art;
    }

    // ------------------------------------------------------------------------------------------------------------- screen
    /// <summary>
    /// The Navigate canvas, laid out like the Landing phase: the desk, the YOUR RIG cabinet, the top bar, the Navigate machine
    /// whose whole window is the scrolling map, the message strip, and the console with the routes readout and Descend. The map
    /// content holds four layers in order (painting, quiet route layer, lit links, encounter icons); the housing is drawn above
    /// it, so its frame covers the map's edge.
    /// </summary>
    public static void BuildPrefab()
    {
        var root = new GameObject("Tackle Descent Map", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(DescentMapView));
        try
        {
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = SortingOrder;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root.AddComponent<Image>().color = new Color32(14, 17, 15, 255);
            var stage = Rect(root.transform, "1920x1080 Stage", new Rect(0, 0, 1920, 1080));
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(.5f, .5f); stage.anchoredPosition = Vector2.zero;
            var view = new SerializedObject(root.GetComponent<DescentMapView>());

            Sprite("desk-background", stage, "Desk", new Rect(0, 0, 1920, 1080));
            Sprite("rig-cabinet", stage, "Rig cabinet", new Rect(24, 44, 380, 995));
            Text(stage, "RigTitle", "YOUR RIG", new Rect(70, 105, 290, 42), 23, true, Cream);
            Sprite("title-plaque", stage, "Title plate", new Rect(570, 28, 780, 116), 1.11111111f);
            var title = Text(stage, "Title", "COASTAL WATERS / NAVIGATE", new Rect(590, 65, 740, 47), 28, true, Cream);
            Sprite("haul-plaque", stage, "Haul plate", new Rect(1430, 29, 345, 116));
            var haul = Text(stage, "Haul", "HAUL 0", new Rect(1450, 70, 300, 40), 26, true, new Color32(215, 172, 85, 255));

            // The map fills the machine's window: a clipped viewport scrolled vertically through the painted map.
            var window = Rect(stage, "Map window", MapWindow);
            var viewport = Rect(window, "Viewport", new Rect(0, 0, MapWindow.width, MapWindow.height)); viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.01f);
            var content = Rect(viewport, "Content", new Rect(0, 0, ContentSize.x, ContentSize.y));
            float fit = MapWindow.width / ContentSize.x; content.localScale = new Vector3(fit, fit, 1);
            var scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = content; scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 40; scroll.inertia = false;
            var background = Stretch(content, "Map background").gameObject.AddComponent<Image>(); background.raycastTarget = false;
            background.sprite = AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(KelpForkArtRoot + "kelp-fork-background.png");
            var connections = Stretch(content, "Map connections").gameObject.AddComponent<Image>(); connections.raycastTarget = false;
            connections.sprite = AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(KelpForkArtRoot + "kelp-fork-connections.png");
            var routeLayer = Stretch(content, "Route highlights");
            var route = Rect(routeLayer, "Route template", new Rect(0, 0, 10, 10)).gameObject.AddComponent<Image>();
            route.raycastTarget = false; route.gameObject.SetActive(false);
            var nodeLayer = Stretch(content, "Encounter icons");
            var node = NodeTemplate(nodeLayer);
            var marker = SelectionMarker(nodeLayer);
            var housing = Rect(stage, "Navigate machine", TackleMachineGeometry.StageBounds).gameObject.AddComponent<Image>();
            housing.sprite = AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(MachinePath); housing.raycastTarget = false;

            Sprite("message-strip", stage, "Message strip", new Rect(525, 836, 1140, 54), 1.66666667f);
            var notice = Text(stage, "Notice", "", new Rect(555, 844, 1080, 35), 24, false, Cream, 17);
            Sprite("control-console", stage, "Console", new Rect(492, 897, 1310, 165), 2f);
            Sprite("readout-glass-wide", stage, "Routes readout", new Rect(545, 920, 505, 116), 1.33333333f);
            var routesOpen = Text(stage, "Routes", "", new Rect(570, 933, 455, 30), 22, true, Cream, 12);
            var detail = Text(stage, "Detail", "", new Rect(570, 968, 455, 52), 23, false, Readout, 16);
            var descend = Button(stage, "Descend", new Rect(1120, 920, 600, 116), out var descendLabel);
            var key = Sprite("keycap", descend.transform.Find("Visual"), "Keycap", new Rect(440, 30, 128, 48), 4);
            Text(key.transform, "Binding", "SPACE", new Rect(5, 9, 118, 28), 18, true, Cream);

            var rigScroll = Scroll(stage, "Rig Scroll", new Rect(62, 189, 315, 825), out var rigContent);
            var emptyRig = Text(stage, "EmptyRig", "NO CREATURES ATTACHED", new Rect(80, 225, 280, 150), 21, false, Cream, 15);

            Bind(view, "scroll", scroll); Bind(view, "content", content); Bind(view, "mapBackground", background); Bind(view, "mapConnections", connections);
            Bind(view, "routeLayer", routeLayer); Bind(view, "nodeLayer", nodeLayer); Bind(view, "routeTemplate", route); Bind(view, "nodeTemplate", node);
            Bind(view, "selectionMarker", marker);
            var fitFile = NodeFit();
            var stonePaths = NodeStonePaths();
            var stones = view.FindProperty("nodeStones"); stones.arraySize = stonePaths.Length;
            for (int i = 0; i < stonePaths.Length; i++)
                stones.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(stonePaths[i]);
            var icons = view.FindProperty("nodeIcons"); icons.arraySize = IconLabels.Length;
            for (int i = 0; i < IconLabels.Length; i++)
            {
                var entry = icons.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("Label").stringValue = IconLabels[i];
                entry.FindPropertyRelative("Icon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(NodeIconPath(IconLabels[i]));
                var rune = fitFile.runes.FirstOrDefault(r => string.Equals(r.label, IconLabels[i], StringComparison.OrdinalIgnoreCase))
                    ?? throw new InvalidOperationException("node-fit.json has no fit for " + IconLabels[i] + ".");
                var fits = entry.FindPropertyRelative("Fits"); fits.arraySize = fitFile.stones.Length;
                for (int k = 0; k < fitFile.stones.Length; k++)
                {
                    var stoneFit = rune.fits.FirstOrDefault(f => f.stone == fitFile.stones[k])
                        ?? throw new InvalidOperationException("node-fit.json has no fit for " + IconLabels[i] + " on " + fitFile.stones[k] + ".");
                    fits.GetArrayElementAtIndex(k).FindPropertyRelative("Scale").floatValue = stoneFit.scale;
                    fits.GetArrayElementAtIndex(k).FindPropertyRelative("Offset").vector2Value = new Vector2(stoneFit.x, stoneFit.y);
                }
            }
            Bind(view, "title", title); Bind(view, "haul", haul); Bind(view, "notice", notice); Bind(view, "routesOpen", routesOpen); Bind(view, "detail", detail);
            Bind(view, "descend", descend); Bind(view, "descendLabel", descendLabel);
            Bind(view, "rigScroll", rigScroll); Bind(view, "rigContent", rigContent); Bind(view, "emptyRig", emptyRig);
            Bind(view, "rigCardPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(TackleArtSetup.RigPrefabPath).GetComponent<TackleRigCardView>());
            view.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(false);
            TackleCardTooltipSetup.ConfigurePhase(root);
            TackleConsoleSetup.Configure(root); TackleTopBarSetup.Configure(root);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        AssetDatabase.SaveAssets();
    }

    /// <summary>
    /// The inactive encounter icon (a painted icon for kinds that have one, otherwise a placeholder disc), centred on its authored point in map content
    /// units: a cream halo on the selected node, a gold ring on reachable nodes, a disc in the guarantee's colour, and its name
    /// scroll: a parchment strip that unrolls to the right while the pointer is over the node, with the guarantee label laid over
    /// the open strip and written out letter by letter as the parchment under each letter opens. A transparent hit area covers the disc so a pointer click selects it and hovering opens the name.
    /// </summary>
    private static Button NodeTemplate(RectTransform layer)
    {
        var rect = (RectTransform)new GameObject("Node template", typeof(RectTransform)).transform; rect.SetParent(layer, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(.5f, .5f); rect.sizeDelta = new Vector2(76, 76);
        rect.gameObject.AddComponent<CanvasGroup>();
        var hit = rect.gameObject.AddComponent<Image>(); hit.color = Color.clear; hit.raycastTarget = true;
        var halo = Circle(rect, "Selection", new Rect(4, 4, 68, 68)); halo.color = Cream; halo.enabled = false;
        var ring = Circle(rect, "Ring", new Rect(11, 11, 54, 54)); ring.color = Brass;
        var marker = Circle(rect, "Marker", new Rect(16, 16, 44, 44));
        // A painted icon for nodes whose kind has one; the view enables it (and hides the marker) per node.
        var icon = Rect(rect, "Icon", new Rect(6, 6, 64, 64)).gameObject.AddComponent<Image>(); icon.raycastTarget = false; icon.preserveAspect = true; icon.enabled = false;
        // The rune laid on the stone, a child so it grows and bobs with it; the view fits it to the node's stone.
        var rune = Rect(icon.rectTransform, "Rune", new Rect(0, 0, 64, 64)).gameObject.AddComponent<Image>(); rune.raycastTarget = false; rune.preserveAspect = true; rune.enabled = false;
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = marker; button.transition = Selectable.Transition.ColorTint;
        var colors = button.colors; colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f); colors.disabledColor = Color.white; button.colors = colors;
        // The name scroll: each frame keeps its whole cell, vertically centred on the node, its left edge just right of the icon.
        var layout = NameScrollLayout(); float k = NameScrollScale;
        var frame = new Rect(38 + NameScrollOffset, 38 - layout.cell[1] * k / 2, layout.cell[0] * k, layout.cell[1] * k);
        var scroll = Rect(rect, "Name scroll", frame).gameObject.AddComponent<Image>(); scroll.raycastTarget = false; scroll.enabled = false;
        var open = new Rect(frame.x + layout.open[0] * k + 5, frame.y + layout.open[1] * k + 1, layout.open[2] * k - 10, layout.open[3] * k - 2);
        var label = Text(rect, "Name", "TAG", open, 20, false, ScrollInk, 11); label.textWrappingMode = TextWrappingModes.NoWrap;
        var names = new SerializedObject(rect.gameObject.AddComponent<DescentNodeNameScroll>());
        Bind(names, "scroll", scroll); Bind(names, "label", label);
        var frames = names.FindProperty("frames"); var files = NameScrollFrames(); frames.arraySize = files.Length;
        for (int i = 0; i < files.Length; i++)
            frames.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(files[i]) ?? throw new InvalidOperationException("Missing " + files[i]);
        // Each frame's reveal edge, as a share of the frame's width: the name's letters show up to it.
        var edges = names.FindProperty("revealEdges"); edges.arraySize = layout.reveal.Length;
        for (int i = 0; i < layout.reveal.Length; i++) edges.GetArrayElementAtIndex(i).floatValue = layout.reveal[i] / (float)layout.cell[0];
        names.ApplyModifiedPropertiesWithoutUndo();
        rect.gameObject.SetActive(false);
        return button;
    }

    // ------------------------------------------------------------------------------------------------------------- scene
    /// <summary>Instantiates the map canvas and binds it and the descent profile to the controller and run view.</summary>
    public static void Install(Scene scene)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var profile = AssetDatabase.LoadAssetAtPath<DescentMapProfile>(ProfilePath);
        if (prefab == null || profile == null) return;
        var controller = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<FishingRunController>(true)).FirstOrDefault();
        if (controller == null) return;
        var controllerData = new SerializedObject(controller);
        var runView = (FishingRunView)controllerData.FindProperty("fishingRunView").objectReferenceValue;
        if (runView == null) return;
        var map = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<DescentMapView>(true)).FirstOrDefault()
            ?? ((GameObject)PrefabUtility.InstantiatePrefab(prefab, scene)).GetComponent<DescentMapView>();
        if (map.transform.parent != null) map.transform.SetParent(null, false);
        map.gameObject.SetActive(false);
        controllerData.FindProperty("descentMapProfile").objectReferenceValue = profile; controllerData.ApplyModifiedPropertiesWithoutUndo();
        var viewData = new SerializedObject(runView); viewData.FindProperty("descentMapView").objectReferenceValue = map; viewData.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.RecordPrefabInstancePropertyModifications(controller); PrefabUtility.RecordPrefabInstancePropertyModifications(runView);
    }

    // ------------------------------------------------------------------------------------------------------------- helpers
    private static T Load<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) { asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); }
        return asset;
    }

    private static void Folder(string parent, string name) { if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name); }

    private static RectTransform Rect(Transform parent, string name, Rect bounds)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); rect.anchoredPosition = new Vector2(bounds.x, -bounds.y); rect.sizeDelta = bounds.size;
        return rect;
    }

    /// <summary>A layer stretched over its whole parent (the map content's layers share its size, position and pivot).</summary>
    private static RectTransform Stretch(Transform parent, string name)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.pivot = new Vector2(0, 1); rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static Image Circle(Transform parent, string name, Rect bounds)
    {
        var image = Rect(parent, name, bounds).gameObject.AddComponent<Image>(); image.raycastTarget = false;
        image.sprite = AssetDatabase.GetBuiltinExtraResource<UnityEngine.Sprite>("UI/Skin/Knob.psd"); return image;
    }

    /// <summary>A shared Tackle sprite; with a pixels-per-unit multiplier it is 9-sliced at its authored borders.</summary>
    private static Image Sprite(string name, Transform parent, string objectName, Rect bounds, float ppu = 0)
    {
        var image = Rect(parent, objectName, bounds).gameObject.AddComponent<Image>(); image.raycastTarget = false;
        image.sprite = AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(TackleArtSetup.Root + "Art/Common/" + name + ".png")
            ?? throw new InvalidOperationException("Missing Tackle art: " + name);
        if (ppu > 0) { image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = ppu; }
        return image;
    }

    private static TMP_Text Text(Transform parent, string name, string content, Rect bounds, float size, bool display, Color color, float min = 0)
    {
        var text = Rect(parent, name, bounds).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TackleArtSetup.Root + "Fonts/" + (display ? "PressStart2P" : "VT323") + ".asset");
        text.text = content; text.fontSize = size; text.color = color; text.raycastTarget = false; text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal; text.richText = false;
        if (min > 0) { text.enableAutoSizing = true; text.fontSizeMin = min; text.fontSizeMax = size; }
        return text;
    }

    /// <summary>A clipped vertical list (the rig cabinet's column) without a visible background.</summary>
    private static ScrollRect Scroll(Transform parent, string name, Rect bounds, out RectTransform content)
    {
        var root = Rect(parent, name, bounds); var scroll = root.gameObject.AddComponent<ScrollRect>();
        var viewport = Rect(root, "Viewport", new Rect(0, 0, bounds.width, bounds.height)); viewport.gameObject.AddComponent<RectMask2D>();
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        content = Rect(viewport, "Content", new Rect(0, 0, bounds.width, bounds.height)); scroll.viewport = viewport; scroll.content = content;
        scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped; return scroll;
    }

    /// <summary>The console's primary button, as Landing's Strike: the Tackle press feedback, focus marks for keyboard/gamepad.</summary>
    private static Button Button(Transform parent, string name, Rect bounds, out TMP_Text label)
    {
        var rect = Rect(parent, name, bounds); var hit = rect.gameObject.AddComponent<Image>(); hit.color = Color.clear;
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = hit; button.transition = Selectable.Transition.None;
        var visual = Rect(rect, "Visual", new Rect(0, 0, bounds.width, bounds.height)); visual.gameObject.AddComponent<CanvasGroup>();
        Sprite("button-primary", visual, "Plate", new Rect(0, 0, bounds.width, bounds.height), 1.42857143f);
        label = Text(visual, "Label", "DESCEND", new Rect(15, 8, 390, 100), 30, true, Ink, 16); label.textWrappingMode = TextWrappingModes.NoWrap;
        var focus = Sprite("focus-corners", rect, "Focus", new Rect(0, 0, bounds.width, bounds.height), 1); focus.gameObject.SetActive(false);
        var feedback = new SerializedObject(rect.gameObject.AddComponent<TackleButtonFeedback>());
        feedback.FindProperty("visual").objectReferenceValue = visual; feedback.FindProperty("focusCorners").objectReferenceValue = focus.gameObject;
        feedback.ApplyModifiedPropertiesWithoutUndo();
        return button;
    }

    private static void Bind(SerializedObject data, string property, UnityEngine.Object value)
    {
        var field = data.FindProperty(property) ?? throw new InvalidOperationException("Missing serialized field: " + property);
        field.objectReferenceValue = value;
    }
}
