using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Validates the Landing machine's lower row (LandingWinchSetup): no attempts or movement captions, the winch parts and line
/// drawn under the attempt lamps without taking the pointer, the machine drawn from the cleared lower row, the attempt-grant
/// line hidden, and lamps centred in the bank's seats for four attempts and still inside the bank for more.
/// </summary>
public static class LandingWinchChecks
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static int checks;

    [MenuItem("Fishing Cards/Validation/Landing Winch (Assets)")]
    public static int ValidateAssets()
    {
        checks = 0;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LandingChallengeSetup.PrefabPath);
        var view = prefab.GetComponent<TackleLandingPresentation>();
        var lamps = (RectTransform)new SerializedObject(view).FindProperty("lampContent").objectReferenceValue;
        var stage = (RectTransform)lamps.parent;
        Check(stage.Find("Attempts") == null && stage.Find("Behavior") == null
            && prefab.GetComponentsInChildren<TMPro.TMP_Text>(true).All(t => !t.text.Contains("ATTEMPTS LEFT")),
            "The lower row still has an attempts or movement caption.");
        Check(typeof(TackleLandingPresentation).GetField("attempts", Private) == null && typeof(TackleLandingPresentation).GetField("movement", Private) == null,
            "The Landing presentation still writes the removed captions.");

        var winch = stage.Find(LandingWinchSetup.WinchName);
        Check(winch != null && winch.GetSiblingIndex() == lamps.GetSiblingIndex() - 1, "The winch is missing or not directly under the attempt lamps.");
        string[] parts = { "lamp-bank", "spool-mount", "spool-drum", "guide-mount", "guide-spring", "guide-arm", "line-eyelet" };
        foreach (string key in parts)
        {
            var image = winch.Find(key)?.GetComponent<Image>();
            string path = LandingWinchSetup.Folder + key + ".png";
            Check(image != null && AssetDatabase.GetAssetPath(image.sprite) == path && !image.raycastTarget
                && image.rectTransform.rect.size == image.sprite.rect.size / 2
                && ((TextureImporter)AssetImporter.GetAtPath(path)).filterMode == FilterMode.Bilinear, "Winch part missing, misdrawn or takes the pointer: " + key);
        }
        var lines = Enumerable.Range(0, 3).Select(i => winch.Find("Line " + i)?.GetComponent<Image>()).ToArray();
        Check(lines.All(l => l != null && !l.raycastTarget && l.transform.GetSiblingIndex() < winch.Find("lamp-bank").GetSiblingIndex()),
            "The fishing line is missing, takes the pointer, or is drawn over the parts.");

        var feedback = prefab.GetComponent<LandingStrikeFeedback>();
        Check(!((Component)new SerializedObject(feedback).FindProperty("attemptFeedback").objectReferenceValue).gameObject.activeSelf,
            "The attempt-grant line still shows over the winch.");
        var machine = (RectTransform)new SerializedObject(prefab.GetComponent<LandingScoreRush>()).FindProperty("machine").objectReferenceValue;
        Check(AssetDatabase.GetAssetPath(machine.GetComponent<Image>().sprite) == LandingCombatCardsSetup.EmptyMachine, "The machine is not drawn from the cleared art.");

        // Lay out four and six lamps on a temporary copy, as the presentation does at the start of a landing.
        var copy = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        try
        {
            var copyView = copy.GetComponent<TackleLandingPresentation>();
            var copyStage = (RectTransform)((RectTransform)new SerializedObject(copyView).FindProperty("lampContent").objectReferenceValue).parent;
            // The bank's seats: the lamp row sits on the bank's centre line, inside the painted bank.
            Rect bankRect = StageRect(copyStage, (RectTransform)copyStage.Find(LandingWinchSetup.WinchName + "/lamp-bank"));
            Rect row = StageRect(copyStage, (RectTransform)new SerializedObject(copyView).FindProperty("lampContent").objectReferenceValue);
            Check(Mathf.Abs(row.center.y - LandingWinchSetup.LampY) < .5f && Mathf.Abs(bankRect.center.y - LandingWinchSetup.LampY) < 1
                && row.xMin >= bankRect.xMin && row.xMax <= bankRect.xMax, "The lamp row is not inside the bank on its centre line.");
            var prepare = typeof(TackleLandingPresentation).GetMethod("PrepareLamps", Private);
            var list = (System.Collections.Generic.List<Image>)typeof(TackleLandingPresentation).GetField("lamps", Private).GetValue(copyView);
            prepare.Invoke(copyView, new object[] { 4 });
            Check(list.Count == 4 && Enumerable.Range(0, 4).All(i => Mathf.Abs(StageRect(copyStage, list[i].rectTransform).center.x
                - (LandingWinchSetup.FirstLampX + i * LandingWinchSetup.LampStep)) < .5f), "Four lamps do not sit centred in the bank's seats.");
            prepare.Invoke(copyView, new object[] { 6 });
            Check(list.Count == 6 && list.All(l => l.gameObject.activeSelf && StageRect(copyStage, l.rectTransform).xMin >= bankRect.xMin
                && StageRect(copyStage, l.rectTransform).xMax <= bankRect.xMax), "Six lamps spill out of the bank.");
        }
        finally { UnityEngine.Object.DestroyImmediate(copy); }
        Debug.Log("Landing winch asset checks passed: " + checks);
        return checks;
    }

    /// <summary>A rect in stage pixels with y down, through the local transforms up to the stage (an overlay canvas outside Play
    /// Mode has no world scale to measure with).</summary>
    private static Rect StageRect(RectTransform stage, RectTransform rect)
    {
        var toStage = Matrix4x4.identity;
        for (Transform t = rect; t != stage; t = t.parent) toStage = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale) * toStage;
        var corners = new Vector3[4]; rect.GetLocalCorners(corners);
        Vector2 min = toStage.MultiplyPoint3x4(corners[0]), max = toStage.MultiplyPoint3x4(corners[2]);
        Vector2 origin = new Vector2(stage.rect.xMin, stage.rect.yMax);
        return Rect.MinMaxRect(min.x - origin.x, origin.y - max.y, max.x - origin.x, origin.y - min.y);
    }

    private static void Check(bool valid, string message) { if (!valid) throw new InvalidOperationException(message); checks++; }
}
