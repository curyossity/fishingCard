using System;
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
/// map templates, and the Navigate map screen (a mockup presentation until the final art is decided), then binds them in the
/// comparison scene: the controller's profile (which switches Discover from the slot machine backup to the map) and the run
/// view's map. Idempotent; SlotMachineSetup.Install re-applies the binding when the game scene is regenerated.
/// </summary>
public static class DescentMapSetup
{
    public const string Root = "Assets/Descent/";
    public const string ProfilePath = Root + "DescentMapProfile.asset";
    public const string CoastalRoot = Root + "Coastal/";
    public const string PrefabPath = TackleDiscoverArtSetup.Root + "Prefabs/DescentMap.prefab";
    public const string CoastalBiomePath = "Assets/Biomes/Coastal Waters.asset";
    /// <summary>The same layer as the Discover canvas it replaces: above the Harbor, below Landing and the transition.</summary>
    public const int SortingOrder = 70;
    private static readonly Color Cream = new Color32(233, 220, 177, 255), Brass = new Color32(238, 196, 102, 255), Mint = new Color32(150, 226, 196, 255);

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
        AuthorContent(); BuildPrefab(); AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------------------------------------------------- content
    /// <summary>The placeholder tuning and Coastal Waters' three handcrafted layouts, assigned to the biome.</summary>
    public static void AuthorContent()
    {
        Folder("Assets", "Descent"); Folder("Assets/Descent", "Coastal");
        var profile = Load<DescentMapProfile>(ProfilePath);
        // Placeholder weights (Tag, Rarity, Duplicate, New, High value, Unknown); refined later per the specification.
        profile.Author(30, 15, 15, 15, 10, 15, new[] { 0, 60, 30, 10 }, new[] { 60, 28, 10, 2 }, 1.5f, 10);
        EditorUtility.SetDirty(profile);
        var templates = new[]
        {
            Template("reef-shelf", "Reef Shelf", ReefShelf()),
            Template("kelp-fork", "Kelp Fork", KelpFork()),
            Template("trench-spiral", "Trench Spiral", TrenchSpiral()),
        };
        var biome = AssetDatabase.LoadAssetAtPath<BiomeDefinition>(CoastalBiomePath) ?? throw new InvalidOperationException("Missing " + CoastalBiomePath);
        biome.AuthorDescentMaps(templates); EditorUtility.SetDirty(biome);
        foreach (var template in templates)
        {
            string error = template.Validate(profile.MinimumEncounters);
            if (error != null) throw new InvalidOperationException(error);
        }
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

    /// <summary>12 depths opening three ways, with a wide middle and the Apex on depth 11, converging to one final encounter.</summary>
    private static Node[] KelpFork() => new[]
    {
        N("A0", 0, .20f, "A1"), N("B0", 0, .55f, "A1", "B1"), N("C0", 0, .85f, "C1"),
        N("A1", 1, .30f, "A2", "B2"), N("B1", 1, .60f, "B2"), N("C1", 1, .90f, "B2", "C2"),
        N("A2", 2, .15f, "A3"), N("B2", 2, .50f, "A3", "B3", "C3"), N("C2", 2, .85f, "C3"),
        N("A3", 3, .25f, "A4", "B4"), N("B3", 3, .55f, "B4"), N("C3", 3, .80f, "B4"),
        N("A4", 4, .35f, "A5"), N("B4", 4, .70f, "A5", "B5"),
        N("A5", 5, .20f, "A6", "B6"), N("B5", 5, .75f, "B6", "C6"),
        N("A6", 6, .15f, "A7"), N("B6", 6, .50f, "A7", "B7"), N("C6", 6, .85f, "B7"),
        N("A7", 7, .30f, "A8"), N("B7", 7, .70f, "A8", "B8"),
        N("A8", 8, .25f, "A9", "B9"), N("B8", 8, .80f, "B9", "C9"),
        N("A9", 9, .15f, "A10"), N("B9", 9, .50f, "A10", "B10"), N("C9", 9, .85f, "B10"),
        N("A10", 10, .35f, "A11"), Apex("B10", 10, .75f, "A11"),
        N("A11", 11, .50f),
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

    // ------------------------------------------------------------------------------------------------------------- screen
    /// <summary>
    /// The Navigate canvas (mockup): a deep-water backdrop, the phases' title and haul plaques, the scrollable map column with
    /// inactive node and path templates the view instantiates per map, a legend and the selected node's detail with Descend.
    /// </summary>
    public static void BuildPrefab()
    {
        var root = new GameObject("Tackle Descent Map", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(DescentMapView));
        try
        {
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = SortingOrder;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root.AddComponent<Image>().color = new Color32(6, 16, 22, 255);
            var stage = Rect(root.transform, "1920x1080 Stage", new Rect(0, 0, 1920, 1080));
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(.5f, .5f); stage.anchoredPosition = Vector2.zero;
            // Mockup backdrop: water darkening with depth, in bands, until the biome artwork is designed.
            Color32[] bands = { new Color32(22, 58, 70, 255), new Color32(16, 46, 58, 255), new Color32(12, 36, 48, 255), new Color32(9, 28, 38, 255), new Color32(7, 20, 30, 255), new Color32(5, 14, 22, 255) };
            for (int i = 0; i < bands.Length; i++) Fill(stage, "Water " + (i + 1), new Rect(0, i * 180, 1920, 180), bands[i]);
            var view = new SerializedObject(root.GetComponent<DescentMapView>());

            Sprite("title-plaque", stage, "Title plate", new Rect(560, 24, 800, 110));
            var title = Text(stage, "Title", "COASTAL WATERS  ·  NAVIGATE", new Rect(580, 56, 760, 44), 24, true, Cream);
            Sprite("haul-plaque", stage, "Haul plate", new Rect(1520, 34, 300, 114));
            var haul = Text(stage, "Haul", "HAUL 0", new Rect(1556, 70, 228, 44), 24, true, Brass);
            var depth = Text(stage, "Depth", "DEPTH 0 / 11", new Rect(130, 64, 360, 40), 22, true, Mint);
            depth.alignment = TextAlignmentOptions.MidlineLeft;

            // The map column: a viewport that shows about 3–4 depths, scrolled through the whole biome.
            var frame = Fill(stage, "Map frame", new Rect(556, 150, 808, 910), new Color32(4, 10, 16, 140));
            var viewport = Rect(frame.transform, "Viewport", new Rect(4, 4, 800, 902)); viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.01f);
            var content = Rect(viewport, "Content", new Rect(0, 0, 800, 2800));
            var scroll = frame.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = content; scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 40; scroll.inertia = false;

            var edge = new GameObject("Path template", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            edge.transform.SetParent(content, false); var er = edge.rectTransform;
            er.anchorMin = er.anchorMax = new Vector2(0, 1); er.pivot = new Vector2(.5f, .5f); er.sizeDelta = new Vector2(10, 6);
            edge.raycastTarget = false; edge.gameObject.SetActive(false);
            var node = NodeTemplate(content);

            // Legend and notices on the left; the selected node and Descend on the right.
            var legend = Fill(stage, "Legend", new Rect(110, 160, 400, 470), new Color32(4, 10, 16, 150));
            Text(legend.transform, "Legend title", "ENCOUNTERS", new Rect(20, 18, 360, 30), 16, true, Brass).alignment = TextAlignmentOptions.MidlineLeft;
            var kinds = new[] { DescentEncounterKind.Tag, DescentEncounterKind.Rarity, DescentEncounterKind.DuplicateSpecies, DescentEncounterKind.NewSpecies,
                DescentEncounterKind.HighValue, DescentEncounterKind.Unknown, DescentEncounterKind.Apex };
            string[] names = { "Tag", "Rarity", "Upgrade a rig species", "New species", "High value", "Unknown", "Apex (harder)" };
            for (int i = 0; i < kinds.Length; i++)
            {
                var dot = Circle(legend.transform, "Dot " + kinds[i], new Rect(24, 66 + i * 56, 30, 30)); dot.color = DescentMapView.KindColor(kinds[i]);
                Text(legend.transform, "Kind " + kinds[i], names[i], new Rect(70, 62 + i * 56, 310, 38), 28, false, Cream).alignment = TextAlignmentOptions.MidlineLeft;
            }
            var notice = Text(stage, "Notice", "", new Rect(110, 650, 400, 300), 26, false, new Color32(240, 170, 120, 255));
            notice.alignment = TextAlignmentOptions.TopLeft;

            var detail = Fill(stage, "Detail", new Rect(1410, 380, 420, 420), new Color32(4, 10, 16, 170));
            Text(detail.transform, "Detail caption", "NEXT ENCOUNTER", new Rect(20, 18, 380, 30), 16, true, Brass).alignment = TextAlignmentOptions.MidlineLeft;
            var detailTitle = Text(detail.transform, "Detail title", "", new Rect(20, 62, 380, 44), 26, true, Cream); detailTitle.alignment = TextAlignmentOptions.MidlineLeft;
            var detailBody = Text(detail.transform, "Detail body", "", new Rect(20, 118, 380, 170), 28, false, Cream); detailBody.alignment = TextAlignmentOptions.TopLeft;
            var descend = Button(detail.transform, "Descend", new Rect(40, 300, 340, 100), "haul-plaque", out var descendFace);
            var descendLabel = Text(descendFace, "Label", "DESCEND", new Rect(40, 32, 260, 40), 20, true, Brass);
            descendLabel.textWrappingMode = TextWrappingModes.NoWrap;

            Bind(view, "scroll", scroll); Bind(view, "content", content); Bind(view, "nodeTemplate", node); Bind(view, "edgeTemplate", edge);
            Bind(view, "title", title); Bind(view, "depth", depth); Bind(view, "notice", notice); Bind(view, "detailTitle", detailTitle);
            Bind(view, "detailBody", detailBody); Bind(view, "haul", haul); Bind(view, "descend", descend); Bind(view, "descendLabel", descendLabel);
            view.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(false);
            TackleTopBarSetup.Configure(root);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        AssetDatabase.SaveAssets();
    }

    /// <summary>
    /// The inactive node marker: a cream halo shown on the selected node, a gold ring on reachable nodes, a coloured disc and
    /// its guarantee label beneath. A transparent hit area covers the whole node, so a pointer click on the disc or the label
    /// selects it (the drawn parts do not take pointer hits).
    /// </summary>
    private static Button NodeTemplate(RectTransform content)
    {
        var rect = (RectTransform)new GameObject("Node template", typeof(RectTransform)).transform; rect.SetParent(content, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(.5f, .5f); rect.sizeDelta = new Vector2(150, 110);
        rect.gameObject.AddComponent<CanvasGroup>();
        var hit = rect.gameObject.AddComponent<Image>(); hit.color = Color.clear; hit.raycastTarget = true;
        var halo = Circle(rect, "Selection", new Rect(27, -12, 96, 96)); halo.color = Cream; halo.enabled = false;
        var ring = Circle(rect, "Ring", new Rect(37, -2, 76, 76)); ring.color = Brass;
        var marker = Circle(rect, "Marker", new Rect(45, 6, 60, 60));
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = marker; button.transition = Selectable.Transition.ColorTint;
        var colors = button.colors; colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f); colors.disabledColor = Color.white; button.colors = colors;
        var label = Text(rect, "Label", "TAG", new Rect(-20, 74, 190, 34), 24, false, Cream); label.textWrappingMode = TextWrappingModes.NoWrap;
        rect.gameObject.SetActive(false);
        return button;
    }

    // ------------------------------------------------------------------------------------------------------------- scene
    /// <summary>Instantiates the map canvas and binds it and the profile; with the profile set, the map replaces the slot machine.</summary>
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

    private static Image Fill(Transform parent, string name, Rect bounds, Color color)
    { var image = Rect(parent, name, bounds).gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = false; return image; }

    private static Image Circle(Transform parent, string name, Rect bounds)
    {
        var image = Rect(parent, name, bounds).gameObject.AddComponent<Image>(); image.raycastTarget = false;
        image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"); return image;
    }

    private static Image Sprite(string name, Transform parent, string objectName, Rect bounds)
    {
        var image = Rect(parent, objectName, bounds).gameObject.AddComponent<Image>(); image.raycastTarget = false;
        image.sprite = AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(TackleDiscoverArtSetup.Root + "Art/Common/" + name + ".png")
            ?? throw new InvalidOperationException("Missing Tackle art: " + name);
        return image;
    }

    private static TMP_Text Text(Transform parent, string name, string content, Rect bounds, float size, bool display, Color color)
    {
        var text = Rect(parent, name, bounds).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TackleDiscoverArtSetup.Root + "Fonts/" + (display ? "PressStart2P" : "VT323") + ".asset");
        text.text = content; text.fontSize = size; text.color = color; text.raycastTarget = false; text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal; return text;
    }

    /// <summary>A plaque button with the Tackle press feedback; focus marks show only for keyboard/gamepad navigation.</summary>
    private static Button Button(Transform parent, string name, Rect bounds, string sprite, out RectTransform face)
    {
        var rect = Rect(parent, name, bounds); var hit = rect.gameObject.AddComponent<Image>(); hit.color = Color.clear;
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = hit; button.transition = Selectable.Transition.None;
        face = Sprite(sprite, rect, "Visual", new Rect(0, 0, bounds.width, bounds.height)).rectTransform; face.gameObject.AddComponent<CanvasGroup>();
        var focus = Sprite("focus-corners", rect, "Focus", new Rect(-6, -6, bounds.width + 12, bounds.height + 12)); focus.gameObject.SetActive(false);
        var feedback = new SerializedObject(rect.gameObject.AddComponent<TackleButtonFeedback>());
        feedback.FindProperty("visual").objectReferenceValue = face; feedback.FindProperty("focusCorners").objectReferenceValue = focus.gameObject;
        feedback.ApplyModifiedPropertiesWithoutUndo();
        return button;
    }

    private static void Bind(SerializedObject data, string property, UnityEngine.Object value)
    {
        var field = data.FindProperty(property) ?? throw new InvalidOperationException("Missing serialized field: " + property);
        field.objectReferenceValue = value;
    }
}
