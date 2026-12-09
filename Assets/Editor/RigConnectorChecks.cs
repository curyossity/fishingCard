using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Verifies the brass connectors that link consecutive cards in the vertical rig columns.</summary>
public static class RigConnectorChecks
{
    private const float FaceHeight = 244, ColumnViewport = 825, FirstCardTop = 20;
    private static int checks;

    /// <summary>Checks the column geometry and both column card prefabs, and that only the first card hangs from its clip.</summary>
    [MenuItem("Fishing Cards/Validation/Rig Column Connectors")]
    public static int Validate()
    {
        checks = 0;
        var bounds = RigConnectorSetup.ConnectorBounds; float pitch = TackleRigCardView.ColumnPitch;
        // The connector's top-left is relative to its own (lower) card; the card above begins one pitch higher.
        float top = bounds.y, bottom = bounds.y + bounds.height, plate = bounds.height * .156f;
        Check(pitch + top < FaceHeight && pitch + top + plate > FaceHeight - 16, "The connector's upper plate does not rest on the bottom edge of the card above.");
        Check(bottom > 0 && bottom - plate < 16, "The connector's lower plate does not rest on its own card's top edge.");
        Check(FirstCardTop + 2 * pitch + FaceHeight <= ColumnViewport, "Three linked cards no longer fit the rig column.");
        foreach (string path in new[] { TackleDiscoverArtSetup.RigPrefabPath, RigBuildingSetup.CabinetCardPath })
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var data = new SerializedObject(prefab.GetComponent<TackleRigCardView>());
            var clip = (GameObject)data.FindProperty("columnClip").objectReferenceValue;
            var connector = (GameObject)data.FindProperty("columnConnector").objectReferenceValue;
            Check(prefab.transform.Find(RigConnectorSetup.RetiredRope) == null, "The old rope stub still hangs under the card: " + path);
            Check(clip != null && clip.name == RigConnectorSetup.ClipName && clip.transform.parent == prefab.transform, "The column clip is unbound: " + path);
            var image = connector == null ? null : connector.GetComponent<Image>(); var rect = connector == null ? null : (RectTransform)connector.transform;
            Check(image != null && AssetDatabase.GetAssetPath(image.sprite) == RigConnectorSetup.ConnectorPath && !image.raycastTarget && !connector.activeSelf
                && rect.parent == prefab.transform && rect.sizeDelta == bounds.size && rect.anchoredPosition == new Vector2(bounds.x, -bounds.y)
                && rect.GetSiblingIndex() == 1, "The connector is missing, misplaced, intercepting input or showing at rest: " + path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(RigConnectorSetup.ConnectorPath);
            Check(importer.textureCompression == TextureImporterCompression.Uncompressed && !importer.mipmapEnabled
                && image.sprite.rect.size == bounds.size * 2, "The connector art is compressed, mipmapped or not at twice its display size.");
            var instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                var view = instance.GetComponent<TackleRigCardView>(); var instanceData = new SerializedObject(view);
                var liveClip = (GameObject)instanceData.FindProperty("columnClip").objectReferenceValue;
                var liveConnector = (GameObject)instanceData.FindProperty("columnConnector").objectReferenceValue;
                view.SetColumnLink(true);
                Check(liveClip.activeSelf && !liveConnector.activeSelf, "The first card does not hang from its clip alone: " + path);
                view.SetColumnLink(false);
                Check(!liveClip.activeSelf && liveConnector.activeSelf, "A later card does not hang from the connector alone: " + path);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
        return checks;
    }

    private static void Check(bool condition, string message)
    {
        checks++;
        if (!condition) throw new InvalidOperationException(message);
    }
}
