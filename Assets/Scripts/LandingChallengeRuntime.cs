using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// The fish's movement, set by the encounter creature's tag so a player can learn it: Schooling moves Steady, Predator
/// Bursts, Elusive is Erratic, Anchored is Tethered and Armored is Plodding. Every rarity of a tag moves the same way.
/// </summary>
public enum LandingMovementPattern { Steady, Burst, Erratic, Tethered, Plodding }
public enum LandingChallengeState { Inactive, Active, Succeeded, Failed }

/// <summary>Owns encounter-local timing, attempts and scoring independently of Unity UI and artwork.</summary>
public sealed class LandingChallengeRuntime
{
    private LandingSettings settings;
    private IReadOnlyList<LandingRigMember> rig = Array.Empty<LandingRigMember>();
    private double lastClock, motionTime, fishPhase, feedbackRemaining;
    private int protectedMisses;
    private readonly Dictionary<LandingRigRule, int> triggerUses = new Dictionary<LandingRigRule, int>();
    private LandingAccuracy? previousAccuracy;
    private int successfulStrikes, hitStrikes, criticalStrikes, misses, streak;
    private CardRarity encounterRarity;
    private string encounterTag;
    private double zoneWidth, criticalWidth, fishSlow, fishMotionTime, integratedTime;
    private bool integrateFish;
    private const double IntegrationStep = 1.0 / 240.0;
    public int ProtectedMissesRemaining => protectedMisses;
    public int InitialAttempts { get; private set; }
    public bool LastMissProtected { get; private set; }
    public long Occurrence { get; private set; }
    public long Revision { get; private set; }
    public int EncounterRevision { get; private set; }
    public LandingChallengeState State { get; private set; }
    public LandingMovementPattern Pattern { get; private set; }
    public decimal Resistance { get; private set; }
    public decimal Points { get; private set; }
    public int AttemptsRemaining { get; private set; }
    public LandingScore LastScore { get; private set; }
    public string Error { get; private set; }
    public double FishPosition { get; private set; }
    public double ZonePosition { get; private set; }
    /// <summary>Width of the moving fish; its whole covered interval counts, by its best-placed point.</summary>
    public double FishWidth => settings?.FishWidth ?? 0;
    /// <summary>Frozen accuracy bases at the zone's edge and center; zero before the first challenge.</summary>
    public decimal MinimumPoints => settings?.MinimumPoints ?? 0;
    public decimal MaximumPoints => settings?.MaximumPoints ?? 0;
    public decimal CriticalMultiplier => settings?.CriticalMultiplier ?? 1;
    /// <summary>Successful strikes in a row so far this encounter (a Miss resets it).</summary>
    public int Streak => streak;
    /// <summary>The profile's global streak multiplier the next successful strike would get (1 while the profile's bonus is off).</summary>
    public decimal NextStreakMultiplier => 1 + (settings?.StreakBonus ?? 0) * streak;
    /// <summary>Whether the streak matters this encounter: the profile has a global streak bonus, the equipped Rod slows the fish
    /// with it, or a rig ability grows with successful strikes in a row (the Stormjaw Tuna's Frenzy).</summary>
    public bool StreakMatters => (settings?.StreakBonus ?? 0) > 0 || (settings?.StreakSlowStep ?? 0) > 0
        || rig.Any(m => m.Rules.Any(r => r.Ability?.Scaling == RigStrikeScaling.ConsecutiveSuccesses));
    /// <summary>Assisted zone width and its hidden centered critical core, both in track units.</summary>
    public double ZoneWidth => zoneWidth;
    public double CriticalWidth => criticalWidth;
    public double ZoneGrowth => settings == null ? 0 : zoneWidth / settings.ZoneWidth - 1;
    public double CriticalGrowth => settings == null ? 0 : criticalWidth / settings.CriticalWidth - 1;
    public double FishSlowFraction => fishSlow;
    /// <summary>How much the equipped Rod slows the fish now, from the successful strikes in a row (0 after a Miss).</summary>
    public double StreakSlowFraction => settings == null ? 0 : Math.Min(settings.StreakSlowMaximum, settings.StreakSlowStep * streak);
    public bool IsTelegraphingBurst { get; private set; }
    public bool CanStrike => State == LandingChallengeState.Active && feedbackRemaining <= 0 && Error == null;
    public IReadOnlyList<LandingRigMember> Rig => rig;

    /// <summary>Starts a fresh occurrence from immutable tuning and only previously attached rig members.</summary>
    public void Begin(int encounterRevision, decimal resistance, LandingSettings tuning, LandingRigMember[] members, Random random, double clock, int extraAttempts = 0, int missProtection = 0, CardDefinition encounter = null)
    {
        if (tuning == null || random == null || resistance <= 0 || !Finite(clock) || clock < 0 || extraAttempts < 0 || missProtection < 0)
            throw new ArgumentException("Landing requires validated tuning, Resistance, randomness and a finite clock.");
        var snapshot = (LandingRigMember[])(members ?? Array.Empty<LandingRigMember>()).Clone();
        var ids = new HashSet<int>();
        foreach (var member in snapshot)
            if (member == null || !ids.Add(member.Id)) throw new ArgumentException("Rig snapshot requires unique attached instance identities.");
        int attempts = checked(tuning.Attempts + extraAttempts);
        Reset();
        settings = tuning; rig = Array.AsReadOnly(snapshot); Resistance = resistance;
        encounterRarity = encounter?.Rarity ?? CardRarity.Common;
        encounterTag = encounter?.Tags != null && encounter.Tags.Length == 1 ? encounter.Tags[0] : null;
        double zoneGrowth = 0, criticalGrowth = 0;
        foreach (var member in rig)
            foreach (var rule in member.Rules)
            {
                if (rule.Ability == null) continue;
                if (rule.Ability.Kind == RigAbilityKind.ZoneWidth) zoneGrowth += (double)rule.Amount;
                if (rule.Ability.Kind == RigAbilityKind.CriticalWidth) criticalGrowth += (double)rule.Amount;
                if (rule.Ability.Kind == RigAbilityKind.SlowInZone) fishSlow = Math.Max(fishSlow, (double)rule.Amount);
            }
        fishSlow = Math.Min(tuning.MaximumFishSlow, fishSlow);
        integrateFish = fishSlow > 0 || tuning.StreakSlowStep > 0;
        zoneWidth = Math.Min(Math.Max(tuning.MaximumAssistedZoneWidth, tuning.ZoneWidth), tuning.ZoneWidth * (1 + Math.Min(tuning.MaximumZoneGrowth, zoneGrowth)));
        // The critical core keeps its authored size when the zone widens; only critical assistance grows it, never beyond the zone.
        criticalWidth = Math.Min(zoneWidth, tuning.CriticalWidth * (1 + Math.Min(tuning.MaximumZoneGrowth, criticalGrowth)));
        EncounterRevision = encounterRevision; AttemptsRemaining = InitialAttempts = attempts; protectedMisses = missProtection;
        Pattern = PatternFor(encounterTag); fishPhase = random.NextDouble() * 4;
        lastClock = clock; State = LandingChallengeState.Active; UpdatePositions();
    }

    /// <summary>Advances motion from an absolute monotonic clock, excluding the brief scoring freeze even across a long frame.</summary>
    public void AdvanceTo(double clock)
    {
        if (State != LandingChallengeState.Active || !Finite(clock) || clock < lastClock) return;
        double delta = clock - lastClock; lastClock = clock;
        double frozen = Math.Min(delta, feedbackRemaining);
        feedbackRemaining -= frozen; motionTime += delta - frozen;
        UpdateAssistedPositions();
    }

    /// <summary>Excludes an explicitly owned presentation interval from motion without changing scoring or outcome.</summary>
    public void HoldPresentationClock(double clock)
    {
        if (!Finite(clock) || clock < lastClock) return;
        lastClock = clock;
        feedbackRemaining = 0;
    }

    /// <summary>Evaluates exact strike-time overlap, computes the complete score, then consumes one attempt and resolves a terminal outcome.</summary>
    public bool TryStrike(long occurrence, long revision, double clock)
    {
        if (occurrence != Occurrence || revision != Revision || State != LandingChallengeState.Active
            || !Finite(clock) || clock < lastClock || Error != null) return false;
        AdvanceTo(clock);
        if (!CanStrike) return false;
        LandingScore score; decimal total; int granted = 0;
        var used = new List<LandingRigRule>();
        var attemptContributions = new List<LandingContribution>();
        var context = new LandingStrikeContext { Points = Points, Resistance = Resistance, Attempts = AttemptsRemaining,
            Successes = successfulStrikes, Hits = hitStrikes, Criticals = criticalStrikes, Misses = misses, Streak = streak,
            Previous = previousAccuracy, EncounterRarity = encounterRarity, EncounterTag = encounterTag, Uses = triggerUses };
        try
        {
            var accuracy = Grade(FishPosition, FishWidth, ZonePosition, ZoneWidth, CriticalWidth);
            double precision = Precision(FishPosition, FishWidth, ZonePosition, ZoneWidth);
            score = LandingScoring.Resolve(accuracy, precision, settings, rig, context); total = checked(Points + score.Points);
            foreach (var member in rig)
                foreach (var rule in member.Rules)
                    if (rule.Ability != null && rule.IsEligible(accuracy, member, context))
                    {
                        if (rule.Ability.Trigger == RigAbilityTrigger.Strike && rule.Ability.Kind == RigAbilityKind.ExtraAttempts)
                        {
                            granted = checked(granted + (int)rule.Amount);
                            attemptContributions.Add(new LandingContribution(member.Id, member.Name + ": " + rule.Label, 0, 1, (int)rule.Amount, rule.Explanation, rule.SupportingIds));
                        }
                        if (rule.Ability.TriggerLimit > 0) used.Add(rule);
                    }
            _ = checked(AttemptsRemaining + granted);
            if (attemptContributions.Count > 0)
            {
                var contributions = new List<LandingContribution>(score.Contributions); contributions.AddRange(attemptContributions);
                score = new LandingScore(score.Accuracy, score.Base, score.Bonuses, score.Multiplier, contributions.ToArray(), score.Precision, score.Critical, score.Streak);
            }
        }
        catch (OverflowException) { Error = "Landing scoring exceeds supported decimal precision. Check authored bonuses and multipliers."; return false; }
        LastScore = score; Points = total; LastMissProtected = score.Accuracy == LandingAccuracy.Miss && protectedMisses > 0;
        if (LastMissProtected) protectedMisses--; else AttemptsRemaining--;
        AttemptsRemaining += granted;
        foreach (var rule in used) triggerUses[rule] = triggerUses.TryGetValue(rule, out int uses) ? uses + 1 : 1;
        if (score.Accuracy == LandingAccuracy.Miss) { misses++; streak = 0; }
        else { successfulStrikes++; streak++; if (score.Accuracy == LandingAccuracy.Hit) hitStrikes++; else criticalStrikes++; }
        previousAccuracy = score.Accuracy;
        Revision++;
        feedbackRemaining = settings.FeedbackSeconds;
        // Success takes precedence on the final attempt; presentation never delays the authoritative outcome.
        if (Points >= Resistance) State = LandingChallengeState.Succeeded;
        else if (AttemptsRemaining == 0) State = LandingChallengeState.Failed;
        return true;
    }

    /// <summary>
    /// Distance from the zone's center to the closest point the fish covers: 0 whenever any part of the fish is over the
    /// center. A strike always counts the fish's best-placed point.
    /// </summary>
    public static double Reach(double fish, double fishWidth, double zone) => Math.Max(0, Math.Abs(fish - zone) - fishWidth * .5);

    /// <summary>
    /// Grades the fish's covered interval against the zone by its best point: any overlap with the hidden centered critical
    /// core is Critical, any other overlap with the zone (its edges included) is a Hit, and no overlap is a Miss.
    /// </summary>
    public static LandingAccuracy Grade(double fish, double fishWidth, double zone, double zoneWidth, double criticalWidth)
    {
        double reach = Reach(fish, fishWidth, zone);
        if (reach <= criticalWidth * .5) return LandingAccuracy.Critical;
        return reach <= zoneWidth * .5 ? LandingAccuracy.Hit : LandingAccuracy.Miss;
    }

    /// <summary>How close the fish's best point is to the zone's center: 1 at the exact center, 0 at its edge and beyond.</summary>
    public static double Precision(double fish, double fishWidth, double zone, double zoneWidth)
    {
        if (zoneWidth <= 0) return 0;
        return Math.Max(0, Math.Min(1, 1 - Reach(fish, fishWidth, zone) / (zoneWidth * .5)));
    }

    /// <summary>
    /// The movement a creature's tag gives it. The random start phase still varies each landing; only the pattern is fixed.
    /// An encounter without a single canonical tag (isolated fixtures) moves Steady.
    /// </summary>
    public static LandingMovementPattern PatternFor(string tag)
    {
        switch (tag)
        {
            case CreatureTagVocabulary.Predator: return LandingMovementPattern.Burst;
            case CreatureTagVocabulary.Elusive: return LandingMovementPattern.Erratic;
            case CreatureTagVocabulary.Anchored: return LandingMovementPattern.Tethered;
            case CreatureTagVocabulary.Armored: return LandingMovementPattern.Plodding;
            default: return LandingMovementPattern.Steady;
        }
    }

    /// <summary>Invalidates stale commands and clears all encounter-local points, effects and movement state.</summary>
    public void Reset()
    {
        Occurrence++; Revision++; State = LandingChallengeState.Inactive;
        settings = null; rig = Array.Empty<LandingRigMember>(); Resistance = Points = 0;
        AttemptsRemaining = InitialAttempts = protectedMisses = 0; LastMissProtected = false; LastScore = null; Error = null;
        motionTime = lastClock = feedbackRemaining = fishPhase = 0;
        FishPosition = ZonePosition = .5; IsTelegraphingBurst = false;
        triggerUses.Clear(); previousAccuracy = null; successfulStrikes = hitStrikes = criticalStrikes = misses = streak = 0;
        encounterTag = null; encounterRarity = CardRarity.Common;
        zoneWidth = criticalWidth = fishSlow = fishMotionTime = integratedTime = 0; integrateFish = false;
    }

    /// <summary>
    /// Integrates the fish's slowing on a fixed clock grid so results do not depend on render-frame subdivision: a rig's
    /// in-zone slowing and the equipped Rod's streak slowing combine, never beyond the profile's fish-slow limit.
    /// </summary>
    private void UpdateAssistedPositions()
    {
        if (!integrateFish) { UpdatePositions(); return; }
        double target = motionTime;
        while (integratedTime + IntegrationStep <= target)
        {
            SamplePositions(integratedTime, fishMotionTime);
            fishMotionTime += IntegrationStep * FishRate(Math.Abs(FishPosition - ZonePosition) <= ZoneWidth * .5);
            integratedTime += IntegrationStep;
        }
        SamplePositions(integratedTime, fishMotionTime);
        bool overlap = Math.Abs(FishPosition - ZonePosition) <= ZoneWidth * .5;
        SamplePositions(target, fishMotionTime + (target - integratedTime) * FishRate(overlap));
    }

    /// <summary>The fish's speed as a share of its pattern's speed, given whether it is inside the zone.</summary>
    private double FishRate(bool inZone)
    {
        double rate = (inZone ? 1 - fishSlow : 1) * (1 - StreakSlowFraction);
        return Math.Max(1 - settings.MaximumFishSlow, rate);
    }

    /// <summary>Samples deterministic learnable motion; the tag sets the pattern and only the start phase is drawn, once, at encounter start.</summary>
    private void UpdatePositions()
    {
        SamplePositions(motionTime, motionTime);
    }

    /// <summary>Samples separate fish and zone clocks while preserving each authored learnable movement pattern.</summary>
    private void SamplePositions(double zoneTime, double fishTime)
    {
        ZonePosition = ZoneWidth * .5 + (1 - ZoneWidth)
            * (.5 + .5 * Math.Sin(zoneTime * 2 * Math.PI / settings.ZonePeriod));
        double t = fishTime + fishPhase;
        double position;
        IsTelegraphingBurst = false;
        if (Pattern == LandingMovementPattern.Steady) position = Reflect(t * settings.FishSpeed);
        else if (Pattern == LandingMovementPattern.Burst)
        {
            var movement = settings.Motion;
            double normal = movement.NormalSeconds, warning = movement.WarningSeconds, burst = movement.BurstSeconds;
            double cycle = normal + warning + burst;
            double phase = t % cycle;
            IsTelegraphingBurst = phase >= normal && phase < normal + warning;
            double distance = Math.Floor(t / cycle) * (normal + warning * movement.WarningMultiplier + burst * movement.BurstMultiplier);
            distance += Math.Min(phase, normal);
            distance += Math.Min(Math.Max(phase - normal, 0), warning) * movement.WarningMultiplier;
            distance += Math.Max(phase - normal - warning, 0) * movement.BurstMultiplier;
            position = Reflect(distance * settings.FishSpeed);
        }
        else if (Pattern == LandingMovementPattern.Tethered) position = Tethered(t, settings.Motion.Tether);
        else if (Pattern == LandingMovementPattern.Plodding) position = Plodding(t, settings.Motion.Plod);
        else
        {
            var keys = settings.Motion.ErraticPositions;
            double cursor = t / settings.Motion.ErraticStepSeconds;
            int segment = (int)(Math.Floor(cursor) % (keys.Count - 1));
            double blend = cursor - Math.Floor(cursor);
            position = keys[segment] + (keys[segment + 1] - keys[segment]) * blend;
        }
        FishPosition = settings.FishWidth * .5 + position * (1 - settings.FishWidth);
    }

    /// <summary>Sways around the current anchor, then glides (smoothstep) to the next one; the sway never stops, so motion stays continuous.</summary>
    private static double Tethered(double t, LandingTetherSettings tether)
    {
        var anchors = tether.Anchors;
        double cycle = tether.HoldSeconds + tether.ShiftSeconds;
        int legs = anchors.Count - 1;
        int leg = (int)(Math.Floor(t / cycle) % legs);
        double into = t % cycle;
        double blend = Math.Max(0, into - tether.HoldSeconds) / tether.ShiftSeconds;
        blend = blend * blend * (3 - 2 * blend);
        double anchor = anchors[leg] + (anchors[leg + 1] - anchors[leg]) * blend;
        return anchor + tether.SwayAmplitude * Math.Sin(t * 2 * Math.PI / tether.SwayPeriod);
    }

    /// <summary>Equal heavy steps: each eases one step length forward (smoothstep) then rests, reflected at the track ends.</summary>
    private static double Plodding(double t, LandingPlodSettings plod)
    {
        double cycle = plod.StepSeconds + plod.RestSeconds;
        double steps = Math.Floor(t / cycle);
        double push = Math.Min(1, (t - steps * cycle) / plod.StepSeconds);
        push = push * push * (3 - 2 * push);
        return Reflect((steps + push) * plod.StepLength);
    }

    /// <summary>Reflects an analytical travel distance at each track endpoint without frame-step overshoot.</summary>
    private static double Reflect(double distance) { return 1 - Math.Abs(distance % 2 - 1); }
    /// <summary>Rejects invalid timestamps without modifying the encounter clock.</summary>
    private static bool Finite(double value) { return !double.IsNaN(value) && !double.IsInfinity(value); }
}
