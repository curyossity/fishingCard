using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Validates the Landing machine's lower row (LandingWinchSetup): no attempts or movement captions, the winch parts and line
/// drawn under the attempt lamps without taking the pointer, the machine drawn from the cleared lower row, the attempt-grant
/// line hidden, and lamps centred in the bank's seats for four attempts and still inside the bank for more.
/// The motion (LandingWinch): its poses follow the motion study (taut on the strike, then a hit's whip, a miss's slack and
/// the landing's haul, all ending at rest), its parts are bound, and applying a pose moves the line's ends with the arm and
/// clearing puts every part back.
/// Live (fresh comparison Play session): a real hit, miss and landing strike each draw the winch taut while the drum turns,
/// then whip, go slack or haul and hold at the damage slam, and settle back at rest. The live check never changes the save.
/// </summary>
public static class LandingWinchChecks
{
    public const string Output = "Docs/Validation/LandingWinch/";
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static int checks;
    public static string Result { get; private set; } = "Not run";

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
        var lines = Enumerable.Range(0, 3).Select(i => winch.Find("Line " + i)?.GetComponent<LandingWinchLine>()).ToArray();
        Check(lines.All(l => l != null && !l.raycastTarget && l.transform.GetSiblingIndex() < winch.Find("lamp-bank").GetSiblingIndex()),
            "The fishing line is missing, takes the pointer, or is drawn over the parts.");

        var motion = winch.GetComponent<LandingWinch>();
        var motionData = motion == null ? null : new SerializedObject(motion);
        Check(motion != null && new SerializedObject(view).FindProperty("winch").objectReferenceValue == motion
            && new[] { "drum", "drumRest", "spring", "arm", "drumLine", "bankLine", "eyeletLine" }.All(f => motionData.FindProperty(f).objectReferenceValue != null)
            && motionData.FindProperty("drumSpin").arraySize == LandingWinchSetup.SpinFrames, "The winch's motion is not bound to the presentation and its parts.");
        CheckPoses();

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

            // A whipped pose stretches the spring, turns the arm and drags the line ends with it; clearing restores the rest layout.
            var winchCopy = copyStage.Find(LandingWinchSetup.WinchName).GetComponent<LandingWinch>();
            var armCopy = (RectTransform)copyStage.Find(LandingWinchSetup.WinchName + "/guide-arm");
            var springCopy = (RectTransform)copyStage.Find(LandingWinchSetup.WinchName + "/guide-spring");
            var eyeletLine = copyStage.Find(LandingWinchSetup.WinchName + "/Line 2").GetComponent<LandingWinchLine>();
            Vector2 armRest = armCopy.anchoredPosition, lineRest = eyeletLine.From;
            typeof(LandingWinch).GetMethod("Capture", Private).Invoke(winchCopy, null);
            typeof(LandingWinch).GetMethod("Apply", Private).Invoke(winchCopy, new object[] { LandingWinch.Whip, true, 0f });
            Check(springCopy.localScale.x > 1.15f && Mathf.Abs(armCopy.anchoredPosition.x - armRest.x - LandingWinch.Whip.Stretch) < .01f
                && Mathf.Abs(Mathf.DeltaAngle(armCopy.localEulerAngles.z, -LandingWinch.Whip.Turn)) < .01f
                && eyeletLine.From.x > lineRest.x + 10 && eyeletLine.From.y < lineRest.y - 10 && winchCopy.DrumTurning,
                "Whipping the arm does not stretch the spring, turn the arm, drag the line with it, or turn the drum.");
            winchCopy.Clear();
            Check(springCopy.localScale == Vector3.one && armCopy.anchoredPosition == armRest && armCopy.localRotation == Quaternion.identity
                && (eyeletLine.From - lineRest).magnitude < .01f && !winchCopy.DrumTurning, "Clearing the winch does not restore its rest layout.");
        }
        finally { UnityEngine.Object.DestroyImmediate(copy); }
        Debug.Log("Landing winch asset checks passed: " + checks);
        return checks;
    }

    [MenuItem("Fishing Cards/Validation/Landing Winch (Live)")]
    public static void Begin()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter a fresh comparison Play session.");
        Result = "Running"; checks = 0;
        var owner = UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>().Controller;
        Directory.CreateDirectory(Output); File.WriteAllText(Output + "LiveVerification.json", "{\"passed\":false,\"running\":true}");
        string key = owner.SetDebugSaveResetPending(true);
        bool hadSave = PlayerPrefs.HasKey(key); string save = hadSave ? PlayerPrefs.GetString(key) : null;
        Application.runInBackground = true;
        owner.StartCoroutine(Restoring(Guarded(Run()), () => { if (hadSave) PlayerPrefs.SetString(key, save); else PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }));
    }

    /// <summary>One strike of each kind, watched from the strike until the winch is back at rest.</summary>
    private static IEnumerator Run()
    {
        var harbor = UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>(); var owner = harbor.Controller;
        harbor.TryStartNewRun(); BlackMarketChecks.SetSailThroughMarket(); yield return null;
        yield return Ready(owner);
        Check(owner.TryChooseDescentNode(owner.DescentMap.Revision, owner.DescentMap.Reachable().First().Index), "Could not start an encounter.");
        owner.CompleteLandingReveal(); yield return null;
        var model = owner.Landing;
        var winch = UnityEngine.Object.FindAnyObjectByType<TackleLandingPresentation>().GetComponentInChildren<LandingWinch>();
        Check(winch != null && !winch.IsPlaying && Same(winch.Current, LandingWinch.Rest), "The winch is not at rest before the first strike.");
        bool reduced = LandingScoreRush.ReducedMotionPreferred;
        var resistance = typeof(LandingChallengeRuntime).GetProperty("Resistance");

        // A hit (Resistance out of reach): taut while the rams run, then the arm whips flat and springs back.
        resistance.SetValue(model, 100000m);
        yield return Strike(owner, true);
        yield return Watch(owner, winch, "Hit", reduced, pose => pose.Turn >= LandingWinch.Whip.Turn - .5f);
        // A miss: the arm lets go and the line falls slack.
        yield return Strike(owner, false);
        Check(model.LastScore.Accuracy == LandingAccuracy.Miss, "The miss fixture did not miss.");
        yield return Watch(owner, winch, "Miss", reduced, pose => pose.SagDrum >= LandingWinch.Slack.SagDrum - 1 && pose.Stretch < .5f);
        // The landing strike: the arm is hauled flat and held, then let go.
        resistance.SetValue(model, model.Points + 1);
        yield return Strike(owner, true);
        Check(model.State == LandingChallengeState.Succeeded, "The landing fixture did not land.");
        yield return Watch(owner, winch, "Landed", reduced, pose => Same(pose, LandingWinch.Haul));

        Result = "PASSED " + checks + " checks";
        File.WriteAllText(Output + "LiveVerification.json", "{\"passed\":true,\"checks\":" + checks + ",\"reducedMotion\":" + (reduced ? "true" : "false") + ",\"timeUtc\":\"" + DateTime.UtcNow.ToString("o") + "\"}");
        Debug.Log("Landing winch live check " + Result);
    }

    /// <summary>Follows one strike's winch motion: taut with the drum turning before the slam, the result's own pose after
    /// it (captured), and rest once it settles. Under reduced motion the winch never leaves rest.</summary>
    private static IEnumerator Watch(FishingRunController owner, LandingWinch winch, string name, bool reduced, Func<LandingWinch.Pose, bool> resolved)
    {
        bool sawTaut = false, sawResult = false, capturedTaut = false, capturedResult = false, everMoved = false;
        double deadline = Time.realtimeSinceStartupAsDouble + 12;
        yield return null;
        while ((winch.IsPlaying || owner.LandingFeedbackPending) && Time.realtimeSinceStartupAsDouble < deadline)
        {
            var pose = winch.Current;
            everMoved |= !Same(pose, LandingWinch.Rest);
            if (Same(pose, LandingWinch.Taut) && winch.DrumTurning)
            {
                sawTaut = true;
                if (!capturedTaut) { capturedTaut = true; yield return new WaitForEndOfFrame(); Capture(name + "-Taut"); }
            }
            if (sawTaut && resolved(pose))
            {
                sawResult = true;
                if (!capturedResult) { capturedResult = true; yield return new WaitForEndOfFrame(); Capture(name + "-Resolved"); }
            }
            yield return null;
        }
        if (reduced) Check(!everMoved, "Reduced motion moved the winch: " + name);
        else Check(sawTaut && sawResult, "The " + name + " strike did not draw the winch taut and then resolve as it should.");
        Check(!winch.IsPlaying && Same(winch.Current, LandingWinch.Rest) && !winch.DrumTurning, "The winch did not settle at rest after the " + name + " strike.");
        if (owner.LandingOutcomePending) owner.CompleteLandingOutcome();
        yield return null;
    }

    /// <summary>Strikes once: in the critical core for a hit, or with the fish well clear of the zone for a miss.</summary>
    private static IEnumerator Strike(FishingRunController owner, bool hit)
    {
        var model = owner.Landing; long revision = model.Revision; double deadline = Time.realtimeSinceStartupAsDouble + 30;
        while (model.Revision == revision && Time.realtimeSinceStartupAsDouble < deadline)
        {
            if (!owner.LandingFeedbackPending) model.AdvanceTo(Time.realtimeSinceStartupAsDouble);
            double gap = Math.Abs(model.FishPosition - model.ZonePosition);
            bool aim = hit ? gap < model.CriticalWidth * .3 : gap > (model.ZoneWidth + model.FishWidth) * .5 + .05;
            if (model.CanStrike && aim) owner.TryStrikeLanding(model.Occurrence, model.Revision);
            yield return null;
        }
        Check(model.Revision != revision, "The strike fixture never found its moment.");
    }

    private static IEnumerator Ready(FishingRunController owner)
    {
        var ready = typeof(FishingRunController).GetProperty("CoreActionInputReady", Private);
        double deadline = Time.realtimeSinceStartupAsDouble + 15;
        while (!(bool)ready.GetValue(owner) && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
        Check((bool)ready.GetValue(owner), "The controller never became ready for input.");
    }

    private static bool Same(LandingWinch.Pose a, LandingWinch.Pose b) => Mathf.Abs(a.Stretch - b.Stretch) < .05f && Mathf.Abs(a.Turn - b.Turn) < .05f
        && Mathf.Abs(a.SagDrum - b.SagDrum) < .05f && Mathf.Abs(a.SagBank - b.SagBank) < .05f && Mathf.Abs(a.SagEyelet - b.SagEyelet) < .05f;

    private static void Capture(string name)
    {
        var shot = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Output + name + ".png", shot.EncodeToPNG()); UnityEngine.Object.Destroy(shot);
    }

    private static IEnumerator Restoring(IEnumerator body, Action restore) { try { while (body.MoveNext()) yield return body.Current; } finally { restore(); } }

    private static IEnumerator Guarded(IEnumerator body)
    {
        var stack = new Stack<IEnumerator>(); stack.Push(body);
        while (stack.Count > 0)
        {
            object current;
            try { if (!stack.Peek().MoveNext()) { stack.Pop(); continue; } current = stack.Peek().Current; }
            catch (Exception error)
            {
                var inner = error is TargetInvocationException && error.InnerException != null ? error.InnerException : error;
                Result = "FAILED: " + inner.Message; File.WriteAllText(Output + "LiveVerification.json", "{\"passed\":false}");
                Debug.LogError("Landing winch check failed: " + inner); yield break;
            }
            if (current is IEnumerator nested) stack.Push(nested); else yield return current;
        }
    }

    /// <summary>The motion study's beats, sampled from the pure pose curve.</summary>
    private static void CheckPoses()
    {
        bool Near(LandingWinch.Pose a, LandingWinch.Pose b) => Mathf.Abs(a.Stretch - b.Stretch) < .05f && Mathf.Abs(a.Turn - b.Turn) < .05f
            && Mathf.Abs(a.SagDrum - b.SagDrum) < .05f && Mathf.Abs(a.SagBank - b.SagBank) < .05f && Mathf.Abs(a.SagEyelet - b.SagEyelet) < .05f;
        const float payout = 1.2f; var rest = LandingWinch.Rest;
        foreach (LandingWinch.Result result in Enum.GetValues(typeof(LandingWinch.Result)))
        {
            Check(Near(LandingWinch.Sample(result, 0, payout, rest, out bool turning), rest) && turning
                && Near(LandingWinch.Sample(result, payout - .01f, payout, rest, out turning), LandingWinch.Taut) && turning,
                "The strike does not draw the winch taut from rest while the drum turns: " + result);
            Check(Near(LandingWinch.Sample(result, payout + LandingWinch.Settle, payout, rest, out turning), rest) && !turning,
                "The winch does not settle at rest: " + result);
        }
        var whip = LandingWinch.Sample(LandingWinch.Result.Hit, payout + LandingWinch.Snap, payout, rest, out _);
        var back = LandingWinch.Sample(LandingWinch.Result.Hit, payout + .4f, payout, rest, out _);
        Check(Near(whip, LandingWinch.Whip) && back.Turn < whip.Turn * .25f && back.Turn > 0, "A hit does not whip the arm flat and let it spring back.");
        var slack = LandingWinch.Sample(LandingWinch.Result.Miss, payout + LandingWinch.SlackFall, payout, rest, out _);
        Check(Mathf.Abs(slack.Stretch) < .01f && Mathf.Abs(slack.SagDrum - LandingWinch.Slack.SagDrum) < .05f
            && LandingWinch.Sample(LandingWinch.Result.Miss, payout + 1, payout, rest, out _).SagDrum < slack.SagDrum * .2f,
            "A miss does not let the arm go and the line fall slack, then tighten.");
        Check(Near(LandingWinch.Sample(LandingWinch.Result.Landed, payout + LandingWinch.HaulHold - .01f, payout, rest, out bool hauling), LandingWinch.Haul) && hauling
            && Near(LandingWinch.Sample(LandingWinch.Result.Landed, payout + LandingWinch.HaulHold + LandingWinch.HaulRelease, payout, rest, out _), rest),
            "The landing strike does not haul the arm flat, hold it, then let go.");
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
