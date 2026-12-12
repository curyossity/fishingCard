using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Imports the Tackle Apparatus's shared sprites (desk, cabinet, housing, plaques, buttons, rig card faces) and fonts, and builds
/// the shared rig card prefab that the Navigate, Landing and Build canvases list the rig with.
/// </summary>
public static class TackleArtSetup
{
    public const string Root = "Assets/UIThemes/TackleApparatus/";
    public const string RigPrefabPath = Root + "Prefabs/RigCard.prefab";
    private const string Source = "Docs/UIThemes/TackleApparatusConcept/AssetLibrary/";
    private static readonly Color Cream = new Color32(222, 211, 165, 255);
    private static TMP_FontAsset displayFont, bodyFont;
    private static Dictionary<string, Sprite> sprites;
    [Serializable] private sealed class Manifest { public Asset[] assets; }
    [Serializable] private sealed class Asset { public string name, exportPath; public string[] uses; public float[] unityBorderLBRT; public bool alpha; }

    /// <summary>Copies the approved shared exports byte-for-byte, imports exact borders, the fonts and the rig card prefab.</summary>
    public static void BuildAssets()
    {
        EnsureFolder(Root + "Art/Common"); EnsureFolder(Root + "Fonts"); EnsureFolder(Root + "Prefabs");
        Manifest manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(Source + "Manifest.json"));
        sprites = new Dictionary<string, Sprite>();
        foreach (Asset asset in manifest.assets.Where(a => a.exportPath.StartsWith("Exports/Common/", StringComparison.Ordinal)))
        {
            string path = Root + "Art/" + asset.exportPath.Substring("Exports/".Length);
            Copy(Source + asset.exportPath, path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100; importer.spritePivot = new Vector2(.5f, .5f);
            importer.spriteBorder = asset.unityBorderLBRT == null || asset.unityBorderLBRT.Length == 0 ? Vector4.zero
                : new Vector4(asset.unityBorderLBRT[0], asset.unityBorderLBRT[1], asset.unityBorderLBRT[2], asset.unityBorderLBRT[3]);
            importer.filterMode = FilterMode.Point; importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false; importer.isReadable = false; importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput; importer.alphaIsTransparency = asset.alpha;
            importer.npotScale = TextureImporterNPOTScale.None; importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings); importer.SaveAndReimport();
            sprites.Add(asset.name, AssetDatabase.LoadAssetAtPath<Sprite>(path));
        }
        foreach (string file in new[] { "PressStart2P-Regular.ttf", "VT323-Regular.ttf", "pressstart2p-OFL.txt", "vt323-OFL.txt" })
        { Copy(Source + "Fonts/" + file, Root + "Fonts/" + file); AssetDatabase.ImportAsset(Root + "Fonts/" + file); }
        displayFont = Font("PressStart2P-Regular", "PressStart2P");
        bodyFont = Font("VT323-Regular", "VT323");
        CreatureSpriteSetup.Import();
        BuildRigCard();
        Copy(Source + "Manifest.json", Root + "SourceManifest.json");
        AssetDatabase.SaveAssets();
    }

    /// <summary>Authors the shared rig card with supplied face/portrait/clip siblings and independent live labels.</summary>
    private static void BuildRigCard()
    {
        var root = Rect("Tackle Rig Card", null, new Rect(0, 0, 315, 275));
        try
        {
            var view = root.gameObject.AddComponent<TackleRigCardView>();
            var data = new SerializedObject(view);
            Bind(data, "face", Art(root, "rig-card-ivory", new Rect(0, 0, 315, 244), 1.35135135f));
            Bind(data, "catchFace", sprites["rig-card-ivory"]); Bind(data, "baitFace", sprites["rig-card-sage"]);
            var portrait = Art(root, "portrait-sardine", new Rect(30, 68, 255, 105), 0, true);
            portrait.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CreatureSpriteSetup.Destination + "creature_sardine.png");
            CreatureSpriteSetup.CenterPortrait(portrait);
            Bind(data, "portrait", portrait);
            Art(root, "card-clip", new Rect(130, -20, 55, 34), 0, true);
            var name = Text(root, "NameLabel", "", new Rect(52.5f, 25, 210, 32), 21, Cream, false, 12);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            Bind(data, "nameLabel", name);
            Bind(data, "roleLabel", Text(root, "RoleLabel", "", new Rect(44, 198, 158, 30), 19, Cream, true));
            Bind(data, "valueLabel", Text(root, "SaleValueLabel", "", new Rect(212, 197, 58, 32), 22, Cream, false, 10));
            data.ApplyModifiedPropertiesWithoutUndo();
            TackleCardTooltipSetup.ConfigureCard(root.gameObject);
            RigConnectorSetup.Configure(root.gameObject);
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, RigPrefabPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root.gameObject); }
    }

    /// <summary>Creates native sliced frames or aspect-preserved illustrations with independent text and hit regions.</summary>
    private static UnityEngine.UI.Image Art(Transform parent, string name, Rect bounds, float ppu = 0, bool preserve = false)
    {
        var image = Rect(name, parent, bounds).gameObject.AddComponent<UnityEngine.UI.Image>();
        image.sprite = sprites[name]; image.raycastTarget = false; image.preserveAspect = preserve;
        image.type = ppu > 0 ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
        if (ppu > 0) image.pixelsPerUnitMultiplier = ppu;
        return image;
    }

    /// <summary>Creates top-left layout coordinates from the approved 1920x1080 composition.</summary>
    private static RectTransform Rect(string name, Transform parent, Rect bounds)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(bounds.x, -bounds.y); rect.sizeDelta = bounds.size;
        return rect;
    }

    /// <summary>Creates a live licensed-font field; optional fitting protects long authored names without changing safe regions.</summary>
    private static TMP_Text Text(Transform parent, string name, string value, Rect bounds, float size, Color color,
        bool left = false, float minimum = 0, bool body = false)
    {
        var text = Rect(name, parent, bounds).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = body ? bodyFont : displayFont; text.text = value; text.fontSize = size; text.color = color;
        text.alignment = left ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Midline;
        text.textWrappingMode = TextWrappingModes.Normal; text.raycastTarget = false; text.richText = false;
        if (minimum > 0) { text.enableAutoSizing = true; text.fontSizeMin = minimum; text.fontSizeMax = size; }
        return text;
    }

    /// <summary>Embeds a static ASCII atlas with its own material and no dependency on the previous theme.</summary>
    private static TMP_FontAsset Font(string source, string name)
    {
        string path = Root + "Fonts/" + name + ".asset";
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (font != null) return font;
        var input = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/" + source + ".ttf");
        font = TMP_FontAsset.CreateFontAsset(input, 64, 8, GlyphRenderMode.SDF16, 2048, 2048, AtlasPopulationMode.Dynamic, false);
        font.name = name;
        string characters = new string(Enumerable.Range(32, 95).Select(i => (char)i).ToArray());
        if (!font.TryAddCharacters(characters, out string missing)) throw new InvalidOperationException("Missing font glyphs: " + missing);
        font.atlasPopulationMode = AtlasPopulationMode.Static;
        AssetDatabase.CreateAsset(font, path);
        AssetDatabase.AddObjectToAsset(font.material, font);
        foreach (Texture2D texture in font.atlasTextures) AssetDatabase.AddObjectToAsset(texture, font);
        return font;
    }

    /// <summary>Creates asset folders through Unity so every new folder keeps its generated metadata.</summary>
    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/'); EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    /// <summary>Preserves original exported pixels and existing target GUIDs during repeatable imports.</summary>
    private static void Copy(string source, string destination)
    {
        if (!File.Exists(destination) || !File.ReadAllBytes(source).SequenceEqual(File.ReadAllBytes(destination))) File.Copy(source, destination, true);
    }

    /// <summary>Persists an explicit native component or asset reference.</summary>
    private static void Bind(SerializedObject data, string field, UnityEngine.Object value)
    { data.FindProperty(field).objectReferenceValue = value; }
}
