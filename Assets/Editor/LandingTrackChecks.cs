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

    /// <summary>The critical float plunks, is pulled under first, bobs back past rest and settles on the art's pixel grid;
    /// ripples leave at the plunk and later pushes, spread, fade and shrink; reduced motion holds a still float in one ring.</summary>
    private static void ValidateFloatMotion()
    {
        const float step = 1 / 240f;
        float lowest = 0, highestAfter = 0, lowestAt = 0;
        bool grid = true;
        for (float age = 0; age < LandingCriticalMarker.FadeAt + LandingCriticalMarker.FadeSeconds; age += step)
        {
            float bob = LandingCriticalMarker.Bob(age, false);
            grid &= Mathf.Approximately(bob % LandingRippleGraphic.Cell, 0);
            if (bob < lowest) { lowest = bob; lowestAt = age; }
            if (age > lowestAt && lowestAt > 0) highestAfter = Mathf.Max(highestAfter, bob);
        }
        Check(LandingCriticalMarker.Bob(0, false) == LandingCriticalMarker.Lift && LandingCriticalMarker.Bob(LandingCriticalMarker.DropSeconds, false) == 0,
            "The float does not drop onto the water.");
        Check(lowest <= -LandingCriticalMarker.SinkDepth * .6f && lowestAt < LandingCriticalMarker.DropSeconds + LandingCriticalMarker.BobPeriod * .5f,
            "The float is not pulled under first (" + lowest + " at " + lowestAt + ").");
        Check(highestAfter > 0 && highestAfter < -lowest, "The float does not bob back above rest with a smaller swing.");
        Check(Mathf.Abs(LandingCriticalMarker.Bob(LandingCriticalMarker.FadeAt, false)) <= 2, "The float has not settled before it fades.");
        Check(grid, "The float leaves its two-pixel grid.");
        Check(LandingCriticalMarker.Bob(.2f, true) == 0, "The float moves under reduced motion.");
        Check(LandingCriticalMarker.Ripple(LandingCriticalMarker.DropSeconds + .01f, 0, false, out float r0, out float a0) && r0 < 16 && a0 > .9f
            && !LandingCriticalMarker.Ripple(LandingCriticalMarker.DropSeconds - .01f, 0, false, out _, out _),
            "The first ripple does not start small and bright when the float hits the water.");
        Check(LandingCriticalMarker.Ripple(LandingCriticalMarker.DropSeconds + .6f, 0, false, out float r1, out float a1) && r1 > 50 && a1 < a0,
            "Ripples do not spread and fade.");
        Check(!LandingCriticalMarker.Ripple(LandingCriticalMarker.RippleStart(0) + LandingCriticalMarker.RippleSeconds, 0, false, out _, out _),
            "A ripple outlives its life.");
        Check(LandingCriticalMarker.Ripple(LandingCriticalMarker.RippleStart(1) + .3f, 1, false, out float later, out float laterA)
            && LandingCriticalMarker.Ripple(LandingCriticalMarker.RippleStart(0) + .3f, 0, false, out float first, out float firstA) && later < first && laterA < firstA,
            "Later ripples are not smaller and fainter.");
        Check(LandingCriticalMarker.Ripple(.5f, 0, true, out float still, out _) && still == LandingCriticalMarker.ReducedRippleRadius
            && !LandingCriticalMarker.Ripple(1f, 1, true, out _, out _), "Reduced motion does not hold one still ring.");
        var cells = new System.Collections.Generic.HashSet<Vector2Int>();
        LandingRippleGraphic.Rasterize(40, LandingRippleGraphic.Half.Far, cells); int far = cells.Count; bool farUp = cells.All(c => c.y >= 0);
        LandingRippleGraphic.Rasterize(40, LandingRippleGraphic.Half.Near, cells); bool nearDown = cells.All(c => c.y < 0);
        Check(far > 20 && cells.Count > 20 && farUp && nearDown && cells.Max(c => c.x) >= 18 && cells.Max(c => c.x) <= 20 && cells.Min(c => c.x) >= -20,
            "Ripple rings are not split at the water line into a far and a near half on the pixel grid.");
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
        // The fish swims head first: it turns with its direction of travel and keeps its facing while it holds still.
        Check(!TackleLandingPresentation.FishFacesLeft(double.NaN, .5, false) && TackleLandingPresentation.FishFacesLeft(.5, .4, false)
            && !TackleLandingPresentation.FishFacesLeft(.4, .45, true) && TackleLandingPresentation.FishFacesLeft(.4, .4, true)
            && !TackleLandingPresentation.FishFacesLeft(.4, .4, false), "The fish does not face the way it swims.");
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
        // The CRITICAL plate flips up on its hinges past upright, settles, holds, and folds flat as the marker fades.
        Check(LandingCriticalMarker.Flip(0, false) == 0 && Mathf.Approximately(LandingCriticalMarker.Flip(LandingCriticalMarker.FlipSeconds, false), LandingCriticalMarker.FlipOvershoot)
            && LandingCriticalMarker.FlipOvershoot > 1 && Mathf.Approximately(LandingCriticalMarker.Flip(LandingCriticalMarker.SettleSeconds + .01f, false), 1)
            && LandingCriticalMarker.Flip(LandingCriticalMarker.FadeAt - .01f, false) == 1 && LandingCriticalMarker.Flip(LandingCriticalMarker.FadeAt + LandingCriticalMarker.FoldSeconds, false) < .001f
            && LandingCriticalMarker.FoldSeconds < LandingCriticalMarker.FadeSeconds
            && LandingCriticalMarker.Flip(.01f, true) == 1 && LandingCriticalMarker.Flip(LandingCriticalMarker.FadeAt + .1f, true) == 1,
            "The CRITICAL plate does not flip up, settle and fold down, or moves under reduced motion.");
        // It is centred on the strike zone (not the float), but slides inward near the track's ends so it never overhangs them.
        Check(LandingCriticalMarker.CaptionOffset(0, 0, -400, 400, 141) == 0 && LandingCriticalMarker.CaptionOffset(20, -10, -400, 400, 141) == 30
            && LandingCriticalMarker.CaptionOffset(-390, -385, -400, 400, 141) == 126 && LandingCriticalMarker.CaptionOffset(395, 380, -400, 400, 141) == -121
            && LandingCriticalMarker.CaptionOffset(50, 60, -100, 100, 141) == -60,
            "The CRITICAL plate is not centred on the strike zone, or overhangs the track's ends.");
        ValidateFloatMotion();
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
        foreach (string path in new[] { LandingTrackSetup.FishPath, LandingTrackSetup.WindowPath, LandingTrackSetup.FloatPath })
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Check(importer.filterMode == FilterMode.Point && !importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed, "Track art is filtered or compressed: " + path);
        }
        var rush = new SerializedObject(prefab.GetComponent<LandingScoreRush>());
        var marker = (LandingCriticalMarker)rush.FindProperty("criticalMarker").objectReferenceValue;
        Check(marker != null && marker.transform.parent == track.parent && !marker.gameObject.activeSelf, "The critical marker is unbound, inside the track's mask, or showing at rest.");
        var markerData = new SerializedObject(marker);
        var floatRect = (RectTransform)markerData.FindProperty("floatImage").objectReferenceValue;
        var floatImage = floatRect == null ? null : floatRect.GetComponent<UnityEngine.UI.Image>();
        var label = (TMPro.TMP_Text)markerData.FindProperty("label").objectReferenceValue;
        var farRipples = (LandingRippleGraphic)markerData.FindProperty("farRipples").objectReferenceValue;
        var nearRipples = (LandingRippleGraphic)markerData.FindProperty("nearRipples").objectReferenceValue;
        Check(markerData.FindProperty("track").objectReferenceValue == track && floatImage != null && AssetDatabase.GetAssetPath(floatImage.sprite) == LandingTrackSetup.FloatPath
            && floatRect.sizeDelta == floatImage.sprite.rect.size * LandingTrackSetup.FloatScale && markerData.FindProperty("floatRest").vector2Value == floatRect.anchoredPosition
            && label != null && label.text == "CRITICAL" && marker.transform.Find("Burst") == null && marker.transform.Find("Label") == null,
            "The critical marker is not the float and CRITICAL caption on the track (or the retired floating label remains).");
        var caption = (RectTransform)markerData.FindProperty("caption").objectReferenceValue;
        var plate = caption == null ? null : caption.GetComponent<UnityEngine.UI.Image>();
        var plateImporter = (TextureImporter)AssetImporter.GetAtPath(LandingTrackSetup.CaptionPath);
        Check(caption != null && caption.parent == marker.transform && label.transform.parent == caption && plate != null && !plate.raycastTarget && !label.raycastTarget
            && AssetDatabase.GetAssetPath(plate.sprite) == LandingTrackSetup.CaptionPath && plate.sprite.rect.size == LandingTrackSetup.CaptionSize * 2
            && caption.sizeDelta == LandingTrackSetup.CaptionSize && Mathf.Approximately(caption.pivot.y, LandingTrackSetup.CaptionHinge) && caption.localScale == Vector3.one
            && Mathf.Approximately(caption.anchoredPosition.y, track.rect.height / 2 + LandingTrackSetup.WindowOffset.y - LandingTrackSetup.CaptionOverlap)
            && plateImporter.filterMode == FilterMode.Bilinear && !plateImporter.mipmapEnabled && plateImporter.textureCompression == TextureImporterCompression.Uncompressed
            && label.color == LandingTrackSetup.CaptionInk && label.fontSize == LandingTrackSetup.CaptionFontSize,
            "The CRITICAL caption is not the brass plate (smooth, uncompressed) hinged on the window's top edge with dark lettering.");
        var clip = floatRect == null ? null : floatRect.parent as RectTransform;
        Check(clip != null && clip.GetComponent<UnityEngine.UI.RectMask2D>() != null && clip.pivot.y == 0 && clip.anchoredPosition.y == LandingTrackSetup.Waterline,
            "The float is not clipped at the water line.");
        Check(farRipples != null && nearRipples != null && farRipples.Layer == LandingRippleGraphic.Half.Far && nearRipples.Layer == LandingRippleGraphic.Half.Near
            && !farRipples.raycastTarget && !nearRipples.raycastTarget && farRipples.transform.parent == marker.transform && nearRipples.transform.parent == marker.transform
            && farRipples.transform.GetSiblingIndex() < clip.GetSiblingIndex() && clip.GetSiblingIndex() < nearRipples.transform.GetSiblingIndex()
            && caption != null && nearRipples.transform.GetSiblingIndex() < caption.GetSiblingIndex(),
            "Ripples are unbound, intercept input, or are not layered far half, float, near half, caption.");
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
        owner.SetDebugSaveResetPending(true); Application.runInBackground = true; owner.StartCoroutine(Guarded(Run()));
    }

    private static IEnumerator Run()
    {
        var harbor = UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>(); var owner = harbor.Controller;
        harbor.TryStartNewRun();
        BlackMarketChecks.SetSailThroughMarket();
        yield return null;
        foreach (string name in new[] { "Sardine", "Cuttlefish" })
            Check(owner.Rig.TryAcquire(owner.Rig.Revision, Card(name), owner.Rig.Members.Length, out _, out _), "Could not seed the rig fixture.");
        RigBuildingSceneChecks.ForceNextCreature(owner, Card("Cod"));
        yield return RigBuildingSceneChecks.Enter(owner);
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
            // The fish faces the way it swims: watch it travel both ways across the track.
            bool sawLeft = false, sawRight = false; double previous = model.FishPosition, watchUntil = Time.realtimeSinceStartupAsDouble + 6;
            while (!(sawLeft && sawRight) && Time.realtimeSinceStartupAsDouble < watchUntil)
            {
                yield return null;
                double now = model.FishPosition;
                if (now < previous - 1e-6) sawLeft |= fish.localScale.x < 0;
                else if (now > previous + 1e-6) sawRight |= fish.localScale.x > 0;
                previous = now;
            }
            Check(sawLeft && sawRight, "The fish did not face left swimming left and right swimming right.");

            // A critical: the marker pops where the fish struck, and the Strike card's critical multiplier is the last ram.
            yield return Strike(owner, d => d < model.CriticalWidth * .3);
            var receipt = owner.LastLandingStrike; var sequence = rush.Sequence;
            Check(receipt.Score.Accuracy == LandingAccuracy.Critical && receipt.Score.Critical == model.CriticalMultiplier && model.CriticalMultiplier > 1 && sequence.Steps.Last().SourceId == LandingScoreSequence.CriticalSourceId,
                "A strike in the core did not resolve as a critical with a final critical-multiplier step.");
            typeof(FishingRunController).GetField("landingFeedbackUntil", Field).SetValue(owner, double.MaxValue);
            yield return Seek(rush, .12f);
            var markerRect = (RectTransform)marker.transform;
            float expectedX = track.localPosition.x + Mathf.Lerp(track.rect.xMin, track.rect.xMax, (float)receipt.FishPosition);
            Check(marker.gameObject.activeSelf && Math.Abs(markerRect.localPosition.x - expectedX) < .5f && marker.GetComponent<CanvasGroup>().alpha > .99f,
                "The critical marker is not showing where the fish struck.");
            var floatMoving = (RectTransform)new SerializedObject(marker).FindProperty("floatImage").objectReferenceValue;
            var near = (LandingRippleGraphic)new SerializedObject(marker).FindProperty("nearRipples").objectReferenceValue;
            // Mid-plunge (a frame either side still reads as deep under): the float is well below its resting line in its ripple.
            Check(floatMoving.anchoredPosition.y - new SerializedObject(marker).FindProperty("floatRest").vector2Value.y <= -8
                && near.Rings.Count > 0, "The float is not plunging in its ripples on the presentation clock.");
            Capture("Critical-Marker");
            // Later, the first ripple has spread wide around the float in both its far and near halves.
            yield return Seek(rush, .42f);
            var far = (LandingRippleGraphic)new SerializedObject(marker).FindProperty("farRipples").objectReferenceValue;
            Check(marker.gameObject.activeSelf && near.Rings.Count > 0 && near.Rings[0].x > 40 && far.Rings.Count == near.Rings.Count,
                "The float's ripple has not spread around it.");
            Capture("Critical-Ripples");
            // By then the CRITICAL plate stands upright on its hinges, centred on the strike zone's centre at the strike (the zone
            // keeps moving afterwards), inside the track's ends.
            var plateRect = (RectTransform)new SerializedObject(marker).FindProperty("caption").objectReferenceValue;
            float plateCentre = markerRect.localPosition.x + plateRect.anchoredPosition.x - track.localPosition.x;
            float half = plateRect.rect.width / 2;
            float zoneCentre = Mathf.Clamp(Mathf.Lerp(track.rect.xMin, track.rect.xMax, (float)receipt.ZonePosition), track.rect.xMin + half, track.rect.xMax - half);
            Check(receipt.ZonePosition > 0 && Mathf.Approximately(plateRect.localScale.y, 1) && Math.Abs(plateCentre - zoneCentre) < .5f
                && plateCentre - half >= track.rect.xMin - .5f && plateCentre + half <= track.rect.xMax + .5f,
                "The CRITICAL plate is not standing centred on the strike zone inside the track.");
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
