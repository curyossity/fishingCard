using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Authors the precision timing track on the Landing prefab: the underwater window bar over the machine's painted trough, the
/// sunbeam zone, the moving fish (drawn at its scoring width) and the critical-hit marker. Retires the needle and the old
/// Good/Perfect layers. Idempotent; chained from the score-rush setup so a full Landing regeneration keeps it.
/// </summary>
public static class LandingTrackSetup
{
    public const string Folder = TackleDiscoverArtSetup.Root + "Art/Landing/Indicators/";
    public const string FishPath = Folder + "generic-fish.png", WindowPath = Folder + "track-window.png", WaterPath = Folder + "track-water.png", FloatPath = Folder + "critical-float.png";
    public const string FishSource = "Docs/UIThemes/TackleApparatusConcept/LandingIndicator/generic-fish.png";
    public const string ZoneName = "Strike Zone", FishName = "Fish Indicator", MarkerName = "Critical Marker", WindowName = "Track Window", BubblesName = "Tank Bubbles";
    public const string BubblesPath = Folder + "tank-bubbles.png";
    /// <summary>The window's top-left relative to the Track Interior's top-left, in reference pixels (it overhangs the opening by its frame).</summary>
    public static readonly Vector2 WindowOffset = new Vector2(-16, 14);
    /// <summary>The window art's native pixels are two reference pixels, so its sprite is drawn at its exported size.</summary>
    public static readonly Vector2 WindowSize = new Vector2(994, 120);
    /// <summary>The critical float's native pixels are two reference pixels, the timing window's scale (Tools/Art/make_critical_float.py).</summary>
    public const float FloatScale = 2;
    /// <summary>The water line the float rests on and its ripples spread from, below the track's centre; how deep the float's
    /// tip rests under it; and the CRITICAL label's height above the line.</summary>
    public const float Waterline = -18, FloatRestDepth = 6, LabelHeight = 94;
    /// <summary>Pale foam for the ripple rings, matching the strike water's surface.</summary>
    public static readonly Color RippleColor = new Color32(214, 244, 236, 235);
    private static readonly string[] Retired = { "landing-zone", "perfect-band", "generic-fish", "Strike Needle" };

    /// <summary>Updates the existing Landing prefab in place.</summary>
    [MenuItem("Fishing Cards/Landing Feedback/Install Precision Track")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Install outside Play Mode.");
        var root = PrefabUtility.LoadPrefabContents(LandingChallengeSetup.PrefabPath);
        try { Configure(root); PrefabUtility.SaveAsPrefabAsset(root, LandingChallengeSetup.PrefabPath); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
    }

    /// <summary>Replaces the retired track markers and binds the window, zone, fish and critical marker to their owners.</summary>
    public static void Configure(GameObject root)
    {
        var presentation = root.GetComponent<TackleLandingPresentation>();
        var rush = root.GetComponent<LandingScoreRush>();
        if (presentation == null) return;
        var data = new SerializedObject(presentation);
        var track = (RectTransform)data.FindProperty("track").objectReferenceValue;
        if (track == null) throw new InvalidOperationException("Landing presentation has no timing track.");
        CopyFish();
        var fishSprite = ImportSprite(FishPath); var floatSprite = ImportSprite(FloatPath); var windowSprite = ImportSprite(WindowPath);

        int slot = -1;
        foreach (string name in Retired)
        {
            var old = track.Find(name);
            if (old == null) continue;
            if (slot < 0) slot = old.GetSiblingIndex();
            UnityEngine.Object.DestroyImmediate(old.gameObject);
        }

        var zone = track.Find(ZoneName) as RectTransform ?? new GameObject(ZoneName, typeof(RectTransform), typeof(CanvasRenderer), typeof(LandingZoneGraphic)).GetComponent<RectTransform>();
        zone.SetParent(track, false); Center(zone, new Vector2(120, track.rect.height));
        zone.GetComponent<LandingZoneGraphic>().raycastTarget = false;
        // Above the strike water (always first) and below the fish.
        zone.SetSiblingIndex(Mathf.Clamp(slot < 0 ? 1 : slot, 0, track.childCount - 1));

        var fishRect = track.Find(FishName) as RectTransform ?? new GameObject(FishName, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        fishRect.SetParent(track, false); Center(fishRect, fishSprite.rect.size * 2);
        var fish = fishRect.GetComponent<Image>(); fish.sprite = fishSprite; fish.raycastTarget = false; fish.preserveAspect = false;
        fishRect.SetSiblingIndex(zone.GetSiblingIndex() + 1);

        Bind(data, "zone", zone); Bind(data, "fish", fishRect); Bind(data, "fishMarker", fish);
        data.ApplyModifiedPropertiesWithoutUndo();

        // The window replaces the machine art's painted trough: drawn on the stage directly beneath the track, its opening on the track.
        var stageParent = track.parent;
        var windowRect = stageParent.Find(WindowName) as RectTransform ?? new GameObject(WindowName, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        windowRect.SetParent(stageParent, false);
        windowRect.anchorMin = track.anchorMin; windowRect.anchorMax = track.anchorMax; windowRect.pivot = new Vector2(0, 1);
        windowRect.localScale = Vector3.one; windowRect.localRotation = Quaternion.identity; windowRect.sizeDelta = WindowSize;
        windowRect.anchoredPosition = TopLeft(track) + WindowOffset;
        var window = windowRect.GetComponent<Image>(); window.sprite = windowSprite; window.raycastTarget = false; window.preserveAspect = false; window.type = Image.Type.Simple;
        // Moving an existing window that already sits below the track shifts the track down one; place it again in that case.
        windowRect.SetSiblingIndex(track.GetSiblingIndex());
        if (windowRect.GetSiblingIndex() > track.GetSiblingIndex()) windowRect.SetSiblingIndex(track.GetSiblingIndex());

        if (rush == null) return;
        var stage = track.parent;
        var markerRect = stage.Find(MarkerName) as RectTransform ?? new GameObject(MarkerName, typeof(RectTransform), typeof(CanvasGroup), typeof(LandingCriticalMarker)).GetComponent<RectTransform>();
        markerRect.SetParent(stage, false);
        markerRect.anchorMin = markerRect.anchorMax = track.anchorMin; markerRect.pivot = new Vector2(.5f, .5f);
        markerRect.sizeDelta = new Vector2(LandingCriticalMarker.RippleRadius * 2 + 8, 2 * LabelHeight);
        markerRect.localScale = Vector3.one; markerRect.localRotation = Quaternion.identity;
        markerRect.SetSiblingIndex(track.GetSiblingIndex() + 1);
        var group = markerRect.GetComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false; group.alpha = 0;

        var retiredBurst = markerRect.Find("Burst");
        if (retiredBurst != null) UnityEngine.Object.DestroyImmediate(retiredBurst.gameObject);
        // Far ripple halves, then the float clipped at the water line (so it disappears as it is pulled under), then the near
        // ripple halves in front of it, then the label.
        var far = Ripples(markerRect, "Far Ripples", LandingRippleGraphic.Half.Far, 0);
        var clip = markerRect.Find("Float Clip") as RectTransform ?? new GameObject("Float Clip", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
        clip.SetParent(markerRect, false); clip.SetSiblingIndex(1);
        clip.anchorMin = clip.anchorMax = new Vector2(.5f, .5f); clip.pivot = new Vector2(.5f, 0);
        clip.anchoredPosition = new Vector2(0, Waterline); clip.sizeDelta = new Vector2(markerRect.sizeDelta.x, LabelHeight * 2);
        clip.localScale = Vector3.one; clip.localRotation = Quaternion.identity;
        var floatRect = clip.Find("Float") as RectTransform ?? new GameObject("Float", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        floatRect.SetParent(clip, false);
        floatRect.anchorMin = floatRect.anchorMax = new Vector2(.5f, 0); floatRect.pivot = new Vector2(.5f, 0);
        floatRect.sizeDelta = floatSprite.rect.size * FloatScale; floatRect.anchoredPosition = new Vector2(0, -FloatRestDepth);
        floatRect.localScale = Vector3.one; floatRect.localRotation = Quaternion.identity;
        var floatImage = floatRect.GetComponent<Image>(); floatImage.sprite = floatSprite; floatImage.raycastTarget = false; floatImage.preserveAspect = false;
        var near = Ripples(markerRect, "Near Ripples", LandingRippleGraphic.Half.Near, 2);

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TackleDiscoverArtSetup.Root + "Fonts/PressStart2P.asset");
        var labelRect = markerRect.Find("Label") as RectTransform ?? new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<RectTransform>();
        labelRect.SetParent(markerRect, false); Center(labelRect, new Vector2(320, 40));
        labelRect.anchoredPosition = new Vector2(0, Waterline + LabelHeight); labelRect.SetSiblingIndex(3);
        var label = labelRect.GetComponent<TextMeshProUGUI>();
        label.font = font; label.text = "CRITICAL"; label.fontSize = 26; label.alignment = TextAlignmentOptions.Center;
        label.color = LandingDamageNumbers.SlamColor; label.raycastTarget = false; label.textWrappingMode = TextWrappingModes.NoWrap;
        var outline = AssetDatabase.LoadAssetAtPath<Material>(LandingDamageNumbersSetup.OutlinePath);
        if (outline != null) label.fontSharedMaterial = outline;

        var marker = new SerializedObject(markerRect.GetComponent<LandingCriticalMarker>());
        Bind(marker, "track", track); Bind(marker, "root", markerRect); Bind(marker, "floatImage", floatRect);
        Bind(marker, "farRipples", far); Bind(marker, "nearRipples", near); Bind(marker, "label", label); Bind(marker, "group", group);
        marker.FindProperty("floatRest").vector2Value = floatRect.anchoredPosition;
        marker.ApplyModifiedPropertiesWithoutUndo();
        markerRect.gameObject.SetActive(false);
        var rushData = new SerializedObject(rush); Bind(rushData, "criticalMarker", markerRect.GetComponent<LandingCriticalMarker>());

        // Bubbles rising out of a full tank: one mesh over the whole stage, above the combat cards and below the banners and
        // floating damage numbers.
        var bubbleTexture = ImportSprite(BubblesPath).texture;
        var bubbleRect = stage.Find(BubblesName) as RectTransform ?? new GameObject(BubblesName, typeof(RectTransform), typeof(CanvasRenderer), typeof(LandingTankBubbles)).GetComponent<RectTransform>();
        bubbleRect.SetParent(stage, false);
        bubbleRect.anchorMin = Vector2.zero; bubbleRect.anchorMax = Vector2.one; bubbleRect.pivot = new Vector2(.5f, .5f);
        bubbleRect.offsetMin = bubbleRect.offsetMax = Vector2.zero; bubbleRect.localScale = Vector3.one; bubbleRect.localRotation = Quaternion.identity;
        var above = BubbleCeiling(stage);
        bubbleRect.SetSiblingIndex(above == null ? stage.childCount - 1 : above.GetSiblingIndex());
        if (above != null && bubbleRect.GetSiblingIndex() > above.GetSiblingIndex()) bubbleRect.SetSiblingIndex(above.GetSiblingIndex());
        var bubbles = bubbleRect.GetComponent<LandingTankBubbles>(); bubbles.raycastTarget = false;
        var bubbleData = new SerializedObject(bubbles);
        Bind(bubbleData, "tank", track); Bind(bubbleData, "bubbleTexture", bubbleTexture); bubbleData.FindProperty("cells").intValue = 3;
        bubbleData.ApplyModifiedPropertiesWithoutUndo();
        Bind(rushData, "bubbles", bubbles);
        rushData.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>One half-ring ripple layer centred on the water line, drawn in pale foam and never intercepting input.</summary>
    private static LandingRippleGraphic Ripples(RectTransform marker, string name, LandingRippleGraphic.Half half, int sibling)
    {
        var rect = marker.Find(name) as RectTransform ?? new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(LandingRippleGraphic)).GetComponent<RectTransform>();
        rect.SetParent(marker, false); rect.SetSiblingIndex(sibling);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(0, Waterline); rect.sizeDelta = new Vector2(LandingCriticalMarker.RippleRadius * 2 + 8, 48);
        rect.localScale = Vector3.one; rect.localRotation = Quaternion.identity;
        var ripples = rect.GetComponent<LandingRippleGraphic>();
        ripples.Layer = half; ripples.color = RippleColor; ripples.raycastTarget = false;
        new SerializedObject(ripples).ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(ripples);
        return ripples;
    }

    /// <summary>The first stage layer the bubbles must stay beneath: the rarity banner, else the floating damage numbers.</summary>
    public static Transform BubbleCeiling(Transform stage)
    {
        foreach (string name in new[] { "Rarity banner", "Haul payout", "Outcome banner", "Damage numbers" })
        {
            var layer = stage.Find(name);
            if (layer != null) return layer;
        }
        return null;
    }

    /// <summary>Copies the original generic fish marker from its documented source when the project copy is missing or differs.</summary>
    private static void CopyFish()
    {
        if (!System.IO.File.Exists(FishSource)) throw new InvalidOperationException("Missing fish source " + FishSource);
        byte[] source = System.IO.File.ReadAllBytes(FishSource);
        if (!System.IO.File.Exists(FishPath) || !System.Linq.Enumerable.SequenceEqual(System.IO.File.ReadAllBytes(FishPath), source))
            System.IO.File.WriteAllBytes(FishPath, source);
    }

    /// <summary>The anchored position of a rectangle's top-left corner, whatever its pivot.</summary>
    public static Vector2 TopLeft(RectTransform rect) => rect.anchoredPosition + new Vector2(-rect.pivot.x * rect.sizeDelta.x, (1 - rect.pivot.y) * rect.sizeDelta.y);

    /// <summary>Imports generated pixel art as an uncompressed point-filtered sprite at its exported size.</summary>
    public static Sprite ImportSprite(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null) throw new InvalidOperationException("Generate the track art first (Tools/Art/make_landing_track_art.py): " + path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100; importer.spritePivot = new Vector2(.5f, .5f); importer.spriteBorder = Vector4.zero;
        importer.filterMode = FilterMode.Point; importer.wrapMode = TextureWrapMode.Clamp; importer.mipmapEnabled = false; importer.isReadable = false;
        importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None; importer.textureCompression = TextureImporterCompression.Uncompressed;
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings); importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>Centers a child on its parent with a fixed size.</summary>
    private static void Center(RectTransform rect, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = Vector2.zero; rect.sizeDelta = size;
        rect.localScale = Vector3.one; rect.localRotation = Quaternion.identity;
    }

    private static void Bind(SerializedObject data, string field, UnityEngine.Object value)
    {
        var property = data.FindProperty(field) ?? throw new InvalidOperationException("Missing field " + field + " on " + data.targetObject.GetType().Name);
        property.objectReferenceValue = value;
    }
}
