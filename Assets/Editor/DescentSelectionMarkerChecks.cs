using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Verifies the chosen Navigate node's marker on disposable objects: the brackets snap in with an overshoot and then breathe, the
/// glow and brackets sit just behind and just in front of the chosen node, the stone bobs and returns to rest when the choice
/// moves or the marker hides, the chosen link gets a copy of the drifting-light material and loses it again, and under reduced
/// motion everything rests. Restores the player's reduced-motion setting.
/// </summary>
public static class DescentSelectionMarkerChecks
{
    private const string Output = "Docs/Validation/BranchingDescent/";
    private const string MotionKey = "Deepwater.Landing.ReducedMotion";
    private static int checks;

    /// <summary>Runs the marker checks and writes the result.</summary>
    [MenuItem("Fishing Cards/Validation/Branching Descent (Selection Marker)")]
    public static void RunFromMenu() { Debug.Log("Selection marker checks passed: " + ValidateBehaviour() + " assertions."); }

    /// <summary>Returns the assertion count; throws on the first failed rule.</summary>
    public static int ValidateBehaviour()
    {
        checks = 0;
        bool hadMotion = PlayerPrefs.HasKey(MotionKey); int motion = PlayerPrefs.GetInt(MotionKey, 0);
        var root = new GameObject("Selection marker verification", typeof(RectTransform));
        try
        {
            PlayerPrefs.SetInt(MotionKey, 0);
            var layer = (RectTransform)root.transform;
            RectTransform a = Node(layer, "Node A", new Vector2(100, -200)), b = Node(layer, "Node B", new Vector2(300, -260));
            var glow = new GameObject("Glow", typeof(RectTransform), typeof(Image)).GetComponent<Image>(); glow.transform.SetParent(layer, false);
            var brackets = new GameObject("Brackets", typeof(RectTransform), typeof(Image)).GetComponent<Image>(); brackets.transform.SetParent(layer, false);
            var route = new GameObject("Route", typeof(RectTransform), typeof(Image)).GetComponent<Image>(); route.transform.SetParent(root.transform, false);
            route.rectTransform.sizeDelta = new Vector2(120, 300);
            var marker = brackets.gameObject.AddComponent<DescentNodeSelectionMarker>();
            var flowAsset = AssetDatabase.LoadAssetAtPath<Material>(DescentMapSetup.RouteFlowMaterialPath);
            var data = new SerializedObject(marker);
            data.FindProperty("brackets").objectReferenceValue = brackets; data.FindProperty("glow").objectReferenceValue = glow;
            data.FindProperty("routeFlow").objectReferenceValue = flowAsset; data.ApplyModifiedPropertiesWithoutUndo();
            float snap = data.FindProperty("snapSeconds").floatValue, breatheSeconds = data.FindProperty("breatheSeconds").floatValue;
            float distance = data.FindProperty("snapDistance").floatValue, breathe = data.FindProperty("breathe").floatValue;
            float frame = data.FindProperty("frameSize").floatValue, bob = data.FindProperty("bobHeight").floatValue, bobSeconds = data.FindProperty("bobSeconds").floatValue;
            Check(flowAsset != null && flowAsset.shader.name == "Deepwater/UI Route Flow", "The drifting-light material is missing.");

            var stoneA = (RectTransform)a.Find("Icon");
            marker.Show(a, stoneA, route, new Vector2(60, 300), new Vector2(60, 0));
            Check(marker.Target == a && brackets.enabled && glow.enabled, "The marker did not frame the chosen node.");
            Check(glow.transform.GetSiblingIndex() == a.GetSiblingIndex() - 1 && brackets.transform.GetSiblingIndex() == a.GetSiblingIndex() + 1,
                "The glow is not just behind the chosen node, or the brackets not just in front of it.");
            marker.Evaluate(0);
            Check(Near(marker.BracketOffset, distance) && Near(brackets.rectTransform.sizeDelta.x, frame + 2 * distance)
                && brackets.rectTransform.anchoredPosition == a.anchoredPosition && glow.rectTransform.anchoredPosition == a.anchoredPosition,
                "The brackets do not start out wide, centred on the node.");
            marker.Evaluate(snap * .6f);
            Check(marker.BracketOffset < 0, "The brackets do not overshoot as they snap in.");
            marker.Evaluate(snap);
            Check(Near(marker.BracketOffset, 0) && Near(brackets.rectTransform.sizeDelta.x, frame), "The brackets do not settle on their frame.");
            marker.Evaluate(snap + breatheSeconds / 2);
            Check(Near(marker.BracketOffset, breathe), "The brackets do not breathe out.");
            marker.Evaluate(bobSeconds / 4);
            Check(Near(marker.StoneLift, bob), "The chosen stone does not bob.");
            Check(marker.RouteFlowing && route.material != flowAsset && route.material.shader == flowAsset.shader
                && route.material.GetVector("_To") == new Vector4(60, 0, 0, 0) && route.material.GetVector("_Size") == new Vector4(120, 300, 0, 0),
                "The chosen link does not drift toward the node on its own copy of the material.");

            var stoneB = (RectTransform)b.Find("Icon");
            marker.Show(b, stoneB, null, default, default);
            Check(marker.Target == b && stoneA.anchoredPosition == Vector2.zero && route.material == route.defaultMaterial && !marker.RouteFlowing,
                "Moving the choice left the old stone lifted or the old link drifting.");
            Check(glow.transform.GetSiblingIndex() == b.GetSiblingIndex() - 1 && brackets.transform.GetSiblingIndex() == b.GetSiblingIndex() + 1,
                "Moving the choice left the glow or brackets on the wrong side of the new node.");
            marker.Evaluate(bobSeconds / 4);
            marker.Hide();
            Check(marker.Target == null && !brackets.enabled && !glow.enabled && stoneB.anchoredPosition == Vector2.zero, "Hiding did not restore the stone and hide the marker.");

            PlayerPrefs.SetInt(MotionKey, 1);
            marker.Show(a, stoneA, route, new Vector2(60, 300), new Vector2(60, 0));
            marker.Evaluate(.05f);
            Check(Near(marker.BracketOffset, 0) && Near(marker.StoneLift, 0) && !marker.RouteFlowing && brackets.enabled && glow.enabled,
                "Under reduced motion the marker moves or the link drifts.");
            marker.Hide();
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            if (hadMotion) PlayerPrefs.SetInt(MotionKey, motion); else PlayerPrefs.DeleteKey(MotionKey);
        }
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "SelectionMarker.json", "{\"passed\":true,\"assertions\":" + checks + "}");
        return checks;
    }

    /// <summary>A node with a centred 'Icon' child, like the map's encounter icons.</summary>
    private static RectTransform Node(RectTransform layer, string name, Vector2 position)
    {
        var node = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; node.SetParent(layer, false); node.anchoredPosition = position;
        var icon = (RectTransform)new GameObject("Icon", typeof(RectTransform), typeof(Image)).transform; icon.SetParent(node, false);
        icon.anchoredPosition = Vector2.zero;
        return node;
    }

    /// <summary>Compares content-unit positions within floating-point tolerance.</summary>
    private static bool Near(float a, float b) { return Mathf.Abs(a - b) < 1e-3f; }
    /// <summary>Counts a passed assertion or stops at the first failure.</summary>
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); checks++; }
}
