using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Validates trophy size from overkill and the Landing tension layers.
/// - Rules: the size curve and its cap, per-copy values (a duplicate keeps its own size), previews matching commits, and a
///   typical length on every creature.
/// - Assets: the overkill plaque, its value numbers, streak chip and last-cast vignette are bound, hidden and never take the pointer.
/// - Live (fresh comparison Play session): the streak chip stays hidden without the Stormjaw Tuna and shows STREAK 2 with it, the last cast pulses red, and an overkill landing
///   shows the plaque with the value the length adds (and gold value numbers rising off it), names the length in the LANDED header and values the placed copy at its size and catch depth; a quick catch's remaining
///   attempt lamps fly into the plaque one by one, going dark, and the size ends on the final size.
/// The live check never changes the player's save.
/// </summary>
public static class LandingTensionChecks
{
    public const string Output = "Docs/Validation/LandingTension/";
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    public static string Result { get; private set; } = "Not run";
    private static int checks;

    [MenuItem("Fishing Cards/Validation/Landing Tension (Rules)")]
    public static int ValidateRules()
    {
        checks = 0;
        Check(CatchSize.Factor(40, 40) == 1 && CatchSize.Factor(39, 40) == 1 && CatchSize.Factor(60, 40) == 1.25m && CatchSize.Factor(80, 40) == 1.5m
            && CatchSize.Factor(1000, 40) == CatchSize.Maximum && CatchSize.Factor(10, 0) == 1, "The trophy size curve or its cap is wrong.");
        // Attempts left unused also count, so holding back early strikes for one huge final strike never pays: landing on the
        // first of four attempts beats landing the same total on the last.
        Check(CatchSize.Factor(40, 40, 3, 4) == 1.375m && CatchSize.Factor(40, 40, 0, 4) == 1 && CatchSize.Factor(60, 40, 2, 4) == 1.5m
            && CatchSize.Factor(39, 40, 3, 4) == 1 && CatchSize.Factor(40, 40, 9, 4) == 1.5m && CatchSize.Factor(40, 40, 2, 0) == 1
            && CatchSize.Factor(60, 40, 3, 4) > CatchSize.Factor(60, 40, 0, 4), "Attempts left unused do not grow the catch (or are not bounded).");
        Check(CatchSize.Value(7, 1) == 7 && CatchSize.Value(7, 1.5m) == 11 && CatchSize.Value(10, 1.25m) == 13 && CatchSize.Value(9, 5) == 27,
            "A copy's value at its size is not the base scaled and rounded (half away from zero), capped at the maximum.");
        Check(CatchSize.Multiplier(1.625m) == "×1.63", "The size multiplier does not read as ×N.NN.");
        // The value the length adds is the copy's value at its size minus its value at ×1, at the same catch depth.
        Check(CatchSize.LengthBonus(7, 1.5m) == 4 && CatchSize.LengthBonus(7, 1) == 0 && CatchSize.LengthBonus(10, 1.5m, 1.96m) == 29 - 20
            && CatchSize.LengthBonus(0, 3) == 0 && CatchSize.LengthBonus(6, 1.05m) == 0,
            "The value the catch's length adds is not its sized value minus its normal value.");
        // The attempt lamps fly in one after another after the LANDED slam, lengthening only a landing that has lamps left.
        var quick = LandingOutcomeTiming.For(LandingOutcomeKind.Landed, 0, false, 3);
        Check(quick.Lamps == 3 && LandingOutcomeTiming.For(LandingOutcomeKind.Landed).Duration == LandingOutcomeTiming.LandedDuration
            && quick.LampArriveAt(2) + LandingOutcomeTiming.LampHold <= quick.YankAt + .0001f && quick.StampAt == quick.SlamAt
            && Mathf.Approximately(quick.Duration, quick.YankAt + LandingOutcomeTiming.LandedDuration) && quick.Lift(quick.YankAt - .01f) == 0
            && quick.LampsArrived(quick.LampArriveAt(0) - .001f) == 0 && quick.LampsArrived(quick.LampArriveAt(1)) == 2 && quick.LampsArrived(quick.Duration) == 3
            && LandingOutcomeTiming.For(LandingOutcomeKind.Escaped, 2, false, 3).Lamps == 0, "The attempt lamps' schedule is wrong.");
        var cards = AssetDatabase.FindAssets("t:CardDefinition").Select(g => AssetDatabase.LoadAssetAtPath<CardDefinition>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(c => c != null && (c.CardType == CardType.Creature || c.CardType == CardType.ApexEncounter) && !string.IsNullOrEmpty(c.UniqueId)).ToArray();
        var missing = cards.Where(c => c.LengthCm <= 0).Select(c => c.DisplayName).ToArray();
        Check(cards.Length > 0 && missing.Length == 0, "Creatures without a typical length: " + string.Join(", ", missing));
        var sardine = cards.First(c => c.DisplayName == "Sardine");
        Check(CatchSize.LengthCm(sardine, 2) == Mathf.RoundToInt(sardine.LengthCm * 2) && CatchSize.Describe(sardine, 1).EndsWith(" CM"), "The catch length does not scale with its size.");

        // Each copy keeps its own size: a big first catch and a normal duplicate add up, and the preview matches the commit.
        var rig = new RigRuntime();
        Check(rig.TryPreview(sardine, 0, out var preview, out int projected, out _, 1.5m) && projected == CatchSize.Value(sardine.Value, 1.5m) && rig.Members.Length == 0,
            "The placement preview does not value the copy at its size, or changed the rig.");
        Check(rig.TryAcquire(rig.Revision, sardine, 0, out _, out _, 1.5m) && rig.HaulValue == projected, "The committed copy is not worth the previewed value.");
        Check(rig.TryAcquire(rig.Revision, sardine, 0, out bool upgraded, out _) && upgraded && rig.HaulValue == projected + sardine.Value
            && rig.Members[0].BestCatchSize == 1.5f && rig.Members[0].LastCatchSize == 1f, "A duplicate did not add its own (normal) value, or lost the best size.");
        var plain = new RigRuntime(); plain.TryAcquire(plain.Revision, sardine, 0, out _, out _); plain.TryAcquire(plain.Revision, sardine, 0, out _, out _);
        Check(plain.HaulValue == sardine.Value * 2, "Normal-size copies are no longer worth base × copies.");
        // Catch depth: +8% per depth within a biome, ×1.5 for each further biome; it multiplies the copy's value with its size.
        Check(CatchDepth.Factor(1, 0) == 1.08m && CatchDepth.Factor(12, 0) == 1.96m && CatchDepth.Factor(1, 1) == 1.62m && CatchDepth.Factor(0, 0) == 1
            && CatchDepth.Factor(12, 2) == 2.25m * 1.96m && CatchSize.Value(10, 1.5m, 1.96m) == 29 && CatchSize.Value(10, 1, .5m) == 10,
            "The catch depth factor or its effect on a copy's value is wrong.");
        var deep = new RigRuntime();
        Check(deep.TryPreview(sardine, 0, out _, out int deepProjected, out _, 1, 1.96m) && deep.TryAcquire(deep.Revision, sardine, 0, out _, out _, 1, 1.96m)
            && deep.HaulValue == deepProjected && deepProjected == CatchSize.Value(sardine.Value, 1, 1.96m)
            && deep.TryAcquire(deep.Revision, sardine, 0, out _, out _, 1, 1.08m) && deep.HaulValue == deepProjected + CatchSize.Value(sardine.Value, 1, 1.08m),
            "A copy is not valued at its own catch depth, or the preview differs from the commit.");
        return checks;
    }

    [MenuItem("Fishing Cards/Validation/Landing Tension (Assets)")]
    public static int ValidateAssets()
    {
        checks = 0;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LandingChallengeSetup.PrefabPath);
        var tension = prefab.GetComponent<LandingTension>();
        Check(tension != null && new SerializedObject(prefab.GetComponent<TackleLandingPresentation>()).FindProperty("tension").objectReferenceValue == tension,
            "The Landing presentation is not bound to its tension layer.");
        var data = new SerializedObject(tension);
        foreach (string field in new[] { "plaque", "plaqueFace", "plaqueCaption", "plaqueSize", "plaqueLength", "streak", "streakLabel", "vignette", "preferences", "sound" })
            Check(data.FindProperty(field).objectReferenceValue != null, "Landing tension field is unbound: " + field);
        var plaque = (CanvasGroup)data.FindProperty("plaque").objectReferenceValue; var streak = (CanvasGroup)data.FindProperty("streak").objectReferenceValue;
        var vignette = (UnityEngine.UI.Image)data.FindProperty("vignette").objectReferenceValue;
        Check(plaque.alpha == 0 && !plaque.blocksRaycasts && streak.alpha == 0 && !streak.blocksRaycasts && vignette.color.a == 0 && !vignette.raycastTarget
            && vignette.transform.GetSiblingIndex() == vignette.transform.parent.childCount - 1, "A tension layer is visible, takes the pointer, or the vignette is not on top.");
        Check(((TextureImporter)AssetImporter.GetAtPath(LandingTensionSetup.VignettePath)).filterMode == FilterMode.Bilinear, "The vignette is not filtered smoothly.");
        // The overkill strip draws its own riveted art, 9-sliced at the ends and at half its pixels so it is never stretched.
        var stripArt = ((Component)data.FindProperty("plaqueFace").objectReferenceValue).transform.Find("Strip")?.GetComponent<UnityEngine.UI.Image>();
        Check(stripArt != null && AssetDatabase.GetAssetPath(stripArt.sprite) == LandingTensionSetup.StripArtPath && stripArt.type == UnityEngine.UI.Image.Type.Sliced
            && stripArt.pixelsPerUnitMultiplier == 2 && stripArt.sprite.border.x > 0 && stripArt.sprite.border.z > 0 && !stripArt.raycastTarget,
            "The overkill strip does not draw its own 9-sliced art at half scale, or takes the pointer.");
        var pool = data.FindProperty("projectiles"); var trail = data.FindProperty("trail");
        var lampSprite = (Sprite)new SerializedObject(prefab.GetComponent<TackleLandingPresentation>()).FindProperty("lampOn").objectReferenceValue;
        bool Spark(SerializedProperty list, int i) => list.GetArrayElementAtIndex(i).objectReferenceValue is UnityEngine.UI.Image p && !p.enabled && !p.raycastTarget
            && p.sprite != null && AssetDatabase.GetAssetPath(p.sprite) == LandingTensionSetup.SparkPath && p.sprite != lampSprite
            && p.material != null && p.material.shader.name == "Deepwater/UI Light";
        Check(pool.arraySize == LandingTensionSetup.ProjectilePool && trail.arraySize == LandingTensionSetup.ProjectilePool * LandingTensionSetup.TrailLength
            && Enumerable.Range(0, pool.arraySize).All(i => Spark(pool, i)) && Enumerable.Range(0, trail.arraySize).All(i => Spark(trail, i)),
            "The lamp sparks (or their trails) are missing, visible, take the pointer, reuse the lamp sprite or do not glow.");
        var pops = data.FindProperty("valuePops");
        Check(pops.arraySize == LandingTensionSetup.ValuePopPool && Enumerable.Range(0, pops.arraySize).All(i =>
                pops.GetArrayElementAtIndex(i).objectReferenceValue is TMPro.TMP_Text t && !t.enabled && !t.raycastTarget && t.transform.IsChildOf(plaque.transform)
                && AssetDatabase.GetAssetPath(t.fontSharedMaterial) == LandingDamageNumbersSetup.OutlinePath),
            "The value numbers are missing, visible, take the pointer, do not hide with the plaque, or lack the dark outline.");
        return checks;
    }

    // ------------------------------------------------------------------------------------------------------------- live
    [MenuItem("Fishing Cards/Validation/Landing Tension (Live)")]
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

    private static IEnumerator Run()
    {
        var harbor = UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>(); var owner = harbor.Controller;
        harbor.TryStartNewRun(); BlackMarketChecks.SetSailThroughMarket(); yield return null;
        yield return Ready(owner);
        var node = owner.DescentMap.Reachable().First();
        Check(owner.TryChooseDescentNode(owner.DescentMap.Revision, node.Index), "Could not start an encounter.");
        owner.CompleteLandingReveal(); yield return null;
        var model = owner.Landing; var creature = owner.CurrentEncounter;
        var view = UnityEngine.Object.FindAnyObjectByType<TackleLandingPresentation>();
        var tension = view.GetComponent<LandingTension>();
        var message = (TMPro.TMP_Text)new SerializedObject(view).FindProperty("message").objectReferenceValue;
        var resistance = typeof(LandingChallengeRuntime).GetProperty("Resistance");
        var attempts = typeof(LandingChallengeRuntime).GetProperty("AttemptsRemaining");

        // Streak: two successful strikes in a row (Resistance held out of reach). The expedition's empty rig has no streak
        // ability, so the chip stays hidden; once the encounter's rig holds the Stormjaw Tuna it shows STREAK 2.
        resistance.SetValue(model, 100000m);
        for (int i = 0; i < 2; i++) { yield return Strike(owner); yield return Settle(owner); }
        yield return null;
        var chip = (CanvasGroup)new SerializedObject(tension).FindProperty("streak").objectReferenceValue;
        Check(tension.Streak == 2 && !model.StreakMatters && chip.alpha == 0, "The streak chip showed without the Stormjaw Tuna in the rig.");
        var tunaRig = new RigRuntime();
        Check(tunaRig.TryAcquire(tunaRig.Revision, AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Cards/Stormjaw Tuna.asset"), 0, out _, out _), "Could not seed the Stormjaw Tuna.");
        typeof(LandingChallengeRuntime).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(model, Array.AsReadOnly(tunaRig.SnapshotForLanding(out _, out _)));
        yield return null; yield return null;
        Check(model.StreakMatters && chip.alpha == 1
            && ((TMPro.TMP_Text)new SerializedObject(tension).FindProperty("streakLabel").objectReferenceValue).text == "STREAK 2",
            "Two successful strikes did not show a STREAK 2 chip.");
        yield return new WaitForEndOfFrame(); Capture("Streak");

        // Last cast: with one attempt left the edges pulse red and the message says so.
        attempts.SetValue(model, 1); yield return null; yield return null;
        var vignette = (UnityEngine.UI.Image)new SerializedObject(tension).FindProperty("vignette").objectReferenceValue;
        Check(tension.LastCast && vignette.color.a > 0 && message.text.StartsWith("LAST CAST"), "The final attempt does not build last-cast tension.");
        yield return new WaitForEndOfFrame(); Capture("LastCast");

        // Overkill: the landing strike passes a tiny Resistance far over, so the catch comes out at the maximum size.
        resistance.SetValue(model, 1m);
        yield return Strike(owner);
        Check(model.State == LandingChallengeState.Succeeded && owner.PendingCatchSize == CatchSize.Maximum, "An overkill landing did not reach the maximum trophy size.");
        double deadline = Time.realtimeSinceStartupAsDouble + 10;
        while (!tension.PlaqueShowing && owner.LandingFeedbackPending && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
        Check(tension.PlaqueShowing && tension.ShownSize > 1 && !tension.LastCast && vignette.color.a == 0, "The overkill plaque did not appear (or the last-cast edges stayed).");
        bool sawPop = false;
        bool popCaptured = false;
        while (owner.LandingFeedbackPending && Time.realtimeSinceStartupAsDouble < deadline)
        {
            sawPop |= tension.ValuePopsShown > 0;
            if (tension.ValuePopRising && !popCaptured) { popCaptured = true; yield return new WaitForSecondsRealtime(.15f); yield return new WaitForEndOfFrame(); Capture("ValueRising"); }
            yield return null;
        }
        yield return new WaitForSecondsRealtime(.5f);
        sawPop |= tension.ValuePopsShown > 0;
        int maxBonus = CatchSize.LengthBonus(creature.Value, CatchSize.Maximum, owner.PendingCatchDepthFactor);
        var lengthLine = (TMPro.TMP_Text)new SerializedObject(tension).FindProperty("plaqueLength").objectReferenceValue;
        Check(maxBonus > 0 && tension.ShownValueBonus == maxBonus && lengthLine.text.Contains("+" + maxBonus + " VALUE")
            && (LandingScoreRush.ReducedMotionPreferred || sawPop),
            "The plaque does not show the value the length adds (" + tension.ShownValueBonus + " of " + maxBonus + "), or no value number rose.");
        var header = (TMPro.TMP_Text)new SerializedObject(view).FindProperty("creature").objectReferenceValue;
        Check(header.text.Contains(" LANDED") && header.text.EndsWith(CatchSize.Describe(creature, CatchSize.Maximum)) && tension.ShownSize == CatchSize.Maximum,
            "The LANDED header does not tell the catch's length, or the plaque does not end on the final size.");
        yield return new WaitForEndOfFrame(); Capture("Overkill");
        owner.CompleteLandingOutcome(); yield return null; yield return Ready(owner);
        decimal depthFactor = owner.PendingCatchDepthFactor;
        Check(depthFactor == CatchDepth.Factor(node.Row + 1, 0), "The catch is not valued for the depth it was caught at.");
        if (owner.AwaitingRigPlacement) Check(owner.TryCommitRigPlacement(owner.BuildOccurrence, owner.Rig.Revision, 0), "Could not place the oversized catch.");
        var member = owner.Rig.FindSpecies(creature.UniqueId);
        Check(member != null && member.AccumulatedBaseValue == CatchSize.Value(creature.Value, CatchSize.Maximum, depthFactor) && member.BestCatchSize == (float)CatchSize.Maximum,
            "The placed copy is not valued at its trophy size and catch depth.");
        yield return Settle(owner);
        if (owner.RigAcquisitionFeedbackVisible) owner.CompleteRigAcquisitionFeedback(owner.LastRigAcquisition.Occurrence);

        // Quick catch: landed on the first strike with three lamps left. The plaque starts at the overkill alone; before the
        // LANDED yank and slam the three lamps fly in one by one (each going dark), and the size ends on the catch's final size.
        yield return Ready(owner);
        var next = owner.DescentMap.Reachable().First(n => n.Guarantee.Kind != DescentEncounterKind.Apex);
        Check(owner.TryChooseDescentNode(owner.DescentMap.Revision, next.Index), "Could not start a second encounter.");
        owner.CompleteLandingReveal(); yield return null;
        model = owner.Landing; creature = owner.CurrentEncounter;
        resistance.SetValue(model, 25m);
        yield return Strike(owner);
        Check(model.State == LandingChallengeState.Succeeded && model.AttemptsRemaining == model.InitialAttempts - 1, "The quick-catch fixture did not land on the first strike.");
        decimal overkillOnly = CatchSize.Factor(model.Points, model.Resistance), final = owner.PendingCatchSize;
        Check(final > overkillOnly && final == CatchSize.Factor(model.Points, model.Resistance, model.AttemptsRemaining, model.InitialAttempts),
            "The catch's final size does not add the attempts left.");
        deadline = Time.realtimeSinceStartupAsDouble + 10;
        while (owner.LandingFeedbackPending && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
        yield return null;
        Check(tension.PlaqueShowing && tension.ShownSize == overkillOnly && tension.LampsArrived == 0, "Before the lamps fly, the plaque does not show the overkill size alone.");
        // The Landing screen closes for Build as the beat ends (which resets the layer), so the last values seen during it count.
        var viewData = new SerializedObject(view);
        var lampOff = (Sprite)viewData.FindProperty("lampOff").objectReferenceValue;
        var lampContent = (RectTransform)viewData.FindProperty("lampContent").objectReferenceValue;
        bool sawFlight = false, sawSpent = false, lampDarkInFlight = true, captured = false, flewAfterStamp = false, stampBeforeAll = false; decimal lastSize = 1; int lastArrived = 0, lastBonus = 0;
        var stamp = (LandingRarityBanner)new SerializedObject(UnityEngine.Object.FindAnyObjectByType<LandingOutcome>()).FindProperty("banner").objectReferenceValue;
        while (owner.LandingOutcomePending && Time.realtimeSinceStartupAsDouble < deadline)
        {
            sawFlight |= tension.ProjectileFlying; sawSpent |= tension.LampSpent(model.AttemptsRemaining - 1);
            // The LANDED banner comes only after every lamp has reached the size.
            bool stamped = stamp != null && stamp.IsShowing;
            flewAfterStamp |= stamped && tension.ProjectileFlying; stampBeforeAll |= stamped && tension.LampsArrived < model.AttemptsRemaining;
            if (tension.isActiveAndEnabled && tension.PlaqueShowing) { lastSize = tension.ShownSize; lastArrived = tension.LampsArrived; lastBonus = tension.ShownValueBonus; }
            if (tension.ProjectileFlying)
            {
                // The lamp stays in its slot and goes dark like a spent attempt while its spark flies.
                var firing = lampContent.GetComponentsInChildren<UnityEngine.UI.Image>().Where(i => i.gameObject.activeSelf).ElementAtOrDefault(model.AttemptsRemaining - 1);
                lampDarkInFlight &= firing != null && firing.sprite == lampOff;
            }
            if (tension.ProjectileFlying && !captured)
            {
                captured = true; yield return new WaitForSecondsRealtime(.12f); yield return new WaitForEndOfFrame(); Capture("LampsFlying");
            }
            yield return null;
        }
        Check(LandingScoreRush.ReducedMotionPreferred || sawFlight && lampDarkInFlight, "No spark flew into the plaque, or its lamp did not go dark while it flew.");
        Check(!flewAfterStamp && !stampBeforeAll, "The LANDED banner stamped before every attempt lamp had reached the size.");
        Check(sawSpent && lastSize == final && lastArrived == model.AttemptsRemaining,
            "The lamps did not go dark as they fired, or the plaque did not end on the final size (" + lastSize + " of " + final + ", " + lastArrived + " lamps, spent seen " + sawSpent + ", spent " + string.Join(",", Enumerable.Range(0, 5).Where(tension.LampSpent)) + ").");
        Check(lastBonus == CatchSize.LengthBonus(creature.Value, final, owner.PendingCatchDepthFactor),
            "The plaque's value gain did not follow the lamps to the catch's final size.");

        Result = "PASSED " + checks + " checks";
        File.WriteAllText(Output + "LiveVerification.json", "{\"passed\":true,\"checks\":" + checks + ",\"creature\":\"" + creature.DisplayName + "\",\"timeUtc\":\"" + DateTime.UtcNow.ToString("o") + "\"}");
        Debug.Log("Landing tension live check " + Result);
    }

    /// <summary>Strikes once with the fish in the critical core, as a skilled player would.</summary>
    private static IEnumerator Strike(FishingRunController owner)
    {
        var model = owner.Landing; long revision = model.Revision; double deadline = Time.realtimeSinceStartupAsDouble + 30;
        while (model.Revision == revision && Time.realtimeSinceStartupAsDouble < deadline)
        {
            if (!owner.LandingFeedbackPending) model.AdvanceTo(Time.realtimeSinceStartupAsDouble);
            if (model.CanStrike && Math.Abs(model.FishPosition - model.ZonePosition) < model.CriticalWidth * .3) owner.TryStrikeLanding(model.Occurrence, model.Revision);
            yield return null;
        }
        Check(model.Revision != revision, "The strike fixture never found the zone.");
    }

    /// <summary>Lets the strike's score feedback finish (skipped, so the next strike can follow).</summary>
    private static IEnumerator Settle(FishingRunController owner) { yield return null; owner.CompleteLandingFeedback(); yield return null; }

    private static IEnumerator Ready(FishingRunController owner)
    {
        var ready = typeof(FishingRunController).GetProperty("CoreActionInputReady", Private);
        double deadline = Time.realtimeSinceStartupAsDouble + 15;
        while (!(bool)ready.GetValue(owner) && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
        Check((bool)ready.GetValue(owner), "The controller never became ready for input.");
    }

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
                Debug.LogError("Landing tension check failed: " + inner); yield break;
            }
            if (current is IEnumerator nested) stack.Push(nested); else yield return current;
        }
    }

    private static void Check(bool valid, string message) { if (!valid) throw new InvalidOperationException(message); checks++; }
}
