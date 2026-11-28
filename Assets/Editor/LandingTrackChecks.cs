using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Validates the precision timing track: the stepped gradient zone, the narrow needle, the hidden critical core, a critical
/// hit's final x1.5 step and its marker. Pure rules, prefab authoring, and a live pass through real strikes (persistence
/// disabled) that saves review captures.
/// </summary>
public static class LandingTrackChecks
{
    public const string Output = "Docs/Validation/PrecisionTrack/";
    private const BindingFlags Hidden = BindingFlags.Static | BindingFlags.NonPublic, Field = BindingFlags.Instance | BindingFlags.NonPublic;
    public static string Result { get; private set; } = "Not run";
    private static int checks;

    /// <summary>Critical step placement and value, Strike-card handoffs, crit labels and the marker's pop and fade.</summary>
    [MenuItem("Fishing Cards/Validation/Landing Precision Track (Rules)")]
    public static int ValidateRules()
    {
        checks = 0;
        var contributions = new[] { new LandingContribution(4, "Add", 5, 1), new LandingContribution(8, "Multiply", 0, 2) };
        var critical = new LandingScoreSequence(new LandingScore(LandingAccuracy.Critical, 20, 5, 2, contributions, 1, 1.5m));
        var last = critical.Steps.Last();
        Check(last.SourceId == LandingScoreSequence.CriticalSourceId && last.Multiply && last.Amount == 1.5m && last.Value == critical.Score.Points && critical.Score.Points == 75,
            "A critical hit's x1.5 is not the final step, or its value is not the strike's points.");
        Check(critical.Steps.Count(s => s.SourceId == LandingScoreSequence.CriticalSourceId) == 1 && critical.PayoutAt > last.ImpactAt, "The critical step repeats or lands after the slam.");
        var hit = new LandingScoreSequence(new LandingScore(LandingAccuracy.Hit, 12, 5, 2, contributions, .6, 1));
        Check(hit.Steps.All(s => s.SourceId != LandingScoreSequence.CriticalSourceId) && hit.Steps.Last().Value == hit.Score.Points, "A non-critical hit has a critical step.");
        var miss = new LandingScoreSequence(new LandingScore(LandingAccuracy.Miss, 0, 0, 1, Array.Empty<LandingContribution>()));
        Check(miss.Steps.Count == 1, "A Miss gained a critical step.");
        Check(LandingDamageNumbers.Label(critical, critical.Steps.Count - 1) == "×1.5" && LandingDamageNumbers.ColorFor(critical, critical.Steps.Count - 1) == LandingDamageNumbers.CriticalColor
            && LandingDamageNumbers.CriticalColor != LandingDamageNumbers.MultiplyColor, "The critical step does not float its x1.5 in its own colour.");
        // A critical with no rig contributors: the Strike card delivers both steps, so the panel never turns.
        var bare = new LandingScoreSequence(new LandingScore(LandingAccuracy.Critical, 20, 0, 1, Array.Empty<LandingContribution>(), 1, 1.5m));
        bool turned = false;
        for (float t = 0; t < bare.Duration; t += 1 / 120f) turned |= LandingCardHandoff.Sample(bare, t).Active;
        Check(bare.Steps.Count == 2 && !turned, "The Strike card turns between its own base and critical rams.");
        // With two contributors the panel turns into the rig, between them, and back to the Strike card for the critical (three
        // turns), and never again after the critical, since the Strike card already shows.
        int turns = 0; bool wasActive = false, afterCritical = false;
        for (float t = 0; t < critical.Duration; t += 1 / 240f)
        {
            bool active = LandingCardHandoff.Sample(critical, t).Active; if (active && !wasActive) turns++; wasActive = active;
            afterCritical |= active && t >= critical.ReturnAt;
        }
        Check(turns == 3 && !afterCritical, "The Strike panel turns other than into the rig, between contributors and back for the critical (" + turns + " turns).");
        Check(LandingCriticalMarker.Scale(LandingCriticalMarker.PopSeconds, false) > 1.2f && Mathf.Approximately(LandingCriticalMarker.Scale(LandingCriticalMarker.SettleSeconds + .01f, false), 1)
            && LandingCriticalMarker.Scale(.05f, true) == 1, "The critical marker does not pop and settle, or pops under reduced motion.");
        Check(LandingCriticalMarker.Opacity(0) == 1 && LandingCriticalMarker.Opacity(LandingCriticalMarker.FadeAt + LandingCriticalMarker.FadeSeconds) == 0, "The critical marker does not appear at the strike and fade.");
        return checks;
    }

    /// <summary>The Landing prefab carries the gradient zone, the needle, the critical marker and their bindings.</summary>
    [MenuItem("Fishing Cards/Validation/Landing Precision Track (Assets)")]
    public static int ValidateAssets()
    {
        checks = 0;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LandingChallengeSetup.PrefabPath);
        var data = new SerializedObject(prefab.GetComponent<TackleLandingPresentation>());
        var track = (RectTransform)data.FindProperty("track").objectReferenceValue;
        var zone = (RectTransform)data.FindProperty("zone").objectReferenceValue;
        var needle = (UnityEngine.UI.Image)data.FindProperty("needleMarker").objectReferenceValue;
        var graphic = zone.GetComponent<LandingZoneGraphic>();
        Check(zone.parent == track && graphic != null && !graphic.raycastTarget, "The zone is not a stepped gradient on the track.");
        bool brighter = true;
        for (int i = 1; i < graphic.Bands; i++) brighter &= graphic.BandColor(i).a >= graphic.BandColor(i - 1).a && graphic.BandColor(i).grayscale > graphic.BandColor(i - 1).grayscale;
        Check(graphic.Bands >= 4 && brighter, "Zone bands do not brighten toward the center.");
        Check(needle.rectTransform.parent == track && AssetDatabase.GetAssetPath(needle.sprite) == LandingTrackSetup.NeedlePath && needle.sprite.rect.width <= 16
            && needle.rectTransform.GetSiblingIndex() > zone.GetSiblingIndex(), "The needle is missing, wide, or drawn under the zone.");
        var importer = (TextureImporter)AssetImporter.GetAtPath(LandingTrackSetup.NeedlePath);
        Check(importer.filterMode == FilterMode.Point && !importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed, "Needle art is filtered or compressed.");
        var rush = new SerializedObject(prefab.GetComponent<LandingScoreRush>());
        var marker = (LandingCriticalMarker)rush.FindProperty("criticalMarker").objectReferenceValue;
        Check(marker != null && marker.transform.parent == track.parent && !marker.gameObject.activeSelf, "The critical marker is unbound, inside the track's mask, or showing at rest.");
        var markerData = new SerializedObject(marker);
        var burst = (UnityEngine.UI.Image)markerData.FindProperty("burst").objectReferenceValue;
        var label = (TMPro.TMP_Text)markerData.FindProperty("label").objectReferenceValue;
        Check(markerData.FindProperty("track").objectReferenceValue == track && AssetDatabase.GetAssetPath(burst.sprite) == LandingTrackSetup.BurstPath && label.text == "CRITICAL",
            "The critical marker is not the burst and CRITICAL label on the track.");
        foreach (string retired in new[] { "landing-zone", "perfect-band", "generic-fish", "Fish Indicator" })
            Check(track.Find(retired) == null, "Retired track marker remains: " + retired);
        return checks;
    }

    /// <summary>Real strikes in a fresh comparison Play session: a critical (marker, x1.5 step) and a plain hit (no marker).</summary>
    [MenuItem("Fishing Cards/Validation/Landing Precision Track (Live)")]
    public static void Begin()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter a fresh comparison Play session.");
        Result = "Running"; checks = 0; var owner = UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>().Controller;
        Directory.CreateDirectory(Output); File.WriteAllText(Output + "LiveVerification.json", "{\"passed\":false,\"running\":true}");
        owner.SetDebugSaveResetPending(true); Application.runInBackground = true; owner.StartCoroutine(Guarded(Run()));
    }

    private static IEnumerator Run()
    {
        var harbor = UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>(); var owner = harbor.Controller;
        owner.TryPrepareSlotTags(new[] { "Armored", "Predator", "Schooling", "Anchored" }); harbor.TryStartNewRun();
        ((UnityEngine.UI.Button)new SerializedObject(harbor.SlotPreparation).FindProperty("confirm").objectReferenceValue).onClick.Invoke();
        yield return null;
        foreach (string name in new[] { "Sardine", "Cuttlefish" })
            Check(owner.Rig.TryAcquire(owner.Rig.Revision, Card(name), owner.Rig.Members.Length, out _, out _), "Could not seed the rig fixture.");
        typeof(RigBuildingSceneChecks).GetMethod("ForceNextCreature", Hidden).Invoke(null, new object[] { owner, Card("Cod") });
        yield return (IEnumerator)typeof(RigBuildingSceneChecks).GetMethod("Accept", Hidden).Invoke(null, new object[] { owner });
        yield return null;
        owner.CompleteLandingReveal(); TacklePhaseTransitionChecks.Settle(); yield return null; yield return null;
        var presentation = UnityEngine.Object.FindAnyObjectByType<TackleLandingPresentation>();
        var rush = presentation.GetComponent<LandingScoreRush>(); var data = new SerializedObject(presentation);
        var track = (RectTransform)data.FindProperty("track").objectReferenceValue;
        var zone = (RectTransform)data.FindProperty("zone").objectReferenceValue;
        var needle = (RectTransform)data.FindProperty("needle").objectReferenceValue;
        var marker = (LandingCriticalMarker)new SerializedObject(rush).FindProperty("criticalMarker").objectReferenceValue;
        var rushData = new SerializedObject(rush);
        var soundToggle = (UnityEngine.UI.Toggle)rushData.FindProperty("soundToggle").objectReferenceValue;
        bool sound = soundToggle.isOn; var model = owner.Landing;
        try
        {
            soundToggle.SetIsOnWithoutNotify(false);
            Check(Math.Abs(zone.rect.width - track.rect.width * model.ZoneWidth) < .01f && needle.rect.width <= 16, "The zone width or the needle size differs from scoring.");
            yield return new WaitForSecondsRealtime(.5f); // Let the phase shutter and reveal clear before capturing the idle track.
            presentation.Present(owner); // Same instant as the model read below.
            Check(Math.Abs(needle.anchoredPosition.x - ((float)model.FishPosition - .5f) * track.rect.width) < .5f, "The needle is not on its scoring line.");
            yield return new WaitForEndOfFrame(); Capture("Track");

            // A critical: the marker pops where the needle struck, and the Strike card's x1.5 is the last ram.
            yield return Strike(owner, d => d < model.CriticalWidth * .3);
            var receipt = owner.LastLandingStrike; var sequence = rush.Sequence;
            Check(receipt.Score.Accuracy == LandingAccuracy.Critical && receipt.Score.Critical == 1.5m && sequence.Steps.Last().SourceId == LandingScoreSequence.CriticalSourceId,
                "A strike in the core did not resolve as a critical with a final x1.5 step.");
            typeof(FishingRunController).GetField("landingFeedbackUntil", Field).SetValue(owner, double.MaxValue);
            yield return Seek(rush, .12f);
            var markerRect = (RectTransform)marker.transform;
            float expectedX = track.localPosition.x + Mathf.Lerp(track.rect.xMin, track.rect.xMax, (float)receipt.FishPosition);
            Check(marker.gameObject.activeSelf && Math.Abs(markerRect.localPosition.x - expectedX) < .5f && marker.GetComponent<CanvasGroup>().alpha > .99f,
                "The critical marker is not showing where the needle struck.");
            Capture("Critical-Marker");
            var critStep = sequence.Steps.Last();
            yield return Seek(rush, critStep.ImpactAt + .06f);
            Capture("Critical-Step");
            yield return Seek(rush, sequence.PayoutAt + .03f);
            Capture("Critical-Slam");
            Check(!marker.gameObject.activeSelf, "The critical marker outlived its fade.");
            owner.CompleteLandingFeedback(); yield return null;
            Check(!marker.gameObject.activeSelf, "Skipping left the critical marker behind.");

            // A plain hit away from the center: no marker and no x1.5.
            yield return Strike(owner, d => d > model.CriticalWidth && d < model.ZoneWidth * .4);
            receipt = owner.LastLandingStrike; sequence = rush.Sequence;
            Check(receipt.Score.Accuracy == LandingAccuracy.Hit && receipt.Score.Critical == 1 && sequence.Steps.All(s => s.SourceId != LandingScoreSequence.CriticalSourceId)
                && receipt.Score.Base >= 1 && receipt.Score.Base < 20, "An off-center hit was critical or scored outside the gradient.");
            typeof(FishingRunController).GetField("landingFeedbackUntil", Field).SetValue(owner, double.MaxValue);
            yield return Seek(rush, .12f);
            Check(!marker.gameObject.activeSelf, "A plain hit showed the critical marker.");
            Capture("Hit");
            owner.CompleteLandingFeedback(); yield return null;
        }
        finally { soundToggle.SetIsOnWithoutNotify(sound); }
        Result = "Passed " + checks + " live precision track checks";
        File.WriteAllText(Output + "LiveVerification.json", "{\"passed\":true,\"assertions\":" + checks + "}");
        Debug.Log(Result);
    }

    /// <summary>Saves the current game view after this frame renders.</summary>
    private static void Capture(string name)
    {
        var shot = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Output + name + ".png", shot.EncodeToPNG()); UnityEngine.Object.Destroy(shot);
    }

    private static IEnumerator Seek(LandingScoreRush rush, float sequenceTime)
    {
        typeof(LandingScoreRush).GetField("started", Field).SetValue(rush, Time.realtimeSinceStartupAsDouble - rush.Timing.ToReal(sequenceTime));
        yield return new WaitForEndOfFrame();
    }

    /// <summary>Strikes through the real controller when the needle's distance from the zone center satisfies the condition.</summary>
    private static IEnumerator Strike(FishingRunController owner, Func<double, bool> aim)
    {
        var model = owner.Landing; double until = Time.realtimeSinceStartupAsDouble + 40; long revision = model.Revision;
        while (model.Revision == revision && Time.realtimeSinceStartupAsDouble < until)
        {
            if (!owner.LandingFeedbackPending) model.AdvanceTo(Time.realtimeSinceStartupAsDouble);
            if (!owner.LandingFeedbackPending && model.CanStrike && aim(Math.Abs(model.FishPosition - model.ZonePosition))) owner.TryStrikeLanding(model.Occurrence, model.Revision);
            if (model.Revision == revision) yield return null;
        }
        Check(model.Revision > revision, "Timed out waiting for the requested strike.");
        yield return new WaitForEndOfFrame();
    }

    private static CardDefinition Card(string name) => AssetDatabase.FindAssets("t:CardDefinition").Select(id => AssetDatabase.LoadAssetAtPath<CardDefinition>(AssetDatabase.GUIDToAssetPath(id)))
        .First(c => c.DisplayName == name);

    private static IEnumerator Guarded(IEnumerator body)
    {
        var stack = new Stack<IEnumerator>(); stack.Push(body);
        while (stack.Count > 0)
        {
            object current;
            try
            {
                if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                current = stack.Peek().Current;
            }
            catch (Exception error)
            {
                var inner = error is TargetInvocationException && error.InnerException != null ? error.InnerException : error;
                Result = "FAILED: " + inner.Message; File.WriteAllText(Output + "LiveVerification.json", "{\"passed\":false}");
                Debug.LogError("Precision track check failed: " + inner); yield break;
            }
            if (current is IEnumerator nested) stack.Push(nested); else yield return current;
        }
    }

    private static void Check(bool valid, string message) { if (!valid) throw new InvalidOperationException(message); checks++; }
}
