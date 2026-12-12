using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Installs the Tackle Apparatus control console (the bottom bar under the machine) made by Tools/Art/make_control_console.py.
/// The texture is exactly twice the 1310 x 165 Discover/Landing placement, so there it draws at one uniform scale; it is sliced
/// at its two ends (corners, screws, vent) so any other width only lengthens the plain middle panel. Updates every prefab that
/// uses the console in place, and is chained from the Discover, Landing, Navigate and Tag Preparation setups so regeneration keeps it.
/// </summary>
public static class TackleConsoleSetup
{
    public const string ConsolePath = TackleDiscoverArtSetup.Root + "Art/Common/control-console.png";
    /// <summary>Texture size and the end caps kept whole (from make_control_console.py).</summary>
    public const int TextureWidth = 2620, TextureHeight = 330, LeftEnd = 239, RightEnd = 271;
    public static readonly string[] Prefabs =
    {
        LandingChallengeSetup.PrefabPath, DescentMapSetup.PrefabPath, TackleDiscoverArtSetup.PrefabPath, SlotMachineSetup.PreparationPath,
        "Assets/UIThemes/TackleApparatus/Prefabs/DiscoverCanvas-Compact.prefab", "Assets/UIThemes/TackleApparatus/Prefabs/DiscoverCanvas-Original.prefab"
    };

    /// <summary>Imports the console and re-slices every placement of it.</summary>
    [MenuItem("Fishing Cards/Artwork/Install Control Console")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Install outside Play Mode.");
        Import();
        foreach (var path in Prefabs)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
            var root = PrefabUtility.LoadPrefabContents(path);
            try { if (Configure(root) > 0) PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
    }

    /// <summary>Painted art at twice display size: bilinear, uncompressed, no mipmaps, sliced only at its two ends.</summary>
    public static void Import()
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(ConsolePath);
        var border = new Vector4(LeftEnd, 0, RightEnd, 0);
        bool changed = importer.textureType != TextureImporterType.Sprite || importer.filterMode != FilterMode.Bilinear || importer.mipmapEnabled
            || importer.textureCompression != TextureImporterCompression.Uncompressed || importer.spriteBorder != border || importer.maxTextureSize < 4096;
        if (!changed) return;
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Bilinear; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed; importer.spriteBorder = border;
        importer.maxTextureSize = Math.Max(importer.maxTextureSize, 4096);
        importer.SaveAndReimport();
    }

    /// <summary>
    /// Slices every console image under the root so its ends keep the texture's proportions at the placement's height: at the
    /// 1310 x 165 Discover/Landing size that is exactly half scale everywhere. Returns how many images it configured.
    /// </summary>
    public static int Configure(GameObject root)
    {
        Import();
        var console = AssetDatabase.LoadAssetAtPath<Sprite>(ConsolePath);
        if (console == null) throw new InvalidOperationException("Missing " + ConsolePath + "; run Tools/Art/make_control_console.py.");
        int count = 0;
        foreach (var image in root.GetComponentsInChildren<Image>(true))
        {
            if (image.sprite == null || AssetDatabase.GetAssetPath(image.sprite) != ConsolePath) continue;
            image.type = Image.Type.Sliced; image.fillCenter = true; image.preserveAspect = false;
            image.pixelsPerUnitMultiplier = TextureHeight / Mathf.Max(1, image.rectTransform.rect.height);
            EditorUtility.SetDirty(image); count++;
        }
        return count;
    }
}
