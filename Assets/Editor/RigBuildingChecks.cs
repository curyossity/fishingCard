using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Exercises unique species, upgrades, irreversible order, deterministic previews and derived power using disposable definitions.</summary>
public static class RigBuildingChecks
{
    private static int checks;
    private static readonly List<CardDefinition> fixtures = new List<CardDefinition>();

    /// <summary>Checks the saved native Build prefab and its scene binding so successful Land cannot fall through to the old screen.</summary>
    public static int ValidateAssets()
    {
        checks = 0;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigBuildingSetup.PrefabPath);
        Check(prefab != null && prefab.GetComponent<Canvas>().sortingOrder == 85, "Build canvas is missing or incorrectly layered.");
        var data = new SerializedObject(prefab.GetComponent<RigBuildingView>());
        foreach (string field in new[] { "heading", "haul", "details", "message", "previewLabel", "emptyRig", "cardPrefab", "railCardPrefab", "portrait", "creatureName", "tags", "levelLabel", "levelDelta", "saleLabel", "previewCaption", "railHeading", "upgradeStatus", "rigContent", "railContent", "rigScroll", "railScroll", "detailsScroll", "gapTemplate", "commit", "socketIdle", "socketSelected", "socketBlocked", "selectionCaret" })
            Check(data.FindProperty(field).objectReferenceValue != null, "Build field is unbound: " + field);
        var details = (TMPro.TMP_Text)data.FindProperty("details").objectReferenceValue;
        Check(details.color.r > .7f && details.color.g > .7f && details.richText, "Ability text is unreadable on the single dark frame.");
        Check(prefab.GetComponent<UnityEngine.UI.Image>()?.raycastTarget == true, "Clicks can leak through Build into the retired UI.");
        var view = UnityEngine.Object.FindAnyObjectByType<FishingRunView>(FindObjectsInactive.Include);
        var bound = new SerializedObject(view).FindProperty("rigBuildingView").objectReferenceValue as RigBuildingView;
        Check(bound != null && bound.gameObject.scene == view.gameObject.scene, "Saved run view has no Build binding.");
        var scaler = prefab.GetComponent<UnityEngine.UI.CanvasScaler>();
        Check(scaler.referenceResolution == new Vector2(1920, 1080) && scaler.screenMatchMode == UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand, "Build scaling changed.");
        return checks;
    }

    /// <summary>
    /// The rail ropes' wiggle, driven directly on a disposable presentation (no run, no Discover): a wiggle starts at the rope
    /// nearest its source and reaches farther ropes a moment later, every rope returns exactly to rest when it ends, Finish
    /// restores a rope mid-wiggle, and nothing moves under reduced motion. Sleeps about 1.3 s of real time.
    /// </summary>
    public static int ValidateRopeWiggle()
    {
        checks = 0;
        var root = new GameObject("Rope wiggle check", typeof(RectTransform));
        try
        {
            var presentation = root.AddComponent<RigBuildPresentation>();
            var ropes = new List<UnityEngine.UI.Image>();
            for (int i = 0; i < 3; i++)
            {
                var rope = new GameObject("Rope " + i, typeof(RectTransform), typeof(UnityEngine.UI.Image)); rope.transform.SetParent(root.transform, false);
                var rect = (RectTransform)rope.transform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
                rect.anchoredPosition = new Vector2(i * 304, 0); rect.sizeDelta = new Vector2(304, 38); ropes.Add(rope.GetComponent<UnityEngine.UI.Image>());
            }
            var late = typeof(RigBuildPresentation).GetMethod("LateUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            System.Func<bool> resting = () => ropes.All(r => r.rectTransform.localScale == Vector3.one);
            presentation.WiggleRopes(ropes, 152, 1);
            if (presentation.ReducedMotion)
            {
                Check(!presentation.RopesWiggling && resting(), "The ropes wiggled under reduced motion.");
                return checks;
            }
            Check(presentation.RopesWiggling, "Wiggling the ropes started nothing.");
            System.Threading.Thread.Sleep(60); late.Invoke(presentation, null);
            Check(Mathf.Abs(ropes[0].rectTransform.localScale.y - 1) > .01f && ropes[2].rectTransform.localScale == Vector3.one,
                "The wiggle did not start at the nearest rope and reach the far one later.");
            Check(ropes.All(r => r.rectTransform.localScale.x == 1), "A wiggle stretched a rope sideways.");
            System.Threading.Thread.Sleep((int)(RigBuildPresentation.WiggleSeconds * 1000) + 200); late.Invoke(presentation, null);
            Check(!presentation.RopesWiggling && resting(), "A rope did not return to rest after its wiggle.");
            presentation.WiggleRopes(ropes, 152, 1); System.Threading.Thread.Sleep(60); late.Invoke(presentation, null);
            presentation.Finish();
            Check(!presentation.RopesWiggling && resting(), "Finish left a rope mid-wiggle.");
            return checks;
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    /// <summary>Runs pure rig invariants without modifying current species, scene state or progression.</summary>
    public static int ValidateRules()
    {
        checks = 0;
        try
        {
            // Level curves: Landing Point bonuses grow (L² + 1) / 2 and every level-up is worth more than the last; a multiplier's
            // extra part grows with the level; utility effects keep their linear per-level growth.
            var bonusCurve = new RigAbilityEffect(RigAbilityKind.LandingBonus, RigAbilityTrigger.Continuous, LandingAccuracyFilter.Successful, 2, 0);
            Check(Enumerable.Range(1, 6).Select(l => bonusCurve.Amount(l)).SequenceEqual(new decimal[] { 2, 5, 10, 17, 26, 37 }), "A +2 bonus does not grow +2, +5, +10, +17, +26, +37.");
            var oddCurve = new RigAbilityEffect(RigAbilityKind.LandingBonus, RigAbilityTrigger.Continuous, LandingAccuracyFilter.Successful, 3, 0);
            Check(oddCurve.Amount(2) == 8 && oddCurve.Amount(4) == 26, "A bonus on the level curve is not rounded up to whole points.");
            var multiplierCurve = new RigAbilityEffect(RigAbilityKind.LandingMultiplier, RigAbilityTrigger.Continuous, LandingAccuracyFilter.Critical, .3f, 0);
            Check(multiplierCurve.Amount(1) == .3m && multiplierCurve.Amount(3) == .9m && multiplierCurve.Amount(4) == 1.2m, "A x1.3 multiplier does not grow x1.9 at level 3 and x2.2 at level 4.");
            var tipCurve = new RigAbilityEffect(RigAbilityKind.LandingMultiplier, RigAbilityTrigger.Continuous, LandingAccuracyFilter.Successful, 1, 0, lineTipAmount: 2);
            Check(tipCurve.Amount(3, true) == 6 && tipCurve.Amount(3) == 3, "The Line Tip amount does not follow the multiplier curve.");
            var utility = new RigAbilityEffect(RigAbilityKind.ExtraAttempts, RigAbilityTrigger.Continuous, LandingAccuracyFilter.Successful, 1, 1, levelsPerIncrement: 3, maximumAmount: 3);
            Check(utility.Amount(1) == 1 && utility.Amount(4) == 2 && utility.Amount(99) == 3, "Utility effects lost their linear, capped growth.");
            bool rejected = false;
            try { new RigAbilityEffect(RigAbilityKind.LandingBonus, RigAbilityTrigger.Continuous, LandingAccuracyFilter.Successful, 2, 1); }
            catch (ArgumentException) { rejected = true; }
            Check(rejected, "A Landing Point bonus accepted a per-level amount that the level curve would ignore.");

            var sardine = Fixture("Sardine", 5, "Schooling");
            var a = Fixture("School A", 3, "Schooling"); var b = Fixture("School B", 4, "Schooling");
            var c = Fixture("School C", 6, "Schooling"); var cod = Fixture("Cod", 12, "Armored");
            Effect(sardine, RigAbilityKind.LandingMultiplier, .2f, 0, RigPositionCount.ContiguousOther, "Schooling");
            var rig = new RigRuntime(); Acquire(rig, sardine, 0); Acquire(rig, a, 1); Acquire(rig, b, 2); Acquire(rig, c, 3);
            var ids = rig.Members.Select(m => m.InstanceId).ToArray();
            var originalMember = rig.Members[0];
            Check(Score(rig) == 32, "Level 1 contiguous multiplier must be x1.6.");
            Acquire(rig, sardine, -1); Check(Score(rig) == 44, "Level 2 multiplier must be x2.2 (the extra 0.2 per creature doubles).");
            Check(ReferenceEquals(rig.Members[0], originalMember), "An upgrade replaced the existing member object.");
            Acquire(rig, sardine, -1); Check(Score(rig) == 56, "Level 3 multiplier must be x2.8.");
            Check(rig.Members.Length == 4 && rig.Members[0].Level == 3 && rig.Members[0].AccumulatedBaseValue == 15, "Duplicates created slots or lost their base sale value.");
            Check(rig.Members.Select(m => m.InstanceId).SequenceEqual(ids), "Duplicate upgrade changed order/identity.");
            Acquire(rig, a, -1); Check(Score(rig) == 56, "An upgraded neighbor counted as multiple positions.");
            long revision = rig.Revision; int value = rig.HaulValue;
            for (int position = 0; position <= rig.Members.Length; position++)
            {
                Check(rig.TryPreview(cod, position, out var preview, out _, out _), "Valid gap was not previewable.");
                Check(preview.Where(m => m.Definition != cod).Select(m => m.InstanceId).SequenceEqual(ids), "Preview rearranged existing creatures.");
                Check(preview[position].Definition == cod, "Preview inserted at the wrong position.");
            }
            Check(rig.Revision == revision && rig.HaulValue == value && rig.FindSpecies(cod.UniqueId) == null, "Preview granted value or changed live state.");
            Acquire(rig, cod, 1); Check(Score(rig) == 20, "Insertion did not break contiguous connectivity.");
            Check(!rig.TryAcquire(revision, cod, 0, out _, out _) && rig.FindSpecies(cod.UniqueId).Level == 1, "Stale command acquired twice.");
            Check(rig.TryRemoveByAbility(rig.Revision, rig.FindSpecies(cod.UniqueId).InstanceId, out _), "Authorized removal failed.");
            Check(Score(rig) == 56 && rig.HaulValue == value + cod.Value, "Removal did not restore synergy/preserve collected base value.");
            var snapshot = rig.CreateHaulSnapshot(); var result = new FishingRunResult(); result.RecordLandingFailure(snapshot, 5);
            Check(result.HaulValue == rig.HaulValue && result.Haul[0].Level == 3, "Result lost upgraded value/levels.");
            result.Record(rig.CreateHaulSnapshot(), Array.Empty<CardInstance>(), Array.Empty<CardInstance>(), 5, 0, 0, false);
            Check(result.HaulValue == rig.HaulValue && result.Haul[0].CopiesCollected == 3, "Success settlement lost duplicate value.");
            rig.Reset(); Check(rig.Members.Length == 0 && rig.HaulValue == 0 && snapshot[0].Level == 3, "Reset retained a rig or mutated result snapshots.");
            Acquire(rig, sardine, 0); Check(rig.Members[0].Level == 1 && rig.Members[0].CopiesCollected == 1, "A new expedition retained upgrades.");

            var mackerel = Fixture("Mackerel", 10, "Schooling"); Effect(mackerel, RigAbilityKind.ValueBonus, 5, 0, RigPositionCount.ContiguousOther, "Schooling");
            rig.Reset(); Acquire(rig, a, 0); Acquire(rig, b, 1); Acquire(rig, mackerel, 2); Acquire(rig, c, 3);
            Check(rig.FindSpecies(mackerel.UniqueId).CurrentValue == 25, "Contiguous value bonus is wrong.");
            Acquire(rig, cod, 3); Check(rig.FindSpecies(mackerel.UniqueId).CurrentValue == 20, "A broken group retained old value.");
            Check(rig.TryRemoveByAbility(rig.Revision, rig.FindSpecies(cod.UniqueId).InstanceId, out _), "Removal failed.");
            Check(rig.FindSpecies(mackerel.UniqueId).CurrentValue == 25, "Recalculation accumulated or lost derived value.");

            var anchored = Fixture("Anchor", 7, "Anchored"); Effect(anchored, RigAbilityKind.BlockInsertionBefore, 1);
            rig.Reset(); Acquire(rig, a, 0); Acquire(rig, anchored, 1);
            Check(!rig.CanInsert(cod, 0, out _) && !rig.CanInsert(cod, 1, out _) && rig.CanInsert(cod, 2, out _), "Rod-side insertion restriction is wrong.");
            Check(!rig.TryAcquire(rig.Revision, cod, 0, out _, out _) && rig.Members.Length == 2, "Blocked placement mutated the rig.");
            Acquire(rig, anchored, -1); Check(rig.Members[1].Level == 2, "Restriction incorrectly blocked an automatic duplicate upgrade.");

            var acquired = Fixture("Acquired grant", 5, "Armored"); Effect(acquired, RigAbilityKind.ValueBonus, 3, trigger: RigAbilityTrigger.Acquired);
            var upgraded = Fixture("Upgrade grant", 4, "Armored"); Effect(upgraded, RigAbilityKind.ValueBonus, 7, trigger: RigAbilityTrigger.Upgraded);
            rig.Reset(); Acquire(rig, acquired, 0); Acquire(rig, acquired, -1);
            Check(rig.Members[0].CurrentValue == 13, "Upgrade retriggered acquisition effects.");
            Acquire(rig, upgraded, 1); Check(rig.Members[1].CurrentValue == 4, "Initial acquisition triggered an upgrade effect.");
            Acquire(rig, upgraded, -1); Check(rig.Members[1].CurrentValue == 15, "Upgrade effect did not fire exactly once.");
            value = rig.HaulValue; rig.TryPreview(cod, 1, out _, out _, out _); rig.TryPreview(cod, 1, out _, out _, out _);
            Check(rig.HaulValue == value, "Preview triggered a live value grant.");

            var huge = Fixture("Huge", int.MaxValue, "Armored"); rig.Reset(); Acquire(rig, huge, 0); revision = rig.Revision;
            Check(!rig.TryAcquire(revision, huge, -1, out _, out _) && rig.Revision == revision && rig.Members[0].Level == 1, "Overflow partially applied an upgrade.");
            Check(sardine.Value == 5 && sardine.PrimaryAbility.Snapshot().Effects[0].BaseAmount == .2m, "Runtime changed shared species data.");
            var attempts = Fixture("Extra attempts", 1, "Armored"); Effect(attempts, RigAbilityKind.ExtraAttempts, 1, 1);
            var guard = Fixture("Miss protection", 1, "Armored"); Effect(guard, RigAbilityKind.MissProtection, 1);
            rig.Reset(); Acquire(rig, attempts, 0); Acquire(rig, guard, 1); Acquire(rig, attempts, -1);
            var landingRig = rig.SnapshotForLanding(out int extra, out int protection);
            Check(extra == 2 && protection == 1 && landingRig[0].Level == 2, "Current-level assistance was not captured.");
            var profile = ScriptableObject.CreateInstance<LandingChallengeProfile>();
            try
            {
                var model = new LandingChallengeRuntime(); model.Begin(1, 9999, profile.CreateSettings(), landingRig, new System.Random(7), 0, extra, protection);
                Check(model.InitialAttempts == 6, "Extra attempts did not reach Landing.");
                double clock = 0;
                for (int miss = 0; miss < 2; miss++)
                {
                    bool struck = false;
                    for (int step = 0; step < 10000 && !struck; step++)
                    {
                        clock += .01; model.AdvanceTo(clock);
                        if (model.CanStrike && LandingChallengeRuntime.Grade(model.FishPosition, model.FishWidth, model.ZonePosition, model.ZoneWidth, model.CriticalWidth) == LandingAccuracy.Miss)
                            struck = model.TryStrike(model.Occurrence, model.Revision, clock);
                    }
                    Check(struck && model.Points == 0 && model.AttemptsRemaining == (miss == 0 ? 6 : 5), "Miss protection did not expire after exactly one Miss.");
                }
                Acquire(rig, attempts, -1); Check(model.InitialAttempts == 6 && model.Rig[0].Level == 2, "A later upgrade mutated an active challenge.");
                Check(rig.Members.All(m => m.CurrentWeight == 0 && !m.IsBait && m.ActiveEffects.Length == 0), "Rig members retained legacy role/weight effects.");
            }
            finally { UnityEngine.Object.DestroyImmediate(profile); }
            return checks;
        }
        finally { foreach (var fixture in fixtures) UnityEngine.Object.DestroyImmediate(fixture); fixtures.Clear(); }
    }

    /// <summary>Creates an isolated species, leaving the actual creature catalog untouched.</summary>
    public static CardDefinition Fixture(string name, int value, params string[] tags)
    {
        var card = ScriptableObject.CreateInstance<CardDefinition>(); fixtures.Add(card);
        var data = new SerializedObject(card); data.FindProperty("uniqueId").stringValue = "rig-check-" + name;
        data.FindProperty("displayName").stringValue = name; data.FindProperty("cardType").enumValueIndex = (int)CardType.Creature;
        data.FindProperty("value").intValue = value; var tagData = data.FindProperty("tags"); tagData.arraySize = tags.Length;
        data.FindProperty("weight").intValue = 999;
        for (int i = 0; i < tags.Length; i++) tagData.GetArrayElementAtIndex(i).stringValue = tags[i];
        data.ApplyModifiedPropertiesWithoutUndo(); return card;
    }
    /// <summary>Authors one explicit disposable primary ability rather than assigning illustrative effects to real species.</summary>
    private static void Effect(CardDefinition card, RigAbilityKind kind, float amount, float growth = 0,
        RigPositionCount count = RigPositionCount.Once, string tag = "", RigAbilityTrigger trigger = RigAbilityTrigger.Continuous)
    {
        var data = new SerializedObject(card); var ability = data.FindProperty("primaryAbility"); ability.FindPropertyRelative("name").stringValue = "Fixture ability";
        var effects = ability.FindPropertyRelative("effects"); effects.arraySize = 1; var effect = effects.GetArrayElementAtIndex(0);
        effect.FindPropertyRelative("kind").enumValueIndex = (int)kind; effect.FindPropertyRelative("trigger").enumValueIndex = (int)trigger;
        effect.FindPropertyRelative("accuracy").enumValueIndex = (int)LandingAccuracyFilter.Successful;
        effect.FindPropertyRelative("amount").floatValue = amount; effect.FindPropertyRelative("amountPerLevel").floatValue = growth;
        effect.FindPropertyRelative("count").enumValueIndex = (int)count; effect.FindPropertyRelative("tag").stringValue = tag;
        effect.FindPropertyRelative("perPosition").boolValue = true; data.ApplyModifiedPropertiesWithoutUndo();
    }
    /// <summary>Measures actual resolved points for a dead-center critical with current upgrade/position snapshots, excluding the critical multiplier so only rig arithmetic is measured.</summary>
    private static decimal Score(RigRuntime rig)
    {
        var profile = ScriptableObject.CreateInstance<LandingChallengeProfile>();
        try { var score = LandingScoring.Resolve(LandingAccuracy.Critical, 1, profile.CreateSettings(), rig.SnapshotForLanding(out _, out _)); return score.Points / score.Critical; }
        finally { UnityEngine.Object.DestroyImmediate(profile); }
    }
    /// <summary>Fails immediately if a fixture acquisition is rejected.</summary>
    private static void Acquire(RigRuntime rig, CardDefinition card, int position) => Check(rig.TryAcquire(rig.Revision, card, position, out _, out _), "Fixture acquisition failed: " + card.DisplayName);
    /// <summary>Counts an independent model invariant.</summary>
    private static void Check(bool valid, string error) { if (!valid) throw new InvalidOperationException(error); checks++; }
}
