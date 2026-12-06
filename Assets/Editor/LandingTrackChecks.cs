using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Validates the precision timing track: the underwater window bar, the smooth sunbeam zone, the fish scored by its best
/// covered point, the hidden critical core, a critical hit's final x1.5 step and its marker. Pure rules, prefab authoring, and a live pass through real strikes (persistence
/// disabled) that saves review captures.
/// </summary>
public static class LandingTrackChecks
{
    public const string Output = "Docs/Validation/PrecisionTrack/";
    private const BindingFlags Hidden = BindingFlags.Static | BindingFlags.NonPublic, Field = BindingFlags.Instance | BindingFlags.NonPublic;
    public static string Result { get; private set; } = "Not run";
    private static int checks;

    /// <summary>Counts the separate Strike-panel turns over a whole sequence.</summary>
    private static int Turns(LandingScoreSequence sequence)
    {
        int turns = 0; bool was = false;
        for (float t = 0; t < sequence.Duration; t += 1 / 240f) { bool active = LandingCardHandoff.Sample(sequence, t).Active; if (active && !was) turns++; was = active; }
        return turns;
    }

    /// <summary>Best-point fish grading, critical step placement and value, Strike-card handoffs, crit labels and the marker's pop and fade.</summary>
    [MenuItem("Fishing Cards/Validation/Landing Precision Track (Rules)")]
    public static int ValidateRules()
    {
        checks = 0;
        const double fish = .05, zoneWidth = .24, core = .024;
        // The fish counts the best point it covers: its center may sit outside the core (or the zone) while its body reaches in.
        Check(LandingChallengeRuntime.Grade(.5 + fish * .5 + core * .5 - .001, fish, .5, zoneWidth, core) == LandingAccuracy.Critical
            && LandingChallengeRuntime.Grade(.5 + fish * .5 + core * .5 + .001, fish, .5, zoneWidth, core) == LandingAccuracy.Hit,
            "A fish reaching into the critical core was not critical, or one just short of it was.");
        Check(LandingChallengeRuntime.Grade(.5 + zoneWidth * .5 + fish * .5 - .001, fish, .5, zoneWidth, core) == LandingAccuracy.Hit
            && LandingChallengeRuntime.Grade(.5 + zoneWidth * .5 + fish * .5 + .001, fish, .5, zoneWidth, core) == LandingAccuracy.Miss,
            "A fish overlapping the zone's edge was not a Hit, or one clear of it was not a Miss.");
        Check(LandingChallengeRuntime.Precision(.5 + fish * .4, fish, .5, zoneWidth) == 1
            && Math.Abs(LandingChallengeRuntime.Precision(.5 + fish * .5 + zoneWidth * .25, fish, .5, zoneWidth) - .5) < 1e-9,
            "Precision does not follow the fish's best covered point.");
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
        Check(LandingDamageNumbers.Label(critical, critical.Steps.Count - 1) == "×1.5" && LandingDamageNumbers.ColorFor(critical, critical.Steps.Count - 1) == LandingDamageNumbers.MultiplyColor,
            "The critical step does not float its x1.5 in the multiplier colour.");
        // A critical with no rig contributors: the Strike card turns once from HIT to CRITICAL, before the critical ram launches,
        // and keeps the CRITICAL face through the payout.
        var bare = new LandingScoreSequence(new LandingScore(LandingAccuracy.Critical, 20, 0, 1, Array.Empty<LandingContribution>(), 1, 1.5m));
        Check(bare.Steps.Count == 2 && Turns(bare) == 1 && !LandingCardHandoff.Sample(bare, bare.Steps[1].LaunchAt).Active
            && LandingCardHandoff.Sample(bare, bare.EntryAt + LandingScoreSequence.BoundaryTurnDuration * .75f).VisibleStep == 1
            && LandingCardHandoff.Sample(bare, bare.PayoutAt).VisibleStep == 1, "The Strike card does not turn once from HIT to CRITICAL and keep it.");
        // A streaked critical: HIT, CRITICAL and STREAK are three different rams, so the card turns twice.
        var streaked = new LandingScoreSequence(new LandingScore(LandingAccuracy.Critical, 20, 0, 1, Array.Empty<LandingContribution>(), 1, 1.5m, 1.5m));
        int streakStep = streaked.Steps.Count - 1;
        Check(streaked.Steps.Count == 3 && Turns(streaked) == 2 && LandingCardHandoff.DurationFor(streaked, streakStep) > 0
            && streaked.Steps[streakStep].Time + LandingCardHandoff.DurationFor(streaked, streakStep) < streaked.Steps[streakStep].LaunchAt,
            "The Strike card does not turn between its CRITICAL and STREAK rams before the streak launches.");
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
        ValidateBubbleRules();
        return checks;
    }

    /// <summary>Bubbles leave only a full tank (a third of the Resistance), more of them the larger the delivered share, deterministically.</summary>
    private static void ValidateBubbleRules()
    {
        Check(LandingTankBubbles.Rate(.32f, 10, 70) == 0 && LandingTankBubbles.Rate(1 / 3f, 10, 70) >= 10 && LandingTankBubbles.Rate(.6f, 10, 70) > LandingTankBubbles.Rate(.4f, 10, 70)
            && LandingTankBubbles.Rate(1, 10, 70) == 70 && LandingTankBubbles.Share(decimal.MaxValue, 1) == 1 && LandingTankBubbles.Share(0, 40) == 0,
            "Bubble rate does not start at a full tank and grow with the delivered share.");
        // One strike of 40 points against three Resistances: below a third (no bubbles), about 40% and all of it.
        var sequence = new LandingScoreSequence(new LandingScore(LandingAccuracy.Hit, 20, 0, 2, new[] { new LandingContribution(1, "Multiply", 0, 2) }, .9, 1));
        var low = new List<LandingTankBubbles.Bubble>(); var mid = new List<LandingTankBubbles.Bubble>(); var high = new List<LandingTankBubbles.Bubble>();
        LandingTankBubbles.Plan(sequence, 200, false, 7, 10, 70, 1.15f, low);
        LandingTankBubbles.Plan(sequence, 100, false, 7, 10, 70, 1.15f, mid);
        LandingTankBubbles.Plan(sequence, 40, false, 7, 10, 70, 1.15f, high);
        Check(low.Count == 0 && mid.Count > 0 && high.Count > mid.Count, "Bubble count does not grow with the share of Resistance the strike takes (" + low.Count + ", " + mid.Count + ", " + high.Count + ").");
        float full = LandingStrikeWater.FullAt(sequence, 100, false), drain = LandingStrikeWater.DrainAt(sequence);
        Check(mid.All(b => b.Spawn >= full && b.Spawn < drain) && full > sequence.Steps[0].ImpactAt, "Bubbles leave the tank before it is full or after it starts to drain.");
        var again = new List<LandingTankBubbles.Bubble>(); LandingTankBubbles.Plan(sequence, 100, false, 7, 10, 70, 1.15f, again);
        Check(again.Count == mid.Count && again.Zip(mid, (a, b) => a.Spawn == b.Spawn && a.Across == b.Across && a.Cell == b.Cell).All(x => x), "The same strike plans a different bubble stream.");
        var reduced = new List<LandingTankBubbles.Bubble>(); LandingTankBubbles.Plan(sequence, 40, true, 7, 10, 70, 1.15f, reduced);
        Check(reduced.Count == 0 && high.Count <= LandingTankBubbles.MaximumBubbles, "Reduced motion still releases bubbles, or the stream is unbounded.");
        Check(LandingTankBubbles.Opacity(0) == 0 && LandingTankBubbles.Opacity(.5f) == 1 && LandingTankBubbles.Opacity(1) == 0 && LandingTankBubbles.Climb(0) == 0 && LandingTankBubbles.Climb(1) == 1
            && LandingTankBubbles.Climb(.5f) < .5f, "Bubbles do not appear at the surface, accelerate upward and fade at the top.");
    }

    /// <summary>The Landing prefab carries the window bar, the sunbeam zone, the fish, the critical marker and their bindings.</summary>
    [MenuItem("Fishing Cards/Validation/Landing Precision Track (Assets)")]
    public static int ValidateAssets()
    {
        checks = 0;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LandingChallengeSetup.PrefabPath);
        var data = new SerializedObject(prefab.GetComponent<TackleLandingPresentation>());
        var track = (RectTransform)data.FindProperty("track").objectReferenceValue;
        var zone = (RectTransform)data.FindProperty("zone").objectReferenceValue;
        var fish = (UnityEngine.UI.Image)data.FindProperty("fishMarker").objectReferenceValue;
        var graphic = zone.GetComponent<LandingZoneGraphic>();
        Check(zone.parent == track && graphic != null && !graphic.raycastTarget, "The zone is not a light shaft on the track.");
        // Continuous: light and warmth rise toward the center in small steps, never a visible jump.
        bool rising = true; float largest = 0;
        for (int i = 1; i <= 100; i++)
        {
            Color a = graphic.ColorAt((i - 1) / 100f), b = graphic.ColorAt(i / 100f);
            rising &= b.a >= a.a && b.grayscale >= a.grayscale;
            largest = Mathf.Max(largest, Mathf.Abs(b.a - a.a), Mathf.Abs(b.grayscale - a.grayscale));
        }
        Check(rising && largest < .03f && graphic.ColorAt(1).a > graphic.ColorAt(0).a * 2 && LandingZoneGraphic.Columns >= 16,
            "The zone's light does not rise smoothly toward its center.");
        Check(fish.rectTransform.parent == track && AssetDatabase.GetAssetPath(fish.sprite) == LandingTrackSetup.FishPath
            && fish.rectTransform.GetSiblingIndex() > zone.GetSiblingIndex(), "The fish is missing or drawn under the zone.");
        var window = track.parent.Find(LandingTrackSetup.WindowName) as RectTransform;
        var windowImage = window == null ? null : window.GetComponent<UnityEngine.UI.Image>();
        Check(windowImage != null && AssetDatabase.GetAssetPath(windowImage.sprite) == LandingTrackSetup.WindowPath && window.GetSiblingIndex() == track.GetSiblingIndex() - 1
            && !windowImage.raycastTarget && window.sizeDelta == LandingTrackSetup.WindowSize && windowImage.sprite.rect.size == LandingTrackSetup.WindowSize
            && Vector2.Distance(LandingTrackSetup.TopLeft(window), LandingTrackSetup.TopLeft(track) + LandingTrackSetup.WindowOffset) < .01f,
            "The window bar is missing, misplaced, scaled, or not directly beneath the track.");
        foreach (string path in new[] { LandingTrackSetup.FishPath, LandingTrackSetup.WindowPath, LandingTrackSetup.BurstPath })
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Check(importer.filterMode == FilterMode.Point && !importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed, "Track art is filtered or compressed: " + path);
        }
        var rush = new SerializedObject(prefab.GetComponent<LandingScoreRush>());
        var marker = (LandingCriticalMarker)rush.FindProperty("criticalMarker").objectReferenceValue;
        Check(marker != null && marker.transform.parent == track.parent && !marker.gameObject.activeSelf, "The critical marker is unbound, inside the track's mask, or showing at rest.");
        var markerData = new SerializedObject(marker);
        var burst = (UnityEngine.UI.Image)markerData.FindProperty("burst").objectReferenceValue;
        var label = (TMPro.TMP_Text)markerData.FindProperty("label").objectReferenceValue;
        Check(markerData.FindProperty("track").objectReferenceValue == track && AssetDatabase.GetAssetPath(burst.sprite) == LandingTrackSetup.BurstPath && label.text == "CRITICAL",
            "The critical marker is not the burst and CRITICAL label on the track.");
        var bubbleLayer = (LandingTankBubbles)rush.FindProperty("bubbles").objectReferenceValue;
        var ceiling = LandingTrackSetup.BubbleCeiling(track.parent); var scoreCard = track.parent.Find("Score collision card");
        Check(bubbleLayer != null && bubbleLayer.transform.parent == track.parent && bubbleLayer.Tank == track && !bubbleLayer.raycastTarget
            && AssetDatabase.GetAssetPath(bubbleLayer.BubbleTexture) == LandingTrackSetup.BubblesPath
            && ((RectTransform)bubbleLayer.transform).anchorMin == Vector2.zero && ((RectTransform)bubbleLayer.transform).anchorMax == Vector2.one
            && (ceiling == null || bubbleLayer.transform.GetSiblingIndex() < ceiling.GetSiblingIndex())
            && (scoreCard == null || bubbleLayer.transform.GetSiblingIndex() > scoreCard.GetSiblingIndex()),
            "Tank bubbles are unbound, do not span the stage, or are not layered above the cards and below the banners.");
        foreach (string retired in new[] { "landing-zone", "perfect-band", "generic-fish", "Strike Needle" })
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
        owner.SetDebugSaveResetPending(true); owner.UseSlotMachineDiscoverForValidation(); Application.runInBackground = true; owner.StartCoroutine(Guarded(Run()));
    }

    private static IEnumerator Run()
    {
        var harbor = UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>(); var owner = harbor.Controller;
        owner.TryPrepareSlotTags(new[] { "Armored", "Predator", "Schooling", "Anchored" }); harbor.TryStartNewRun();
        ((UnityEngine.UI.Button)new SerializedObject(harbor.SlotPreparation).FindProperty("confirm").objectReferenceValue).onClick.Invoke(); BlackMarketChecks.SetSailThroughMarket();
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
        var fish = (RectTransform)data.FindProperty("fish").objectReferenceValue;
        var marker = (LandingCriticalMarker)new SerializedObject(rush).FindProperty("criticalMarker").objectReferenceValue;
        var rushData = new SerializedObject(rush);
        var soundToggle = (UnityEngine.UI.Toggle)rushData.FindProperty("soundToggle").objectReferenceValue;
        bool sound = soundToggle.isOn; var model = owner.Landing;
        try
        {
            soundToggle.SetIsOnWithoutNotify(false);
            Check(Math.Abs(zone.rect.width - track.rect.width * model.ZoneWidth) < .01f && Math.Abs(fish.rect.width - track.rect.width * model.FishWidth) < .01f,
                "The zone or fish is drawn at a different width from scoring.");
            yield return new WaitForSecondsRealtime(.5f); // Let the phase shutter and reveal clear before capturing the idle track.
            presentation.Present(owner); // Same instant as the model read below.
            Check(Math.Abs(fish.anchoredPosition.x - ((float)model.FishPosition - .5f) * track.rect.width) < .5f, "The fish is not where it scores.");
            yield return new WaitForEndOfFrame(); Capture("Track");

            // A critical: the marker pops where the fish struck, and the Strike card's x1.5 is the last ram.
            yield return Strike(owner, d => d < model.CriticalWidth * .3);
            var receipt = owner.LastLandingStrike; var sequence = rush.Sequence;
            Check(receipt.Score.Accuracy == LandingAccuracy.Critical && receipt.Score.Critical == 1.5m && sequence.Steps.Last().SourceId == LandingScoreSequence.CriticalSourceId,
                "A strike in the core did not resolve as a critical with a final x1.5 step.");
            typeof(FishingRunController).GetField("landingFeedbackUntil", Field).SetValue(owner, double.MaxValue);
            yield return Seek(rush, .12f);
            var markerRect = (RectTransform)marker.transform;
            float expectedX = track.localPosition.x + Mathf.Lerp(track.rect.xMin, track.rect.xMax, (float)receipt.FishPosition);
            Check(marker.gameObject.activeSelf && Math.Abs(markerRect.localPosition.x - expectedX) < .5f && marker.GetComponent<CanvasGroup>().alpha > .99f,
                "The critical marker is not showing where the fish struck.");
            Capture("Critical-Marker");
            var critStep = sequence.Steps.Last();
            yield return Seek(rush, critStep.ImpactAt + .06f);
            var bubbles = (LandingTankBubbles)rushData.FindProperty("bubbles").objectReferenceValue;
            bool fills = LandingStrikeWater.FullAt(sequence, receipt.Resistance, false) >= 0;
            Check(fills == (bubbles.Planned.Count > 0) && (!fills || bubbles.Visible > 0), "Bubbles do not rise from the full tank (or rise from one that never filled).");
            Capture("Critical-Step");
            // Just before the slam: the tank is still full and the stream is at its height.
            yield return Seek(rush, sequence.PayoutAt - .02f);
            Check(!fills || (strikeWater(rush).Level == 1 && bubbles.Visible > 0), "The tank does not hold full with bubbles rising until the slam.");
            Capture("Bubbles");
            yield return Seek(rush, sequence.PayoutAt + .03f);
            Capture("Critical-Slam");
            Check(!marker.gameObject.activeSelf, "The critical marker outlived its fade.");
            owner.CompleteLandingFeedback(); yield return null;
            Check(!marker.gameObject.activeSelf, "Skipping left the critical marker behind.");
            Check(bubbles.Planned.Count == 0 && bubbles.Visible == 0, "Skipping left bubbles behind.");

            // A plain hit away from the center (the fish's nearest point outside the core): no marker and no x1.5.
            yield return Strike(owner, d => d - model.FishWidth * .5 > model.CriticalWidth * .5 + .005 && d - model.FishWidth * .5 < model.ZoneWidth * .4);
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

    /// <summary>The score presentation's strike water layer.</summary>
    private static LandingStrikeWater strikeWater(LandingScoreRush rush) => (LandingStrikeWater)new SerializedObject(rush).FindProperty("strikeWater").objectReferenceValue;

    private static IEnumerator Seek(LandingScoreRush rush, float sequenceTime)
    {
        typeof(LandingScoreRush).GetField("started", Field).SetValue(rush, Time.realtimeSinceStartupAsDouble - rush.Timing.ToReal(sequenceTime));
        yield return new WaitForEndOfFrame();
    }

    /// <summary>Strikes through the real controller when the fish's center distance from the zone center satisfies the condition.</summary>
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
