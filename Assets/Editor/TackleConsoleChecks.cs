using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Edit-mode checks for the control console: its texture, import and every placement's slicing.</summary>
public static class TackleConsoleChecks
{
    private static int checks;

    /// <summary>
    /// The console is twice the 1310 x 165 Discover/Landing placement, sliced only at its ends, and every placement keeps those
    /// ends at the texture's proportions, so Discover and Landing draw it at one uniform half scale with nothing stretched.
    /// </summary>
    [MenuItem("Fishing Cards/Validation/Control Console")]
    public static int Validate()
    {
        checks = 0;
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(TackleConsoleSetup.ConsolePath);
        Check(sprite != null && sprite.texture.width == TackleConsoleSetup.TextureWidth && sprite.texture.height == TackleConsoleSetup.TextureHeight,
            "The console texture is missing or not 2620 x 330.");
        var importer = (TextureImporter)AssetImporter.GetAtPath(TackleConsoleSetup.ConsolePath);
        Check(importer.filterMode == FilterMode.Bilinear && !importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed
            && importer.spriteBorder == new Vector4(TackleConsoleSetup.LeftEnd, 0, TackleConsoleSetup.RightEnd, 0), "Console import settings are wrong.");
        int uniform = 0;
        foreach (var path in TackleConsoleSetup.Prefabs)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;
            foreach (var image in prefab.GetComponentsInChildren<Image>(true))
            {
                if (image.sprite != sprite) continue;
                float height = image.rectTransform.rect.height;
                Check(image.type == Image.Type.Sliced && Mathf.Abs(image.pixelsPerUnitMultiplier - TackleConsoleSetup.TextureHeight / height) < .001f,
                    "A console placement stretches its ends: " + path + "/" + image.name);
                if (image.rectTransform.rect.size == new Vector2(1310, 165)) { Check(image.pixelsPerUnitMultiplier == 2, "Discover/Landing console is not drawn at half scale."); uniform++; }
            }
        }
        Check(uniform >= 2, "Discover and Landing no longer both place the console at 1310 x 165.");
        Debug.Log("Control console checks passed: " + checks);
        return checks;
    }

    private static void Check(bool condition, string message)
    {
        checks++;
        if (!condition) throw new InvalidOperationException(message);
    }
}
