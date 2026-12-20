using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Verifies the Rods' Landing effects from the authored catalog: the Driftwood Rod's wider critical core, the Ironback Rod's
/// streak slowing and the Stormbent Rod's stronger but narrower critical, through the real settings, runtime, scoring and the
/// controller's expedition tuning. Uses no player saves.
/// </summary>
public static class RodEffectChecks
{
    private const string Output = "Docs/Validation/RodEffects/";
    private const string ProfilePath = "Assets/LandingChallenge/LandingChallenge.asset";
    private const string DescentProfilePath = "Assets/Descent/DescentMapProfile.asset";
    private static int checks;

    /// <summary>Runs every Rod rule check and writes the result.</summary>
    [MenuItem("Fishing Cards/Validation/Rod Effects")]
    public static void RunFromMenu() { Debug.Log("Rod effect checks passed: " + ValidateRules() + " assertions."); }

    /// <summary>Returns the assertion count; throws on the first failed rule.</summary>
    public static int ValidateRules()
    {
        checks = 0;
        var catalog = AssetDatabase.LoadAssetAtPath<TackleShopCatalog>(JournalTackleShopSetup.CatalogPath); catalog.Validate();
        var profile = AssetDatabase.LoadAssetAtPath<LandingChallengeProfile>(ProfilePath);
        var plain = profile.CreateSettings();
        TackleShopCatalog.Item driftwood = catalog.Find("driftwood_rod"), ironback = catalog.Find("ironback_rod"), stormbent = catalog.Find("stormbent_rod");
        Check(driftwood.Price == 300 && ironback.Price == 450 && stormbent.Price == 650, "The Rods' prices are not 300, 450 and 650 Gold.");
        Check(Array.TrueForAll(new[] { driftwood, ironback, stormbent }, rod => rod.Slot == EquipmentSlot.Rod), "A Rod effect sits on another category.");

        // Wearing nothing that affects Landing keeps the very same tuning.
        Check(ReferenceEquals(EquipmentPassiveRuntime.ApplyToLanding(plain, Array.Empty<TackleShopCatalog.Item>()), plain)
            && ReferenceEquals(EquipmentPassiveRuntime.ApplyToLanding(plain, new[] { catalog.Find("oakspool_reel") }), plain),
            "Equipment without a Landing effect changed the Landing tuning.");

        // Driftwood: the critical core is 50% wider; nothing else changes.
        var wide = EquipmentPassiveRuntime.ApplyToLanding(plain, new[] { driftwood });
        Check(Near(wide.CriticalShare, plain.CriticalShare * 1.5) && wide.CriticalMultiplier == plain.CriticalMultiplier && wide.StreakSlowStep == 0
            && wide.ZoneWidth == plain.ZoneWidth && wide.Attempts == plain.Attempts && wide.FishSpeed == plain.FishSpeed,
            "The Driftwood Rod did not only widen the critical core by 50%.");
        var wideRun = Begin(wide);
        Check(Near(wideRun.CriticalWidth, plain.CriticalWidth * 1.5) && Near(wideRun.ZoneWidth, plain.ZoneWidth), "The Driftwood Rod's core is not 50% wider in play.");

        // Stormbent: a critical hit is 30% stronger and the core 20% narrower.
        var storm = EquipmentPassiveRuntime.ApplyToLanding(plain, new[] { stormbent });
        Check(storm.CriticalMultiplier == Math.Round(plain.CriticalMultiplier * 1.3m, 4) && Near(storm.CriticalShare, plain.CriticalShare * .8),
            "The Stormbent Rod's critical is not 30% stronger with a 20% narrower core.");
        Check(Near(Begin(storm).CriticalWidth, plain.CriticalWidth * .8), "The Stormbent Rod's core is not 20% narrower in play.");
        decimal plainCritical = LandingScoring.Resolve(LandingAccuracy.Critical, 1, plain, Array.Empty<LandingRigMember>()).Points;
        decimal stormCritical = LandingScoring.Resolve(LandingAccuracy.Critical, 1, storm, Array.Empty<LandingRigMember>()).Points;
        decimal stormHit = LandingScoring.Resolve(LandingAccuracy.Hit, 1, storm, Array.Empty<LandingRigMember>()).Points;
        Check(stormCritical == plain.MaximumPoints * storm.CriticalMultiplier && stormCritical > plainCritical
            && stormHit == LandingScoring.Resolve(LandingAccuracy.Hit, 1, plain, Array.Empty<LandingRigMember>()).Points,
            "The Stormbent Rod did not strengthen only critical hits.");

        // Ironback: 10% slower per successful strike in a row, capped at 30%, reset by a Miss.
        var slow = EquipmentPassiveRuntime.ApplyToLanding(plain, new[] { ironback });
        Check(Near(slow.StreakSlowStep, .1) && Near(slow.StreakSlowMaximum, .3) && slow.CriticalShare == plain.CriticalShare
            && slow.CriticalMultiplier == plain.CriticalMultiplier, "The Ironback Rod's slowing is not 10% per strike up to 30%.");
        Check(Begin(plain).StreakMatters == false && Begin(slow).StreakMatters, "The streak chip would not show while the Ironback Rod is worn.");
        var run = Begin(slow); double clock = 0;
        Check(run.StreakSlowFraction == 0 && Near(Travel(run, ref clock), 1, .01), "The Ironback Rod slowed the fish before any strike.");
        double[] expected = { .1, .2, .3, .3 };
        foreach (double fraction in expected)
        {
            Check(StrikeWhen(run, ref clock, accuracy => accuracy != LandingAccuracy.Miss), "No successful strike was possible.");
            Check(Near(run.StreakSlowFraction, fraction) && Near(Travel(run, ref clock), 1 - fraction, .01),
                "The fish is not " + fraction * 100 + "% slower after " + run.Streak + " successful strikes in a row.");
        }
        Check(StrikeWhen(run, ref clock, accuracy => accuracy == LandingAccuracy.Miss) && run.Streak == 0 && run.StreakSlowFraction == 0
            && Near(Travel(run, ref clock), 1, .01), "A Miss did not reset the Ironback Rod's slowing.");
        Check(Begin(slow).StreakSlowFraction == 0, "The Ironback Rod's slowing carried over into the next landing.");

        // The controller freezes the worn Rod's effects into the expedition's Landing tuning.
        var owner = new GameObject("Rod effect verification"); owner.SetActive(false);
        try
        {
            var controller = owner.AddComponent<FishingRunController>();
            Set(controller, "landingChallengeProfile", profile);
            Set(controller, "descentMapProfile", AssetDatabase.LoadAssetAtPath<DescentMapProfile>(DescentProfilePath));
            string saved = null; string reason;
            var shop = new TackleShopRuntime(catalog, 10000, 0, () => saved, json => saved = json); Set(controller, "tackleShop", shop);
            Check(shop.TryPurchase("stormbent_rod", shop.Gold, 0, false, out reason) && shop.TryEquip("stormbent_rod", shop.Gold, 0, false, out reason),
                "The Stormbent Rod could not be bought and worn.");
            var prepare = typeof(FishingRunController).GetMethod("PrepareLandingSettings", BindingFlags.Instance | BindingFlags.NonPublic);
            Check((bool)prepare.Invoke(controller, null), "The controller rejected the Rod's Landing tuning.");
            var frozen = (LandingSettings)typeof(FishingRunController).GetField("landingSettings", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(controller);
            Check(frozen.CriticalMultiplier == storm.CriticalMultiplier && Near(frozen.CriticalShare, storm.CriticalShare),
                "The expedition's Landing tuning does not carry the worn Rod.");
            Check(shop.TryUnequip(EquipmentSlot.Rod, shop.Gold, 0, false, out reason) && (bool)prepare.Invoke(controller, null), "Unequipping the Rod failed.");
            frozen = (LandingSettings)typeof(FishingRunController).GetField("landingSettings", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(controller);
            Check(frozen.CriticalMultiplier == plain.CriticalMultiplier && frozen.CriticalShare == plain.CriticalShare,
                "The expedition's Landing tuning kept a Rod that is no longer worn.");
        }
        finally { UnityEngine.Object.DestroyImmediate(owner); }

        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "RodEffectRules.json", "{\"passed\":true,\"assertions\":" + checks + ",\"playerSavesTouched\":false}");
        return checks;
    }

    /// <summary>Starts a Steady landing (an untagged fixture) that cannot end during the check.</summary>
    private static LandingChallengeRuntime Begin(LandingSettings settings)
    {
        var run = new LandingChallengeRuntime();
        run.Begin(1, 1000000, settings, Array.Empty<LandingRigMember>(), new System.Random(7), 0, 20);
        return run;
    }

    /// <summary>Lets the strike freeze pass, then returns how far the fish's own clock moved over one second.</summary>
    private static double Travel(LandingChallengeRuntime run, ref double clock)
    {
        clock += 1; run.AdvanceTo(clock);
        var field = typeof(LandingChallengeRuntime).GetField("fishMotionTime", BindingFlags.Instance | BindingFlags.NonPublic);
        double before = (double)field.GetValue(run);
        clock += 1; run.AdvanceTo(clock);
        return (double)field.GetValue(run) - before;
    }

    /// <summary>Advances in small steps until the strike would grade as wanted, then strikes; false if that never happens.</summary>
    private static bool StrikeWhen(LandingChallengeRuntime run, ref double clock, Predicate<LandingAccuracy> wanted)
    {
        for (int step = 0; step < 20000; step++)
        {
            clock += .001; run.AdvanceTo(clock);
            if (!run.CanStrike) continue;
            var accuracy = LandingChallengeRuntime.Grade(run.FishPosition, run.FishWidth, run.ZonePosition, run.ZoneWidth, run.CriticalWidth);
            if (wanted(accuracy)) return run.TryStrike(run.Occurrence, run.Revision, clock) && wanted(run.LastScore.Accuracy);
        }
        return false;
    }

    /// <summary>Sets a private controller field on a disposable fixture.</summary>
    private static void Set(object owner, string name, object value)
    { owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value); }
    /// <summary>Compares track widths and rates within floating-point tolerance.</summary>
    private static bool Near(double a, double b, double tolerance = 1e-9) { return Math.Abs(a - b) <= tolerance; }
    /// <summary>Counts a passed assertion or stops at the first failure.</summary>
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); checks++; }
}
