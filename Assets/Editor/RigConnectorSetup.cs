using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Links the cards of the vertical rig columns (Discover and Landing share one card, the Build cabinet has its own) with the
/// supplied brass swivel connector: the first card keeps its hanging clip, every later card draws the connector up to the card
/// above, and the old rope stub under each card is retired. Updates the card prefabs in place and is chained from both card
/// builders so regeneration keeps it. The horizontal Build rail keeps its own clips and ropes.
/// </summary>
public static class RigConnectorSetup
{
    public const string ConnectorPath = TackleDiscoverArtSetup.Root + "Art/Common/rig-connector.png";
    public const string ConnectorName = "Column Connector", ClipName = "card-clip", RetiredRope = "rope-vertical";
    /// <summary>The connector's reference size and its top-left relative to the card's top-left: its lower plate rests on this
    /// card's top edge and its upper plate on the bottom edge of the card one <see cref="TackleRigCardView.ColumnPitch"/> above.</summary>
    public static readonly Rect ConnectorBounds = new Rect(147.5f, -48.8f, 20, 62);

    /// <summary>Updates both column card prefabs outside Play Mode.</summary>
    [MenuItem("Fishing Cards/Artwork/Install Rig Column Connectors")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Install outside Play Mode.");
        foreach (string path in new[] { TackleDiscoverArtSetup.RigPrefabPath, RigBuildingSetup.CabinetCardPath })
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try { Configure(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
    }

    /// <summary>Adds the connector and binds the clip on one column card root; idempotent.</summary>
    public static void Configure(GameObject card)
    {
        var view = card.GetComponent<TackleRigCardView>() ?? throw new InvalidOperationException("Not a rig card: " + card.name);
        var rope = card.transform.Find(RetiredRope);
        if (rope != null) UnityEngine.Object.DestroyImmediate(rope.gameObject);
        var clip = card.transform.Find(ClipName) ?? throw new InvalidOperationException("Rig card has no clip: " + card.name);
        var rect = card.transform.Find(ConnectorName) as RectTransform
            ?? new GameObject(ConnectorName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
        rect.SetParent(card.transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(ConnectorBounds.x, -ConnectorBounds.y); rect.sizeDelta = ConnectorBounds.size;
        rect.localScale = Vector3.one; rect.localRotation = Quaternion.identity;
        // Directly above the face, so the connector covers both card edges and the labels still draw over it.
        rect.SetSiblingIndex(1);
        var image = rect.GetComponent<Image>();
        image.sprite = ImportConnector(); image.raycastTarget = false; image.preserveAspect = false; image.type = Image.Type.Simple;
        rect.gameObject.SetActive(false);
        var data = new SerializedObject(view);
        data.FindProperty("columnClip").objectReferenceValue = clip.gameObject;
        data.FindProperty("columnConnector").objectReferenceValue = rect.gameObject;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Imports the pre-resampled painted connector (twice its display size) with bilinear filtering, uncompressed.</summary>
    public static Sprite ImportConnector()
    {
        AssetDatabase.ImportAsset(ConnectorPath, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(ConnectorPath)
            ?? throw new InvalidOperationException("Generate the connector first (Tools/Art/make_rig_connector.py): " + ConnectorPath);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100; importer.spritePivot = new Vector2(.5f, .5f); importer.spriteBorder = Vector4.zero;
        importer.filterMode = FilterMode.Bilinear; importer.wrapMode = TextureWrapMode.Clamp; importer.mipmapEnabled = false;
        importer.isReadable = false; importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(ConnectorPath);
    }
}
