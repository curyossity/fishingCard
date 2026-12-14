using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Deterministic Landing mechanics/scoring checks independent of artwork, input scheduling and player saves.</summary>
public static class LandingChallengeChecks
{
    private static int checks;
    /// <summary>
    /// The creature's tag sets its movement (Schooling Steady, Predator Burst, Elusive Erratic, Anchored Tethered, Armored
    /// Plodding) for every rarity of that tag, independently of the landing random stream; every pattern stays on the track
    /// and does not depend on frame subdivision.
    /// </summary>
    private static void ValidateMovementPatterns(LandingSettings tuning)
    {
        var expected = new Dictionary<string, LandingMovementPattern>
        {
            { CreatureTagVocabulary.Schooling, LandingMovementPattern.Steady }, { CreatureTagVocabulary.Predator, LandingMovementPattern.Burst },
            { CreatureTagVocabulary.Elusive, LandingMovementPattern.Erratic }, { CreatureTagVocabulary.Anchored, LandingMovementPattern.Tethered },
            { CreatureTagVocabulary.Armored, LandingMovementPattern.Plodding }
        };
        foreach (var tag in CreatureTagVocabulary.All)
            Check(expected.ContainsKey(tag) && LandingChallengeRuntime.PatternFor(tag) == expected[tag], "Tag has no movement of its own: " + tag);
        Check(LandingChallengeRuntime.PatternFor(null) == LandingMovementPattern.Steady, "An untagged fixture did not move Steady.");
        Check(new HashSet<LandingMovementPattern>(expected.Values).Count == 5, "Two tags share a movement pattern.");

        var seen = new HashSet<LandingMovementPattern>(); var rarities = new Dictionary<LandingMovementPattern, HashSet<CardRarity>>();
        bool sawWarning = false;
        foreach (var guid in AssetDatabase.FindAssets("t:CardDefinition", new[] { "Assets/Cards" }))
        {
            var card = AssetDatabase.LoadAssetAtPath<CardDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            if (card == null || !CreatureTagVocabulary.AppliesTo(card.CardType) || !CreatureTagVocabulary.IsSingleTag(card.Tags)) continue;
            for (int seed = 0; seed < 3; seed++)
            {
                var runtime = new LandingChallengeRuntime();
                runtime.Begin(seed, 40, tuning, Array.Empty<LandingRigMember>(), new System.Random(seed), 0, encounter: card);
                Check(runtime.Pattern == expected[card.Tags[0]], card.name + " does not move as its tag " + card.Tags[0] + ".");
                seen.Add(runtime.Pattern);
                if (!rarities.ContainsKey(runtime.Pattern)) rarities[runtime.Pattern] = new HashSet<CardRarity>();
                rarities[runtime.Pattern].Add(card.Rarity);
                if (seed > 0) continue;
                bool bounded = true;
                for (int tick = 0; tick < 400; tick++)
                {
                    runtime.AdvanceTo(tick * .05);
                    bounded &= runtime.FishPosition >= runtime.FishWidth * .5 - 1e-9 && runtime.FishPosition <= 1 - runtime.FishWidth * .5 + 1e-9
                        && runtime.ZonePosition >= runtime.ZoneWidth * .5 - 1e-9 && runtime.ZonePosition <= 1 - runtime.ZoneWidth * .5 + 1e-9;
                    sawWarning |= runtime.IsTelegraphingBurst;
                }
                Check(bounded, card.name + "'s movement escaped the track.");
                var whole = new LandingChallengeRuntime(); whole.Begin(seed, 40, tuning, Array.Empty<LandingRigMember>(), new System.Random(seed), 0, encounter: card);
                whole.AdvanceTo(19.95);
                Check(Math.Abs(runtime.FishPosition - whole.FishPosition) < 1e-8 && Math.Abs(runtime.ZonePosition - whole.ZonePosition) < 1e-8, card.name + "'s motion depends on frame subdivision.");
            }
        }
        Check(seen.Count == 5 && sawWarning, "The creature roster does not exercise all five movements, or Burst lost its telegraph.");
        Check(rarities[LandingMovementPattern.Steady].Count > 1, "The roster no longer shows one tag moving the same way across rarities.");

        // Plodding rests between equal steps; Tethered stays within its sway of the anchor while holding.
        var plod = tuning.Motion.Plod; var tether = tuning.Motion.Tether;
        var armored = Pattern(tuning, CreatureTagVocabulary.Armored);
        double cycle = plod.StepSeconds + plod.RestSeconds, phase = Phase(armored);
        double restStart = Math.Ceiling(phase / cycle) * cycle + plod.StepSeconds - phase + .01;
        armored.AdvanceTo(restStart); double rested = armored.FishPosition;
        armored.AdvanceTo(restStart + plod.RestSeconds - .02);
        Check(Math.Abs(armored.FishPosition - rested) < 1e-9, "Plodding did not rest between steps.");
        armored.AdvanceTo(restStart + plod.RestSeconds + plod.StepSeconds * .5);
        Check(Math.Abs(armored.FishPosition - rested) > 1e-3, "Plodding never took its next step.");
        var anchored = Pattern(tuning, CreatureTagVocabulary.Anchored);
        double tetherCycle = tether.HoldSeconds + tether.ShiftSeconds, tetherPhase = Phase(anchored);
        double holdStart = Math.Ceiling(tetherPhase / tetherCycle) * tetherCycle - tetherPhase;
        int leg = (int)(Math.Round((holdStart + tetherPhase) / tetherCycle) % (tether.Anchors.Count - 1));
        double minimum = 1, maximum = 0;
        for (double t = holdStart; t < holdStart + tether.HoldSeconds; t += .02)
        {
            anchored.AdvanceTo(t);
            double track = (anchored.FishPosition - tuning.FishWidth * .5) / (1 - tuning.FishWidth);
            minimum = Math.Min(minimum, track); maximum = Math.Max(maximum, track);
        }
        Check(minimum >= tether.Anchors[leg] - tether.SwayAmplitude - 1e-6 && maximum <= tether.Anchors[leg] + tether.SwayAmplitude + 1e-6
            && maximum - minimum > tether.SwayAmplitude, "Tethered did not sway around its anchor while holding.");
    }

    /// <summary>Starts an untuned-rig landing whose encounter has only the given tag.</summary>
    private static LandingChallengeRuntime Pattern(LandingSettings tuning, string tag)
    {
        var card = ScriptableObject.CreateInstance<CardDefinition>();
        var data = new SerializedObject(card);
        data.FindProperty("cardType").intValue = (int)CardType.Creature;
        var tags = data.FindProperty("tags"); tags.arraySize = 1; tags.GetArrayElementAtIndex(0).stringValue = tag;
        data.ApplyModifiedPropertiesWithoutUndo();
        var runtime = new LandingChallengeRuntime();
        runtime.Begin(1, 40, tuning, Array.Empty<LandingRigMember>(), new System.Random(5), 0, encounter: card);
        UnityEngine.Object.DestroyImmediate(card);
        return runtime;
    }

    /// <summary>Reads the random start phase a landing drew, so a check can align with the pattern's own clock.</summary>
    private static double Phase(LandingChallengeRuntime runtime)
    {
        return (double)typeof(LandingChallengeRuntime).GetField("fishPhase", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(runtime);
    }

    /// <summary>Exercises overlap, attempts, scoring attribution, positional snapshots, motion and full-value failure rewards.</summary>
    public static int ValidateRules()
    {
        checks = 0;
        var tuning = Settings();
        // Fish grading against a .24 zone with a hidden 10% (.024) critical core; both boundaries are inclusive.
        // A fish of width .012 (half .006): it counts the best point it covers.
        Check(LandingChallengeRuntime.Grade(.5, .012, .5, .24, .024) == LandingAccuracy.Critical, "Centered fish was not Critical.");
        Check(LandingChallengeRuntime.Grade(.5175, .012, .5, .24, .024) == LandingAccuracy.Critical, "Fish reaching into the critical core was not Critical.");
        Check(LandingChallengeRuntime.Grade(.519, .012, .5, .24, .024) == LandingAccuracy.Hit, "Fish just short of the core was not a Hit.");
        Check(LandingChallengeRuntime.Grade(.3741, .012, .5, .24, .024) == LandingAccuracy.Hit, "Fish overlapping the zone edge was not a Hit.");
        Check(LandingChallengeRuntime.Grade(.627, .012, .5, .24, .024) == LandingAccuracy.Miss, "Fish clear of the zone was not a Miss.");
        Check(LandingChallengeRuntime.Precision(.5, .012, .5, .24) == 1 && Math.Abs(LandingChallengeRuntime.Precision(.566, .012, .5, .24) - .5) < 1e-9
            && Math.Abs(LandingChallengeRuntime.Precision(.434, .012, .5, .24) - LandingChallengeRuntime.Precision(.566, .012, .5, .24)) < 1e-9 && LandingChallengeRuntime.Precision(.8, .012, .5, .24) == 0,
            "Precision is not 1 at the center, linear and symmetric, and 0 outside.");
        // Accuracy base: 1 at the edge rising linearly to 20 at the center, in whole points; nothing on a Miss.
        Check(LandingScoring.AccuracyBase(LandingAccuracy.Hit, 0, tuning) == 1 && LandingScoring.AccuracyBase(LandingAccuracy.Hit, .5, tuning) == 11
            && LandingScoring.AccuracyBase(LandingAccuracy.Critical, 1, tuning) == 20 && LandingScoring.AccuracyBase(LandingAccuracy.Miss, 1, tuning) == 0,
            "Accuracy base does not run 1-20 with precision.");
        decimal previousBase = 0; bool rising = true;
        for (int i = 0; i <= 100; i++) { decimal next = LandingScoring.AccuracyBase(LandingAccuracy.Hit, i / 100.0, tuning); rising &= next >= previousBase && next == Math.Round(next); previousBase = next; }
        Check(rising, "Accuracy base falls toward the center or is not whole points.");
        var plainCritical = LandingScoring.Resolve(LandingAccuracy.Critical, 1, tuning, Array.Empty<LandingRigMember>());
        Check(plainCritical.Critical == 1.5m && plainCritical.Points == 30 && LandingScoring.Resolve(LandingAccuracy.Hit, .5, tuning, Array.Empty<LandingRigMember>()).Critical == 1,
            "Critical hit is not x1.5, or a Hit was multiplied.");
        var bonus = Member(1, "Bonus", CatchAttachmentRole.Catch, new[] { "Schooling" }, new LandingRigRule("Flat", LandingAccuracyFilter.Successful, 5, 1));
        var multiple = Member(2, "Multiplier", CatchAttachmentRole.Bait, new[] { "Fish" }, new LandingRigRule("Double", LandingAccuracyFilter.Critical, 0, 2));
        var build = new[] { bonus, multiple };
        var score = LandingScoring.Resolve(LandingAccuracy.Critical, 1, tuning, build);
        Check(score.Base == 20 && score.Bonuses == 5 && score.Multiplier == 2 && score.Critical == 1.5m && score.Points == 75, "Flat, then product, then the critical multiplier is wrong.");
        Check(score.Contributions.Count == 2 && score.Contributions[0].SourceId == 1 && score.Contributions[1].SourceId == 2, "Contribution identity/order changed.");
        Check(LandingScoring.Resolve(LandingAccuracy.Miss, 0, tuning, build).Points == 0, "Regular bonuses scored on a Miss.");
        var explicitMiss = Member(3, "Miss exception", CatchAttachmentRole.Bait, Array.Empty<string>(), new LandingRigRule("Explicit Miss", LandingAccuracyFilter.Miss, 3, 2));
        Check(LandingScoring.Resolve(LandingAccuracy.Miss, 0, tuning, new[] { bonus, explicitMiss }).Points == 6, "Explicit Miss rule was ignored or gained ordinary bonuses.");
        var fraction = Member(4, "Fraction", CatchAttachmentRole.Catch, Array.Empty<string>(), new LandingRigRule("Fraction", LandingAccuracyFilter.Successful, .5f, 1.5f));
        Check(LandingScoring.Resolve(LandingAccuracy.Hit, Ten, tuning, new[] { fraction }).Points == 15.75m, "Fractional scoring was truncated.");
        var source = Member(5, "School source", CatchAttachmentRole.Bait, new[] { "Schooling" }, new LandingRigRule("Connected", LandingAccuracyFilter.Successful, 3, 1, null, "Schooling"));
        var other = Member(6, "Other", CatchAttachmentRole.Catch, new[] { "Schooling", "Fish" });
        var third = Member(7, "Third", CatchAttachmentRole.Bait, new[] { "Schooling" });
        Check(LandingScoring.Resolve(LandingAccuracy.Hit, Ten, tuning, new[] { other, source, third }).Points == 16, "Both-role contiguous group count is wrong.");
        Check(LandingScoring.Resolve(LandingAccuracy.Hit, Ten, tuning, new[] { source, multiple, third }).Points == 10, "Connected group crossed a nonmatching member.");
        var adjacent = Member(8, "Adjacency", CatchAttachmentRole.Bait, new[] { "Predator" }, new LandingRigRule("Neighbor", LandingAccuracyFilter.Critical, 0, 1.5f, "Fish"));
        Check(LandingScoring.Resolve(LandingAccuracy.Critical, 1, tuning, new[] { adjacent, other }).Points == 45, "Neighbor condition did not match Catch.");
        Check(LandingScoring.Resolve(LandingAccuracy.Hit, Ten, tuning, new[] { adjacent, other }).Points == 10, "Critical-only condition affected a Hit.");
        Check(LandingScoring.Resolve(LandingAccuracy.Critical, 1, tuning, new[] { adjacent, third }).Points == 30, "Missing neighbor condition activated.");
        var copiedTags = new[] { "Fish" }; var copiedRules = new[] { new LandingRigRule("Copy", LandingAccuracyFilter.Successful, 1, 1) };
        var copied = new LandingRigMember(9, "Snapshot", CatchAttachmentRole.Catch, copiedTags, copiedRules);
        copiedTags[0] = "Heavy"; copiedRules[0] = null;
        Check(copied.HasTag("Fish") && copied.Rules[0] != null, "Caller mutated an encounter snapshot.");

        var runtime = new LandingChallengeRuntime(); double clock = 0;
        runtime.Begin(12, 999, tuning, Array.Empty<LandingRigMember>(), new System.Random(10), clock);
        long oldOccurrence = runtime.Occurrence, oldRevision = runtime.Revision;
        Strike(runtime, LandingAccuracy.Hit, ref clock);
        var hit = runtime.LastScore;
        Check(runtime.Points == hit.Points && hit.Points >= 1 && hit.Points <= 20 && hit.Base == LandingScoring.AccuracyBase(LandingAccuracy.Hit, hit.Precision, tuning)
            && hit.Critical == 1 && runtime.AttemptsRemaining == 3, "A real Hit did not score its precision base or consume one attempt.");
        Check(!runtime.TryStrike(oldOccurrence, oldRevision, clock + 1), "Stale strike accepted.");
        Check(!runtime.TryStrike(runtime.Occurrence, runtime.Revision, clock), "Scoring freeze allowed another strike.");
        double fish = runtime.FishPosition, zone = runtime.ZonePosition;
        runtime.AdvanceTo(clock + .1);
        Check(runtime.FishPosition == fish && runtime.ZonePosition == zone, "Indicators moved during scoring freeze.");
        clock += .23; runtime.AdvanceTo(clock);
        Strike(runtime, LandingAccuracy.Critical, ref clock);
        var critical = runtime.LastScore;
        Check(critical.Precision >= .9 && critical.Critical == 1.5m && critical.Points == critical.Base * 1.5m
            && critical.Base >= LandingScoring.AccuracyBase(LandingAccuracy.Critical, 1 - tuning.CriticalShare, tuning), "A real Critical did not land in the core or apply x1.5.");
        Strike(runtime, LandingAccuracy.Miss, ref clock); Strike(runtime, LandingAccuracy.Miss, ref clock);
        Check(runtime.State == LandingChallengeState.Failed && runtime.Points == hit.Points + critical.Points && runtime.AttemptsRemaining == 0, "Points or attempts were lost across strikes.");
        Check(!runtime.TryStrike(runtime.Occurrence, runtime.Revision, clock + 10), "Terminal failure accepted a strike.");
        runtime.Begin(13, 25, tuning, Array.Empty<LandingRigMember>(), new System.Random(3), clock);
        for (int i = 0; i < 3; i++) Strike(runtime, LandingAccuracy.Miss, ref clock);
        Strike(runtime, LandingAccuracy.Critical, ref clock);
        Check(runtime.State == LandingChallengeState.Succeeded && runtime.AttemptsRemaining == 0, "Final-attempt success lost to failure.");
        runtime.Begin(14, 20, tuning, Array.Empty<LandingRigMember>(), new System.Random(3), clock);
        Strike(runtime, LandingAccuracy.Critical, ref clock);
        Check(runtime.State == LandingChallengeState.Succeeded && runtime.AttemptsRemaining == 3, "Early success did not end immediately.");
        runtime.Begin(15, 999, tuning, Array.Empty<LandingRigMember>(), new System.Random(4), clock);
        for (int i = 0; i < 4; i++) Strike(runtime, LandingAccuracy.Miss, ref clock);
        Check(runtime.State == LandingChallengeState.Failed && runtime.Points == 0 && runtime.AttemptsRemaining == 0, "Misses did not exhaust attempts.");
        runtime.Reset(); Check(runtime.Points == 0 && runtime.LastScore == null && runtime.Rig.Count == 0 && runtime.Occurrence != oldOccurrence, "Reset retained encounter state.");

        ValidateMovementPatterns(tuning);
        Check(tuning.Resistance(0, 0) == 40 && tuning.Resistance(120, 3) == 150, "Resistance ignored profile growth or creature override.");
        var compounding = new LandingSettings(4, 40, 10, 1, 20, 1.5f, .24, .1, .012, 3.4, .26, .22, resistanceGrowth: 1.12);
        Check(compounding.Resistance(0, 0) == 40 && compounding.Resistance(0, 3) == 99 && compounding.Resistance(0, 10) == 435,
            "Compounding Resistance growth did not widen the gap between depths.");
        Check(compounding.Resistance(0, 11) - compounding.Resistance(0, 10) > compounding.Resistance(0, 2) - compounding.Resistance(0, 1),
            "Deeper Resistance gaps are not wider.");
        var installed = UnityEditor.AssetDatabase.LoadAssetAtPath<LandingChallengeProfile>("Assets/LandingChallenge/LandingChallenge.asset").CreateSettings();
        Check(installed.ResistanceGrowth == 1.12m && installed.Resistance(0, 0) == 40 && installed.Resistance(0, 5) == 159 && installed.Resistance(0, 10) == 435,
            "The installed profile does not compound Resistance from base 40, step 10 and growth x1.12.");
        Check(installed.CriticalMultiplier == 1.3m, "The installed profile's critical hit is not x1.3.");
        var streaky = new LandingSettings(4, 40, 10, 1, 20, 1.5f, .24, .1, .012, 3.4, .26, .22, streakBonus: .25);
        var none = Array.Empty<LandingRigMember>();
        Check(LandingScoring.Resolve(LandingAccuracy.Hit, Ten, streaky, none, new LandingStrikeContext()).Points == 10
            && LandingScoring.Resolve(LandingAccuracy.Hit, Ten, streaky, none, new LandingStrikeContext { Streak = 1 }).Points == 12.5m
            && LandingScoring.Resolve(LandingAccuracy.Hit, Ten, streaky, none, new LandingStrikeContext { Streak = 3 }).Points == 17.5m,
            "The streak did not add 25% per earlier successful strike in a row.");
        Check(LandingScoring.Resolve(LandingAccuracy.Miss, 0, streaky, none, new LandingStrikeContext { Streak = 3 }).Streak == 1
            && LandingScoring.Resolve(LandingAccuracy.Hit, Ten, Settings(), none, new LandingStrikeContext { Streak = 3 }).Streak == 1, "A Miss or a profile without a streak bonus got a streak multiplier.");
        var streakCritical = LandingScoring.Resolve(LandingAccuracy.Critical, 1, streaky, none, new LandingStrikeContext { Streak = 2 });
        var streakSteps = new LandingScoreSequence(streakCritical).Steps;
        Check(streakCritical.Points == 45 && streakCritical.PointsBeforeStreak == 30 && streakSteps[streakSteps.Count - 1].SourceId == LandingScoreSequence.StreakSourceId
            && streakSteps[streakSteps.Count - 1].Value == 45 && streakSteps[streakSteps.Count - 2].SourceId == LandingScoreSequence.CriticalSourceId
            && streakSteps[streakSteps.Count - 2].Value == 30, "The streak is not the Strike card's final ram after the critical one.");
        // The streak only matters through the Stormjaw Tuna's Frenzy: the installed profile has no global streak multiplier.
        Check(installed.StreakBonus == 0, "The installed profile multiplies every strike by the streak; only the Tuna's Frenzy should.");
        var live = new LandingChallengeRuntime(); live.Begin(1, 999999, streaky, none, new System.Random(3), 0);
        Check(live.Streak == 0 && live.NextStreakMultiplier == 1, "A fresh encounter started with a streak.");
        var plain = new LandingChallengeRuntime(); plain.Begin(1, 999999, installed, none, new System.Random(3), 0);
        Check(!plain.StreakMatters && plain.NextStreakMultiplier == 1, "The streak matters without a streak ability in the rig.");
        var tunaRig = new RigRuntime();
        Check(tunaRig.TryAcquire(tunaRig.Revision, UnityEditor.AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Cards/Stormjaw Tuna.asset"), 0, out _, out _),
            "Could not seed the Stormjaw Tuna.");
        var tunaMembers = tunaRig.SnapshotForLanding(out _, out _);
        var withTuna = new LandingChallengeRuntime(); withTuna.Begin(1, 999999, installed, tunaMembers, new System.Random(3), 0);
        Check(withTuna.StreakMatters, "The Stormjaw Tuna's Frenzy does not make the streak matter.");
        var frenzyFirst = LandingScoring.Resolve(LandingAccuracy.Hit, Ten, installed, tunaMembers, new LandingStrikeContext { Streak = 0 });
        var frenzyThird = LandingScoring.Resolve(LandingAccuracy.Hit, Ten, installed, tunaMembers, new LandingStrikeContext { Streak = 2 });
        Check(frenzyThird.Points > frenzyFirst.Points && frenzyThird.Streak == 1, "The Tuna's Frenzy did not grow with the streak, or a global streak multiplier applied.");
        ValidateRewards();
        return checks;
    }

    /// <summary>Finds a valid future alignment using the model's real motion, without setting its positions or bypassing scoring.</summary>
    public static void Strike(LandingChallengeRuntime runtime, LandingAccuracy accuracy, ref double clock)
    {
        double end = clock + 60;
        while (clock < end)
        {
            clock += .005; runtime.AdvanceTo(clock);
            if (runtime.CanStrike && LandingChallengeRuntime.Grade(runtime.FishPosition, runtime.FishWidth, runtime.ZonePosition, runtime.ZoneWidth, runtime.CriticalWidth) == accuracy)
            { Check(runtime.TryStrike(runtime.Occurrence, runtime.Revision, clock), "Legal strike rejected."); return; }
        }
        throw new InvalidOperationException("No requested alignment found in the motion fixture.");
    }

    /// <summary>Checks role-aware full-value snapshots and duplicate payout protection without touching a player wallet.</summary>
    private static void ValidateRewards()
    {
        var card = ScriptableObject.CreateInstance<CardDefinition>();
        try
        {
            var data = new SerializedObject(card); data.FindProperty("value").intValue = 11; data.ApplyModifiedPropertiesWithoutUndo();
            var catchCard = new CardInstance(1, card, null, CatchAttachmentRole.Catch);
            var bait = new CardInstance(2, card, null, CatchAttachmentRole.Bait);
            var result = new FishingRunResult(); result.RecordLandingFailure(new[] { catchCard, bait }, 3);
            Check(result.HaulValue == 11 && result.Haul.Length == 2 && result.EndedByLandingFailure && !result.EndedByLineBreak && !result.WasOverloaded, "Failure applied a sale penalty, Bait value, or capacity rule.");
            var wallet = new RunRewardRuntime(); wallet.BeginRun();
            Check(wallet.AwardGold(result) == 11 && wallet.AwardGold(result) == 0 && wallet.TotalGold == 11, "Failure payout was lost or awarded twice.");
            Check(!new DiscoveryJournalProgress().Record("landing-test", result, 1), "Landing failure counted as successful surfacing.");
        }
        finally { UnityEngine.Object.DestroyImmediate(card); }
    }

    /// <summary>Creates the documented prototype configuration for isolated model checks.</summary>
    public static LandingSettings Settings() { return new LandingSettings(4, 40, 10, 1, 20, 1.5f, .24, .1, .012, 3.4, .26, .22); }
    /// <summary>Precision whose accuracy base is exactly 10 (1 + 19 x 9/19), for fixtures written against a 10-point hit.</summary>
    private const double Ten = 9 / 19.0;
    /// <summary>Creates immutable test rig data without assigning illustrative abilities to real creature assets.</summary>
    private static LandingRigMember Member(int id, string name, CatchAttachmentRole role, string[] tags, params LandingRigRule[] rules)
    { return new LandingRigMember(id, name, role, tags, rules); }
    /// <summary>Fails on the first violated invariant and records meaningful completed checks.</summary>
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); checks++; }
}
