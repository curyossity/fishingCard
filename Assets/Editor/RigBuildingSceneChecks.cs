using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Verifies the real Navigate/Land/Build/Upgrade loop, native placement UI and complete failure payout with persistence disabled.</summary>
public static class RigBuildingSceneChecks
{
    public const string Output = "Docs/Validation/RigBuilding/";
    private static string outputDirectory = Output;
    public static string Result { get; private set; } = "Not run";
    private static int checks;
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Starts the coroutine in a fresh comparison Play session; it never writes player progression.</summary>
    public static void Begin(string output = null)
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter a fresh comparison Play session.");
        var controller = UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>().Controller;
        controller.SetDebugSaveResetPending(true); Application.runInBackground = true;
        outputDirectory = string.IsNullOrWhiteSpace(output) ? Output : output.TrimEnd('/', '\\') + "/";
        checks = 0; Result = "Running"; controller.StartCoroutine(Run());
    }

    /// <summary>Exercises actual strike and button commands, including duplicate upgrades with no extra confirmation.</summary>
    private static IEnumerator Run()
    {
        Directory.CreateDirectory(outputDirectory);
        var harbor = UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>(); var controller = harbor.Controller;
        Check(!controller.RunActive, "Expected fresh Harbor.");
        harbor.TryStartNewRun(); BlackMarketChecks.SetSailThroughMarket();
        yield return null;
        yield return Enter(controller);
        var first = controller.CurrentEncounter;
        Check(controller.CatchChain.Length == 0, "Run did not begin with an empty rig.");
        yield return Land(controller, true);
        var build = UnityEngine.Object.FindAnyObjectByType<RigBuildingView>();
        Check(build != null && build.gameObject.activeInHierarchy && controller.AwaitingRigPlacement, "Successful Landing did not show Build.");
        Check(!UnityEngine.Object.FindAnyObjectByType<LandingChallengeView>(FindObjectsInactive.Include).gameObject.activeInHierarchy
            && !UnityEngine.Object.FindAnyObjectByType<DescentMapView>(FindObjectsInactive.Include).gameObject.activeInHierarchy, "Phases overlap.");
        Check(controller.CatchChain.Length == 0, "New species attached before placement.");
        Capture(build, "First-Species.png");
        var data = new SerializedObject(build); var commit = (UnityEngine.UI.Button)data.FindProperty("commit").objectReferenceValue;
        Check(commit.interactable, "First insertion is not selectable.");
        var pointer = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null,
            ((RectTransform)commit.transform).TransformPoint(((RectTransform)commit.transform).rect.center)) };
        TacklePhaseTransitionChecks.Settle(); // At-rest layout check; skip the cosmetic phase transition.
        var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer, hits);
        Check(hits.Count > 0 && ExecuteEvents.GetEventHandler<UnityEngine.UI.Button>(hits[0].gameObject) == commit.gameObject, "Placement button is blocked.");
        long occurrence = controller.BuildOccurrence, revision = controller.Rig.Revision;
        commit.onClick.Invoke(); yield return null;
        Check(controller.CatchChain.Length == 1 && controller.CatchChain[0].Definition == first && controller.CatchChain[0].Level == 1, "Placement failed.");
        Check(controller.RigPlacementFeedbackVisible&&build.gameObject.activeInHierarchy&&!TryChooseFirstNode(controller),"Placement feedback is absent or fails to gate the next encounter.");
        yield return WaitAcquisitionFeedback(controller);
        Check(controller.AwaitingRouteChoice && !controller.AwaitingRigPlacement && !build.gameObject.activeInHierarchy, "Placement did not automatically continue to the map.");
        // A landed copy's sale value scales with its catch size and depth, so compare against the haul it actually produced.
        int placedHaul = controller.Rig.HaulValue;
        Check(placedHaul > 0 && !controller.TryCommitRigPlacement(occurrence, revision, 0) && controller.Rig.HaulValue == placedHaul, "Stale placement acquired twice.");

        ForceNextCreature(controller, first); yield return Enter(controller); yield return Land(controller, true); yield return null;
        Check(controller.CatchChain.Length == 1 && controller.CatchChain[0].Level == 2 && controller.CatchChain[0].CopiesCollected == 2, "Duplicate did not automatically upgrade.");
        Check(controller.AwaitingRouteChoice && !controller.AwaitingRigPlacement && controller.Rig.HaulValue > placedHaul, "Duplicate required confirmation or lost sale value.");
        Check(!controller.TryChooseEncounterRole(EncounterEffectChoice.Bait) && !controller.TryDescend() && !controller.TrySurface(), "Removed role/Descend/Surface commands remain active.");
        var pool = AssetDatabase.FindAssets("t:CardDefinition", new[] { "Assets/Cards" })
            .Select(g => AssetDatabase.LoadAssetAtPath<CardDefinition>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(c => c.CardType == CardType.Creature && c != first).ToArray();
        var next = pool.First(c => c.IsAvailableInBiome(controller.CurrentBiome.BiomeId));
        ForceNextCreature(controller, next); yield return Enter(controller); yield return Land(controller, true);
        Check(controller.AwaitingRigPlacement && controller.CatchChain.Length == 1, "New species bypassed placement.");
        build = UnityEngine.Object.FindAnyObjectByType<RigBuildingView>();
        var originalIds = controller.CatchChain.Select(m => m.InstanceId).ToArray(); int value = controller.Rig.HaulValue;
        var gapContent = (RectTransform)new SerializedObject(build).FindProperty("railContent").objectReferenceValue;
        var gapButtons = gapContent.GetComponentsInChildren<UnityEngine.UI.Button>().Where(b => b.gameObject.activeSelf).ToArray();
        Check(gapButtons.Length == 2, "One-member rig does not provide two gaps.");
        foreach (var gap in gapButtons) gap.onClick.Invoke();
        Check(controller.CatchChain.Select(m => m.InstanceId).SequenceEqual(originalIds) && controller.Rig.HaulValue == value, "Position preview changed live order/value.");
        Capture(build, "Placement-Preview.png");
        var longRigSpecies = pool.Where(c => c != next).Take(7).ToArray();
        foreach (var creature in longRigSpecies)
            Check(controller.Rig.TryAcquire(controller.Rig.Revision, creature, controller.Rig.Members.Length, out _, out _), "Long-rig fixture failed.");
        typeof(FishingRunController).GetMethod("RefreshViews", Private).Invoke(controller, null);
        data = new SerializedObject(build);
        var rail = (UnityEngine.UI.ScrollRect)data.FindProperty("railScroll").objectReferenceValue;
        var rig = (UnityEngine.UI.ScrollRect)data.FindProperty("rigScroll").objectReferenceValue;
        Check(rail.content.rect.width > rail.viewport.rect.width && rig.content.rect.height > rig.viewport.rect.height, "Long rigs are clipped without scrolling.");
        foreach (var text in build.GetComponentsInChildren<TMP_Text>()) Check(!text.text.Equals("CATCH") && !text.text.Equals("BAIT"), "Catch/Bait remains in Build UI.");
        foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(1280, 800), new Vector2Int(2560, 1080) })
            RigBuildingArtChecks.Capture(build, "Build-" + size.x + "x" + size.y + ".png", size.x, size.y, outputDirectory);
        ((UnityEngine.UI.Button)data.FindProperty("commit").objectReferenceValue).onClick.Invoke(); yield return null;
        yield return WaitAcquisitionFeedback(controller);
        Check(controller.AwaitingRouteChoice && controller.CatchChain.Length == 9, "Long-rig placement failed to continue.");
        int haul = controller.Rig.HaulValue, gold = controller.TotalGold, completions = 0;
        controller.RunCompleted += (id, result) => completions++;
        yield return Enter(controller); yield return Land(controller, false); yield return null;
        int bonus = controller.LastBlackMarketSettlement.Bonus;
        Check(!controller.RunActive && controller.LastHaulValue == haul && controller.TotalGold == gold + haul + bonus, "Failure did not pay the complete accumulated upgraded haul (plus any Black Market bonus).");
        Check(controller.CatchChain.Length == 0 && controller.Rig.HaulValue == 0 && completions == 1, "Failure did not clear temporary rig state exactly once.");
        Check(controller.LastHaul.Any(c => c.Definition == first && c.Level == 2 && c.CopiesCollected == 2), "Result lost duplicate upgrades.");
        var landingView = UnityEngine.Object.FindAnyObjectByType<LandingChallengeView>();
        ((UnityEngine.UI.Button)new SerializedObject(landingView).FindProperty("returnToHarbor").objectReferenceValue).onClick.Invoke();
        harbor.TryStartNewRun(); BlackMarketChecks.SetSailThroughMarket();
        Check(controller.RunActive && controller.CatchChain.Length == 0 && controller.Rig.HaulValue == 0 && controller.TotalGold == gold + haul + bonus, "Next expedition retained upgrades or lost permanent value.");
        Result = "Passed " + checks + " live Build/Upgrade checks";
        File.WriteAllText(outputDirectory + "LiveVerification.json", "{\"passed\":true,\"assertions\":" + checks + ",\"duplicateUpgradeAutomatic\":true,\"fullFailurePayout\":true,\"nextRunEmpty\":true}\n");
        Debug.Log(Result);
    }

    /// <summary>Uses the actual strike command after observing robust Perfect/Miss alignment, with no simulated landing outcome.</summary>
    public static IEnumerator Land(FishingRunController controller, bool succeed)
    {
        var model = controller.Landing; double deadline = Time.realtimeSinceStartupAsDouble + 90;
        while (model.State == LandingChallengeState.Active && Time.realtimeSinceStartupAsDouble < deadline)
        {
            if (!controller.LandingFeedbackPending) model.AdvanceTo(Time.realtimeSinceStartupAsDouble);
            double distance = Math.Abs(model.FishPosition - model.ZonePosition);
            bool aligned = succeed ? distance < model.CriticalWidth * .3 : distance > model.ZoneWidth * .5 + .05;
            if (model.CanStrike && aligned) controller.TryStrikeLanding(model.Occurrence, model.Revision);
            yield return null;
        }
        while (controller.LandingFeedbackPending && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
        controller.CompleteLandingOutcome(); // Landed/Escaped beat covered by LandingOutcomeChecks.
        Check(succeed ? controller.AwaitingRigPlacement || controller.AwaitingRouteChoice || controller.RigAcquisitionFeedbackVisible : controller.LandingFailureVisible, "Landing fixture did not reach its expected outcome (state "
            + model.State + ", points " + model.Points + "/" + model.Resistance + ", attempts left " + model.AttemptsRemaining + ", run active " + controller.RunActive
            + ", failure " + controller.LandingFailureVisible + ", completed " + controller.DescentCompletionVisible + ", outcome pending " + controller.LandingOutcomePending + ").");
    }
    /// <summary>
    /// Chooses the first reachable ordinary node on the map through the real command once input is ready, then completes only the
    /// creature's cosmetic entrance (covered by LandingCreatureRevealChecks).
    /// </summary>
    public static IEnumerator Enter(FishingRunController controller)
    {
        yield return WaitForMap(controller);
        Check(TryChooseFirstNode(controller), "Could not choose a node on the map.");
        controller.CompleteLandingReveal();
    }

    /// <summary>Waits (up to 15 s) until the run is on the map and accepts input, then settles any cosmetic phase transition.</summary>
    public static IEnumerator WaitForMap(FishingRunController controller)
    {
        double deadline = Time.realtimeSinceStartupAsDouble + 15;
        var ready = typeof(FishingRunController).GetProperty("CoreActionInputReady", Private);
        while (!(controller.AwaitingRouteChoice && (bool)ready.GetValue(controller)) && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
        TacklePhaseTransitionChecks.Settle();
    }

    /// <summary>Chooses the first reachable ordinary (non-Apex) node through the real command; false when none can be chosen.</summary>
    public static bool TryChooseFirstNode(FishingRunController controller)
    {
        var map = controller.DescentMap;
        var node = map?.Reachable().FirstOrDefault(n => n.Guarantee.Kind != DescentEncounterKind.Apex);
        return node != null && controller.TryChooseDescentNode(map.Revision, node.Index);
    }
    /// <summary>The next ordinary node reveals this creature, for deterministic duplicate/new-species coverage; no asset or rule is edited.</summary>
    public static void ForceNextCreature(FishingRunController controller, CardDefinition creature) => controller.ForceNextCreatureForValidation(creature);
    /// <summary>Captures the actual Build canvas through the project render pipeline.</summary>
    private static void Capture(RigBuildingView view, string file) => RigBuildingArtChecks.Capture(view, file, output: outputDirectory);
    /// <summary>Waits for committed acquisition feedback without guessing its duration or replaying a command.</summary>
    public static IEnumerator WaitAcquisitionFeedback(FishingRunController owner)
    {double until=Time.realtimeSinceStartupAsDouble+5;while(owner.RigAcquisitionFeedbackVisible&&Time.realtimeSinceStartupAsDouble<until)yield return null;Check(!owner.RigAcquisitionFeedbackVisible,"Acquisition feedback did not release its bounded gate.");}
    /// <summary>Retains a readable failure status if a coroutine invariant fails.</summary>
    private static void Check(bool valid, string message)
    {
        if (!valid) { Result = "FAILED: " + message; throw new InvalidOperationException(message); } checks++;
    }
}
