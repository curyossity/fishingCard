using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Authors the Landing machine's lower row as a fishing winch: the line runs off a wound drum, through the brass lamp bank that
/// holds the attempt lamps, over a sprung guide arm and out through an eyelet. The row carries no captions: the lamps show the
/// attempts left, and the creature's tag already tells its movement (the fish marker still warns of a Predator's burst).
/// Art from Tools/Art/make_landing_winch_art.py, placed at the supplied layout (Docs/UIThemes/TackleApparatusConcept/LandingWinch).
/// A LandingWinch on the winch moves it with each strike: the drum turns, the line runs taut or slack and the guide arm
/// flexes. Idempotent; retained by score-rush and combat-card regeneration.
/// </summary>
public static class LandingWinchSetup
{
    public const string WinchName = "Landing winch", Folder = TackleDiscoverArtSetup.Root + "Art/Landing/Winch/";
    /// <summary>The removed lower-row captions, deleted from older prefabs.</summary>
    private static readonly string[] RemovedCaptions = { "Attempts", "Behavior" };
    /// <summary>Lamp centres in the bank: the first lamp's centre, the spacing, and the row's centre line (stage pixels, y down).</summary>
    public const float FirstLampX = 1016, LampStep = 81, LampY = 761, LampSize = 55;
    /// <summary>How many lamps the bank is spaced for; more attempts share the same width.</summary>
    public const int BankLamps = 4;
    private static readonly Color LineColor = new Color32(161, 128, 71, 255);
    private const float LineWidth = 2;
    /// <summary>Spin frames the drum alternates while it turns (Tools/Art/make_landing_winch_art.py).</summary>
    public const int SpinFrames = 2;

    /// <summary>A painted part: its art, the supplied rect (x, y, width, height, y down) and pivot (from the art's top-left).</summary>
    private struct Part
    {
        public string Key; public Rect Bounds; public Vector2 Pivot;
        public Part(string key, float x, float y, float w, float h, float px, float py) { Key = key; Bounds = new Rect(x, y, w, h); Pivot = new Vector2(px, py); }
    }
    // Back to front, as supplied: the bank behind its lamps, each mount behind what it holds.
    private static readonly Part[] Parts =
    {
        new Part("lamp-bank", 954, 727, 366, 68, .5f, .5f),
        new Part("spool-mount", 729, 743, 132, 49, .5f, .5f),
        new Part("spool-drum", 745, 726, 94, 67, .5f, .5f),
        new Part("guide-mount", 1388, 766, 107, 29, .5f, .5f),
        new Part("guide-spring", 1401, 749, 73, 21, .04f, .5f),
        new Part("guide-arm", 1463, 731, 92, 33, .06f, .82f),
        new Part("line-eyelet", 1580, 751, 23, 23, .5f, .5f),
    };
    /// <summary>The line's visible runs, drawn behind every part: drum to bank, bank to the guide arm, pulley to eyelet.</summary>
    private static readonly Vector2[][] LineRuns =
    {
        new[] { new Vector2(834, 762), new Vector2(965, 761) },
        new[] { new Vector2(1310, 761), new Vector2(1467, 760) },
        new[] { new Vector2(1542, 744), new Vector2(1591, 762) },
    };

    [MenuItem("Fishing Cards/Landing Feedback/Install Landing Winch")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Install outside Play Mode.");
        var root = PrefabUtility.LoadPrefabContents(LandingChallengeSetup.PrefabPath);
        try { Configure(root); PrefabUtility.SaveAsPrefabAsset(root, LandingChallengeSetup.PrefabPath); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
    }

    /// <summary>Removes the lower-row captions, draws the winch behind the attempt lamps and fits the lamps into the bank.</summary>
    public static void Configure(GameObject root)
    {
        var view = root.GetComponent<TackleLandingPresentation>();
        if (view == null) throw new InvalidOperationException("The Landing winch needs the Landing presentation.");
        var lamps = (RectTransform)new SerializedObject(view).FindProperty("lampContent").objectReferenceValue;
        if (lamps == null) throw new InvalidOperationException("The Landing presentation has no attempt lamps.");
        var stage = (RectTransform)lamps.parent;
        if (stage.rect.size != new Vector2(1920, 1080)) throw new InvalidOperationException("The attempt lamps are expected on the 1920x1080 stage.");
        foreach (string caption in RemovedCaptions) { var old = stage.Find(caption); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject); }

        // The winch sits directly under the lamps, so the lamps light up inside the bank.
        var winch = stage.Find(WinchName) as RectTransform;
        if (winch == null) winch = (RectTransform)new GameObject(WinchName, typeof(RectTransform)).transform;
        var motion = winch.GetComponent<LandingWinch>(); if (motion == null) motion = winch.gameObject.AddComponent<LandingWinch>();
        // Moved to the end first, so inserting at the lamps' index always lands it just before them, on every rerun.
        winch.SetParent(stage, false); winch.SetAsLastSibling(); winch.SetSiblingIndex(lamps.GetSiblingIndex());
        winch.anchorMin = Vector2.zero; winch.anchorMax = Vector2.one; winch.pivot = new Vector2(.5f, .5f);
        winch.offsetMin = winch.offsetMax = Vector2.zero; winch.localScale = Vector3.one; winch.localRotation = Quaternion.identity;
        for (int i = winch.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(winch.GetChild(i).gameObject);
        var lines = new LandingWinchLine[LineRuns.Length];
        for (int i = 0; i < LineRuns.Length; i++) lines[i] = Line(winch, "Line " + i, LineRuns[i][0], LineRuns[i][1], RestHang(i));
        var drawn = new System.Collections.Generic.Dictionary<string, Image>();
        foreach (var part in Parts) drawn[part.Key] = Draw(winch, part);

        // The motion: the drum swaps to its spin frames while it turns, the spring stretches from its anchored end, the arm
        // rides the spring and turns about its pivot, and the lines follow. Rest offsets are measured from the layout.
        var data = new SerializedObject(motion);
        data.FindProperty("drum").objectReferenceValue = drawn["spool-drum"];
        data.FindProperty("drumRest").objectReferenceValue = drawn["spool-drum"].sprite;
        var spin = data.FindProperty("drumSpin"); spin.arraySize = SpinFrames;
        for (int i = 0; i < SpinFrames; i++) spin.GetArrayElementAtIndex(i).objectReferenceValue = Import(Folder + "spool-drum-spin-" + i + ".png");
        data.FindProperty("spring").objectReferenceValue = drawn["guide-spring"].rectTransform;
        data.FindProperty("arm").objectReferenceValue = drawn["guide-arm"].rectTransform;
        data.FindProperty("drumLine").objectReferenceValue = lines[0];
        data.FindProperty("bankLine").objectReferenceValue = lines[1];
        data.FindProperty("eyeletLine").objectReferenceValue = lines[2];
        Vector2 pivot = PivotPoint(Array.Find(Parts, p => p.Key == "guide-arm"));
        data.FindProperty("pulleyFromPivot").vector2Value = Up(LineRuns[2][0] - pivot);
        data.FindProperty("bankLineFromPivot").vector2Value = Up(LineRuns[1][1] - pivot);
        data.ApplyModifiedPropertiesWithoutUndo();
        var viewData = new SerializedObject(view); viewData.FindProperty("winch").objectReferenceValue = motion; viewData.ApplyModifiedPropertiesWithoutUndo();

        // The lamps' row spans the bank's four lamp seats; PrepareLamps centres each lamp in its seat.
        lamps.anchorMin = lamps.anchorMax = lamps.pivot = new Vector2(0, 1);
        lamps.anchoredPosition = new Vector2(FirstLampX - LampStep / 2, -(LampY - LampSize / 2));
        lamps.sizeDelta = new Vector2(LampStep * BankLamps, LampSize);
    }

    /// <summary>The supplied pivot point of a part, in stage pixels (y down).</summary>
    private static Vector2 PivotPoint(Part part) => new Vector2(part.Bounds.x + part.Pivot.x * part.Bounds.width, part.Bounds.y + part.Pivot.y * part.Bounds.height);
    /// <summary>A stage-pixel offset (y down) as a UI offset (y up).</summary>
    private static Vector2 Up(Vector2 offset) => new Vector2(offset.x, -offset.y);

    /// <summary>Draws a part at half its art's pixels with its pivot on the supplied pivot point, where it turns or flexes.</summary>
    private static Image Draw(RectTransform parent, Part part)
    {
        var sprite = Import(Folder + part.Key + ".png");
        var rect = (RectTransform)new GameObject(part.Key, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(part.Pivot.x, 1 - part.Pivot.y);
        rect.sizeDelta = sprite.rect.size / 2;
        rect.anchoredPosition = new Vector2(part.Bounds.x + part.Pivot.x * part.Bounds.width, -(part.Bounds.y + part.Pivot.y * part.Bounds.height));
        var image = rect.GetComponent<Image>(); image.sprite = sprite; image.raycastTarget = false;
        return image;
    }

    /// <summary>One run of fishing line between two stage points (y down), at its slight rest hang. The line fills the winch,
    /// so its ends are in the winch's centred space.</summary>
    private static LandingWinchLine Line(RectTransform parent, string name, Vector2 from, Vector2 to, float hang)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(LandingWinchLine)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, .5f); rect.offsetMin = rect.offsetMax = Vector2.zero;
        var line = rect.GetComponent<LandingWinchLine>(); line.color = LineColor; line.raycastTarget = false; line.SetThickness(LineWidth);
        line.Set(Centred(from), Centred(to), hang);
        return line;
    }

    /// <summary>Each run's rest hang, in LineRuns order.</summary>
    private static float RestHang(int run) => run == 0 ? LandingWinch.Rest.SagDrum : run == 1 ? LandingWinch.Rest.SagBank : LandingWinch.Rest.SagEyelet;

    /// <summary>A stage point (y down, from the top-left) in the stage-filling winch's centred space (y up).</summary>
    private static Vector2 Centred(Vector2 stagePoint) => new Vector2(stagePoint.x - 960, 540 - stagePoint.y);

    /// <summary>Imports a winch part smoothly (it is painted, not on a pixel grid), uncompressed and without mipmaps.</summary>
    private static Sprite Import(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Missing " + path + "; run Tools/Art/make_landing_winch_art.py.");
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.spritePixelsPerUnit = 100;
        importer.filterMode = FilterMode.Bilinear; importer.wrapMode = TextureWrapMode.Clamp; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
