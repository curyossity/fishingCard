using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Edit-mode checks for the in-run top bar (TackleTopBarSetup): both plates imported as 1:1 pixel art, and every phase prefab
/// showing them at the shared geometry with its live labels inside the plates' recesses, and the Black Market's title plate.
/// </summary>
public static class TackleTopBarChecks
{
    /// <summary>Validates the import and every prefab's top bar; returns the assertion count.</summary>
    [MenuItem("Fishing Cards/Validation/Top Bar")]
    public static int Validate()
    {
        int checks = 0;
        Action<bool, string> check = (ok, message) => { if (!ok) throw new InvalidOperationException(message); checks++; };
        foreach (var (path, width) in new[] { (TackleTopBarSetup.TitlePath, 780), (TackleTopBarSetup.HaulPath, 345) })
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            check(importer != null && sprite != null && sprite.texture.width == width && sprite.texture.height == 116, path + " is missing or resized.");
            check(importer.filterMode == FilterMode.Point && !importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed
                && importer.spriteBorder == Vector4.zero, path + " is not imported as 1:1 pixel art.");
        }
        foreach (var path in TackleTopBarSetup.Prefabs)
        {
            var stage = AssetDatabase.LoadAssetAtPath<GameObject>(path)?.transform.Find("1920x1080 Stage");
            check(stage != null, path + " has no stage.");
            Plate(stage, TackleTopBarSetup.TitleName, TackleTopBarSetup.TitlePath, TackleTopBarSetup.TitleBounds, path, check);
            Plate(stage, TackleTopBarSetup.HaulName, TackleTopBarSetup.HaulPath, TackleTopBarSetup.HaulBounds, path, check);
            var texts = stage.GetComponentsInChildren<TMP_Text>(true);
            check(texts.Any(t => Inside(t, TackleTopBarSetup.TitleText)), path + " has no phase label in the title recess.");
            check(texts.Any(t => Inside(t, TackleTopBarSetup.HaulText)), path + " has no haul label in the tally recess.");
        }
        var market = AssetDatabase.LoadAssetAtPath<GameObject>(TackleBlackMarketSetup.PrefabPath)?.transform.Find("1920x1080 Stage");
        check(market != null, "The Black Market prefab has no stage.");
        Plate(market, TackleTopBarSetup.TitleName, TackleTopBarSetup.TitlePath, TackleTopBarSetup.MarketTitleBounds, TackleBlackMarketSetup.PrefabPath, check);
        check(market.GetComponentsInChildren<TMP_Text>(true).Any(t => t.name == TackleTopBarSetup.MarketHeading && Inside(t, TackleTopBarSetup.MarketTitleText)),
            "The Black Market heading is not in the title recess.");
        Debug.Log("Top bar checks passed: " + checks);
        return checks;
    }

    /// <summary>The plate exists once, shows its texture unsliced and sits exactly at its placement.</summary>
    private static void Plate(Transform stage, string name, string sprite, Rect bounds, string path, Action<bool, string> check)
    {
        var plates = stage.Cast<Transform>().Where(t => t.name == name).ToArray();
        check(plates.Length == 1, path + " should have exactly one " + name + ".");
        var image = plates[0].GetComponent<Image>(); var rect = (RectTransform)plates[0];
        check(image != null && AssetDatabase.GetAssetPath(image.sprite) == sprite && image.type == Image.Type.Simple, path + ": " + name + " shows the wrong art.");
        check(rect.anchoredPosition == new Vector2(bounds.x, -bounds.y) && rect.sizeDelta == bounds.size, path + ": " + name + " is not at the shared placement.");
    }

    /// <summary>Whether a label's layout rectangle (holder or text) starts at the recess's left edge on the stage.</summary>
    private static bool Inside(TMP_Text text, Rect recess)
    {
        var rect = text.rectTransform.parent is RectTransform holder && holder.name != "1920x1080 Stage" ? holder : text.rectTransform;
        float x = rect.anchoredPosition.x, top = -rect.anchoredPosition.y;
        return Mathf.Approximately(x, recess.x) && Mathf.Approximately(rect.sizeDelta.x, recess.width)
            && top >= recess.y - 1 && top + 1 <= recess.y + recess.height;
    }
}
