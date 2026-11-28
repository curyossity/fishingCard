using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Authors the precision timing track on the Landing prefab: the stepped gradient zone, the narrow strike needle (replacing the
/// fish marker and the separate Good/Perfect layers) and the critical-hit marker. Idempotent; chained from the score-rush setup
/// so a full Landing regeneration keeps it.
/// </summary>
public static class LandingTrackSetup
{
    public const string Folder = TackleDiscoverArtSetup.Root + "Art/Landing/Indicators/";
    public const string NeedlePath = Folder + "strike-needle.png", BurstPath = Folder + "critical-burst.png";
    public const string ZoneName = "Strike Zone", NeedleName = "Strike Needle", MarkerName = "Critical Marker";
    /// <summary>The crit burst is drawn at 2x its 2x-scaled art (its native pixels read as 4 reference pixels), so it marks the hit without hiding the zone.</summary>
    public const float BurstScale = 2;
    private static readonly string[] Retired = { "landing-zone", "perfect-band", "generic-fish", "Fish Indicator" };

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

    /// <summary>Replaces the retired track markers and binds the needle, zone and critical marker to their owners.</summary>
    public static void Configure(GameObject root)
    {
        var presentation = root.GetComponent<TackleLandingPresentation>();
        var rush = root.GetComponent<LandingScoreRush>();
        if (presentation == null) return;
        var data = new SerializedObject(presentation);
        var track = (RectTransform)data.FindProperty("track").objectReferenceValue;
        if (track == null) throw new InvalidOperationException("Landing presentation has no timing track.");
        var needleSprite = ImportSprite(NeedlePath); var burstSprite = ImportSprite(BurstPath);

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
        // Above the strike water (always first) and below the needle.
        zone.SetSiblingIndex(Mathf.Clamp(slot < 0 ? 1 : slot, 0, track.childCount - 1));

        var needleRect = track.Find(NeedleName) as RectTransform ?? new GameObject(NeedleName, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        needleRect.SetParent(track, false); Center(needleRect, needleSprite.rect.size);
        var needle = needleRect.GetComponent<Image>(); needle.sprite = needleSprite; needle.raycastTarget = false; needle.preserveAspect = false;
        needleRect.SetSiblingIndex(zone.GetSiblingIndex() + 1);

        Bind(data, "zone", zone); Bind(data, "needle", needleRect); Bind(data, "needleMarker", needle);
        data.ApplyModifiedPropertiesWithoutUndo();

        if (rush == null) return;
        var stage = track.parent;
        var markerRect = stage.Find(MarkerName) as RectTransform ?? new GameObject(MarkerName, typeof(RectTransform), typeof(CanvasGroup), typeof(LandingCriticalMarker)).GetComponent<RectTransform>();
        markerRect.SetParent(stage, false);
        markerRect.anchorMin = markerRect.anchorMax = track.anchorMin; markerRect.pivot = new Vector2(.5f, .5f);
        markerRect.sizeDelta = burstSprite.rect.size * BurstScale;
        markerRect.SetSiblingIndex(track.GetSiblingIndex() + 1);
        var group = markerRect.GetComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false; group.alpha = 0;

        var burstRect = markerRect.Find("Burst") as RectTransform ?? new GameObject("Burst", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        burstRect.SetParent(markerRect, false); Center(burstRect, burstSprite.rect.size * BurstScale);
        var burst = burstRect.GetComponent<Image>(); burst.sprite = burstSprite; burst.raycastTarget = false;

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TackleDiscoverArtSetup.Root + "Fonts/PressStart2P.asset");
        var labelRect = markerRect.Find("Label") as RectTransform ?? new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<RectTransform>();
        labelRect.SetParent(markerRect, false); Center(labelRect, new Vector2(320, 40));
        labelRect.anchoredPosition = new Vector2(0, burstSprite.rect.height * BurstScale * .5f + 14);
        var label = labelRect.GetComponent<TextMeshProUGUI>();
        label.font = font; label.text = "CRITICAL"; label.fontSize = 26; label.alignment = TextAlignmentOptions.Center;
        label.color = LandingDamageNumbers.SlamColor; label.raycastTarget = false; label.textWrappingMode = TextWrappingModes.NoWrap;
        var outline = AssetDatabase.LoadAssetAtPath<Material>(LandingDamageNumbersSetup.OutlinePath);
        if (outline != null) label.fontSharedMaterial = outline;

        var marker = new SerializedObject(markerRect.GetComponent<LandingCriticalMarker>());
        Bind(marker, "track", track); Bind(marker, "root", markerRect); Bind(marker, "burst", burst); Bind(marker, "label", label); Bind(marker, "group", group);
        marker.ApplyModifiedPropertiesWithoutUndo();
        markerRect.gameObject.SetActive(false);
        var rushData = new SerializedObject(rush); Bind(rushData, "criticalMarker", markerRect.GetComponent<LandingCriticalMarker>()); rushData.ApplyModifiedPropertiesWithoutUndo();
    }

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
