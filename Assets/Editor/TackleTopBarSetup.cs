using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Installs the in-run top bar: the phase title plate (biome / phase) and the haul tally (creel medallion and live haul value),
/// supplied art recorded in Docs/UIThemes/TackleApparatusConcept/TopBar/Source.json. Both textures are exactly their 780 x 116 and
/// 345 x 116 placements, so they draw at 1:1 in the same spot on the Navigate map, Discover, Landing and Build, and the live
/// labels are centred in each plate's recess. Updates every prefab in place, and is chained from the phase builders so
/// regeneration keeps it. The older title and haul plaques stay in use elsewhere (Black Market title, buttons, trophy plaque).
/// </summary>
public static class TackleTopBarSetup
{
    public const string TitlePath = TackleDiscoverArtSetup.Root + "Art/Common/phase-title-plate.png";
    public const string HaulPath = TackleDiscoverArtSetup.Root + "Art/Common/haul-tally.png";
    public const string TitleName = "Phase title plate", HaulName = "Haul tally";
    /// <summary>Plate placements on the 1920 x 1080 stage, top-left design coordinates.</summary>
    public static readonly Rect TitleBounds = new Rect(570, 28, 780, 116), HaulBounds = new Rect(1430, 29, 345, 116);
    /// <summary>Label areas inside each plate's dark recess (title recess x 42-737, y 16-99; haul recess x 99-308, y 27-91).</summary>
    public static readonly Rect TitleText = new Rect(626, 60, 668, 51), HaulText = new Rect(1539, 68, 190, 40);
    /// <summary>The Black Market's title plate: the same plate at 1:1, centred on its heading line (it has no haul).</summary>
    public static readonly Rect MarketTitleBounds = new Rect(570, 54, 780, 116), MarketTitleText = new Rect(626, 86, 668, 51);
    public const string MarketHeading = "Heading";
    private const float HaulMinimumSize = 14, TitleMinimumSize = 16;

    /// <summary>Every prefab whose stage carries the in-run top bar.</summary>
    public static readonly string[] Prefabs =
    {
        DescentMapSetup.PrefabPath, LandingChallengeSetup.PrefabPath, RigBuildingSetup.PrefabPath, TackleDiscoverArtSetup.PrefabPath,
        "Assets/UIThemes/TackleApparatus/Prefabs/DiscoverCanvas-Compact.prefab", "Assets/UIThemes/TackleApparatus/Prefabs/DiscoverCanvas-Original.prefab"
    };
    // Names the plates and labels had when each phase builder authored them; the plates are renamed once configured.
    private static readonly string[] TitlePlates = { TitleName, "title-plaque", "build-title", "Title plate" };
    private static readonly string[] HaulPlates = { HaulName, "haul-plaque", "build-haul", "Haul plate" };
    private static readonly string[] TitleLabels = { "BiomePhase", "BiomePhaseLabel", "Title" };
    private static readonly string[] HaulLabels = { "Haul", "HaulLabel" };

    /// <summary>Imports both plates and re-dresses the top bar of every phase prefab.</summary>
    [MenuItem("Fishing Cards/Artwork/Install Top Bar")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Install outside Play Mode.");
        Import();
        foreach (var path in Prefabs)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
            var root = PrefabUtility.LoadPrefabContents(path);
            try { Configure(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(TackleBlackMarketSetup.PrefabPath) != null)
        {
            var market = PrefabUtility.LoadPrefabContents(TackleBlackMarketSetup.PrefabPath);
            try { ConfigureMarket(market); PrefabUtility.SaveAsPrefabAsset(market, TackleBlackMarketSetup.PrefabPath); }
            finally { PrefabUtility.UnloadPrefabContents(market); }
        }
        AssetDatabase.SaveAssets();
    }

    /// <summary>Gives the Black Market's title the phase title plate at 1:1, with its heading centred in the recess.</summary>
    public static void ConfigureMarket(GameObject root)
    {
        Import();
        var stage = root.transform.Find("1920x1080 Stage") ?? throw new InvalidOperationException(root.name + " has no 1920x1080 Stage.");
        var plate = Child<Image>(stage, TitlePlates) ?? throw new InvalidOperationException("The Black Market has no title plate.");
        var heading = Child<RectTransform>(stage, new[] { MarketHeading }) ?? throw new InvalidOperationException("The Black Market has no heading.");
        Plate(plate, TitleName, TitlePath, MarketTitleBounds);
        Label(heading, MarketTitleText, TitleMinimumSize);
    }

    /// <summary>Pixel art at 1:1: point-filtered, uncompressed, no mipmaps, not sliced.</summary>
    public static void Import()
    {
        foreach (var path in new[] { TitlePath, HaulPath })
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter
                ?? throw new InvalidOperationException("Missing " + path + "; copy it from Docs/UIThemes/TackleApparatusConcept/TopBar/.");
            bool changed = importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single
                || importer.filterMode != FilterMode.Point || importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed
                || importer.spriteBorder != Vector4.zero || importer.npotScale != TextureImporterNPOTScale.None || !importer.alphaIsTransparency;
            if (!changed) continue;
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.spritePixelsPerUnit = 100;
            importer.filterMode = FilterMode.Point; importer.wrapMode = TextureWrapMode.Clamp; importer.mipmapEnabled = false; importer.isReadable = false;
            importer.sRGBTexture = true; importer.alphaSource = TextureImporterAlphaSource.FromInput; importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None; importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.spriteBorder = Vector4.zero;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings); importer.SaveAndReimport();
        }
    }

    /// <summary>
    /// Puts both plates and their labels on the root's 1920 x 1080 stage at the shared top-bar geometry. A stage without a top
    /// bar is left alone; a stage with only one half of it is an authoring error.
    /// </summary>
    public static void Configure(GameObject root)
    {
        Import();
        var stage = root.transform.Find("1920x1080 Stage") ?? throw new InvalidOperationException(root.name + " has no 1920x1080 Stage.");
        var titlePlate = Child<Image>(stage, TitlePlates); var haulPlate = Child<Image>(stage, HaulPlates);
        if (titlePlate == null && haulPlate == null) return;
        var titleLabel = Child<RectTransform>(stage, TitleLabels); var haulLabel = Child<RectTransform>(stage, HaulLabels);
        if (titlePlate == null || haulPlate == null || titleLabel == null || haulLabel == null)
            throw new InvalidOperationException(root.name + " has an incomplete top bar.");
        Plate(titlePlate, TitleName, TitlePath, TitleBounds);
        Plate(haulPlate, HaulName, HaulPath, HaulBounds);
        Label(titleLabel, TitleText, TitleMinimumSize);
        Label(haulLabel, HaulText, HaulMinimumSize);
    }

    /// <summary>The first direct stage child with one of the names and the component, if any.</summary>
    private static T Child<T>(Transform stage, string[] names) where T : Component
        => names.Select(n => stage.Find(n)).Where(t => t != null).Select(t => t.GetComponent<T>()).FirstOrDefault(c => c != null);

    /// <summary>Shows the plate's texture at its exact pixel size.</summary>
    private static void Plate(Image image, string name, string path, Rect bounds)
    {
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path) ?? throw new InvalidOperationException("Missing sprite " + path);
        image.name = name; image.type = Image.Type.Simple; image.preserveAspect = false; image.raycastTarget = false; image.color = Color.white;
        Place(image.rectTransform, bounds); EditorUtility.SetDirty(image);
    }

    /// <summary>
    /// Centres a live label in the recess and lets it shrink (never grow) so long values stay inside the plate. Build's labels
    /// are a layout holder whose child text TackleBuildTypography aligns by ink top and centres horizontally; there the holder's
    /// top is set so the font's capitals sit centred in the recess.
    /// </summary>
    private static void Label(RectTransform holder, Rect bounds, float minimum)
    {
        var text = holder.GetComponent<TMP_Text>() ?? holder.GetComponentInChildren<TMP_Text>(true)
            ?? throw new InvalidOperationException(holder.name + " has no text.");
        float size = text.enableAutoSizing ? text.fontSizeMax : text.fontSize;
        text.enableAutoSizing = true; text.fontSizeMax = size; text.fontSize = size; text.fontSizeMin = Mathf.Min(minimum, size);
        text.textWrappingMode = TextWrappingModes.NoWrap; text.overflowMode = TextOverflowModes.Overflow; text.margin = Vector4.zero;
        if (text.transform == holder)
        {
            Place(holder, bounds); text.alignment = TextAlignmentOptions.Center;
        }
        else
        {
            float cap = text.font.faceInfo.capLine / text.font.faceInfo.pointSize * size;
            float top = bounds.y + (bounds.height - cap) * .5f;
            Place(holder, new Rect(bounds.x, Mathf.Round(top), bounds.width, bounds.height));
            var inner = text.rectTransform; inner.sizeDelta = bounds.size; text.alignment = TextAlignmentOptions.Top;
            EditorUtility.SetDirty(inner);
        }
        EditorUtility.SetDirty(holder); EditorUtility.SetDirty(text);
    }

    /// <summary>Top-left design coordinates to anchored UI geometry, as the phase builders author them.</summary>
    private static void Place(RectTransform rect, Rect bounds)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(bounds.x, -bounds.y); rect.sizeDelta = bounds.size;
    }
}
