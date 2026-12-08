using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

public enum LandingAccuracy { Miss, Hit, Critical }
public enum LandingAccuracyFilter { Successful, Hit, Critical, Miss }

/// <summary>An explicitly authored role ability; empty current creature lists grant no new abilities.</summary>
[Serializable]
public sealed class LandingRigEffectDefinition
{
    [UnityEngine.SerializeField] private string label;
    [UnityEngine.SerializeField] private LandingAccuracyFilter accuracy = LandingAccuracyFilter.Successful;
    [UnityEngine.SerializeField, UnityEngine.Min(0)] private float bonus;
    [UnityEngine.SerializeField, UnityEngine.Min(0)] private float multiplier = 1;
    [UnityEngine.SerializeField] private string adjacentTag;
    [UnityEngine.SerializeField] private string perContiguousOtherTag;

    /// <summary>Copies the role ability into encounter-owned immutable data; only an explicit Miss filter can score on misses.</summary>
    public LandingRigRule Snapshot()
    { return new LandingRigRule(label, accuracy, bonus, multiplier, adjacentTag, perContiguousOtherTag); }
}

/// <summary>Immutable generic scoring rule, separate from legacy weight/haul effects and illustrative species abilities.</summary>
public sealed class LandingRigRule
{
    public string Label { get; }
    public LandingAccuracyFilter Accuracy { get; }
    public decimal Bonus { get; }
    public decimal Multiplier { get; }
    public string AdjacentTag { get; }
    public string ContiguousTag { get; }
    public RigAbilityEffect Ability { get; private set; }
    public decimal Amount { get; private set; }
    public string Explanation { get; private set; } = "";
    public IReadOnlyList<int> SupportingIds { get; private set; } = Array.AsReadOnly(Array.Empty<int>());

    /// <summary>Validates nonnegative finite scoring modifiers before strikes can consume attempts.</summary>
    public LandingRigRule(string label, LandingAccuracyFilter accuracy, float bonus, float multiplier, string adjacentTag = null, string contiguousTag = null)
        : this(label, accuracy, FiniteAmount(bonus), FiniteAmount(multiplier), adjacentTag, contiguousTag)
    { }

    /// <summary>Preserves exact level-derived decimal scoring instead of converting it back through binary floating point.</summary>
    private LandingRigRule(string label, LandingAccuracyFilter accuracy, decimal bonus, decimal multiplier, string adjacentTag = null, string contiguousTag = null)
    {
        if (bonus < 0 || multiplier < 0 || !Enum.IsDefined(typeof(LandingAccuracyFilter), accuracy))
            throw new ArgumentException("Invalid landing scoring ability.");
        Label = string.IsNullOrWhiteSpace(label) ? "Rig effect" : label;
        Accuracy = accuracy; Bonus = bonus; Multiplier = multiplier;
        AdjacentTag = adjacentTag?.Trim(); ContiguousTag = contiguousTag?.Trim();
    }

    /// <summary>Creates a rule from exact resolved upgrade amounts.</summary>
    public static LandingRigRule Exact(string label, LandingAccuracyFilter accuracy, decimal bonus, decimal multiplier)
        => new LandingRigRule(label, accuracy, bonus, multiplier);
    /// <summary>Freezes a resolved data-driven effect while retaining its encounter conditions and trigger limits.</summary>
    public static LandingRigRule FromAbility(string label, RigAbilityEffect effect, decimal amount, string explanation = null, int[] supportingIds = null)
    {
        var rule = Exact(label, effect.Accuracy, effect.Kind == RigAbilityKind.LandingBonus ? amount : 0,
            effect.Kind == RigAbilityKind.LandingMultiplier ? checked(1 + amount) : 1);
        rule.Ability = effect; rule.Amount = amount; rule.Explanation = explanation ?? "";
        rule.SupportingIds = Array.AsReadOnly((int[])(supportingIds ?? Array.Empty<int>()).Clone()); return rule;
    }

    /// <summary>Tests encounter conditions against pre-strike state without consuming a once-only trigger.</summary>
    public bool IsEligible(LandingAccuracy accuracy, LandingRigMember source, LandingStrikeContext context)
    {
        if (!Matches(accuracy)) return false;
        if (Ability == null) return true;
        if (context == null) return Ability.Condition == RigStrikeCondition.Always && Ability.TriggerLimit == 0;
        if (Ability.TriggerLimit > 0 && context.Uses.TryGetValue(this, out int uses) && uses >= Ability.TriggerLimit) return false;
        switch (Ability.Condition)
        {
            case RigStrikeCondition.FirstSuccessful: return context.Successes == 0;
            case RigStrikeCondition.FirstCritical: return context.Criticals == 0;
            case RigStrikeCondition.PreviousCritical: return context.Previous == LandingAccuracy.Critical;
            case RigStrikeCondition.PreviousMiss: return context.Previous == LandingAccuracy.Miss;
            case RigStrikeCondition.HalfResistance: return context.Points >= context.Resistance / 2;
            case RigStrikeCondition.FinalAttempt: return context.Attempts == 1;
            case RigStrikeCondition.HigherRarity: return context.EncounterRarity > source.Rarity;
            case RigStrikeCondition.EncounterTag: return string.Equals(Ability.EncounterTag, context.EncounterTag, StringComparison.OrdinalIgnoreCase);
            case RigStrikeCondition.FirstHit: return context.Hits == 0;
            case RigStrikeCondition.FirstMiss: return context.Misses == 0;
            case RigStrikeCondition.TwoSuccessful: return context.Previous != null && context.Previous != LandingAccuracy.Miss;
            case RigStrikeCondition.EncounterRarity: return context.EncounterRarity == Ability.EncounterRarity;
            case RigStrikeCondition.EncounterRarityAtLeast: return context.EncounterRarity >= Ability.EncounterRarity;
            default: return true;
        }
    }
    /// <summary>Preserves validation behavior for existing floating-point authoring.</summary>
    private static decimal FiniteAmount(float amount)
    {
        if (float.IsNaN(amount) || float.IsInfinity(amount)) throw new ArgumentException("Landing amounts must be finite.");
        try { return (decimal)amount; } catch (OverflowException error) { throw new ArgumentException("Landing amount is too large.", error); }
    }

    /// <summary>Checks the exact accuracy window, excluding Miss from ordinary successful-strike bonuses.</summary>
    public bool Matches(LandingAccuracy result)
    {
        return Accuracy == LandingAccuracyFilter.Successful ? result != LandingAccuracy.Miss
            : Accuracy == LandingAccuracyFilter.Hit ? result == LandingAccuracy.Hit
            : Accuracy == LandingAccuracyFilter.Critical ? result == LandingAccuracy.Critical : result == LandingAccuracy.Miss;
    }
}

/// <summary>One already attached rig member's stable identity, tags and selected-role scoring rules.</summary>
public sealed class LandingRigMember
{
    public int Id { get; }
    public string Name { get; }
    public CatchAttachmentRole Role { get; }
    public int Level { get; }
    public CardRarity Rarity { get; }
    public IReadOnlyList<string> Tags { get; }
    public IReadOnlyList<LandingRigRule> Rules { get; }

    /// <summary>Copies arrays so later view/definition edits cannot change the encounter's scoring snapshot.</summary>
    public LandingRigMember(int id, string name, CatchAttachmentRole role, string[] tags, LandingRigRule[] rules, int level = 1, CardRarity rarity = CardRarity.Common)
    {
        Id = id; Name = name ?? "Creature"; Role = role; Level = level; Rarity = rarity;
        Tags = Array.AsReadOnly((string[])(tags ?? Array.Empty<string>()).Clone());
        Rules = Array.AsReadOnly((LandingRigRule[])(rules ?? Array.Empty<LandingRigRule>()).Clone());
    }

    /// <summary>Compares tags case-insensitively for both Catch and Bait members.</summary>
    public bool HasTag(string tag)
    {
        foreach (string current in Tags) if (string.Equals(current, tag, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
}

/// <summary>Read-only pre-strike conditions; the challenge commits history and trigger usage only after complete validation.</summary>
public sealed class LandingStrikeContext
{
    public decimal Points, Resistance;
    public int Attempts, Successes, Hits, Criticals, Misses;
    /// <summary>Successful strikes in a row before this one; any Miss resets it.</summary>
    public int Streak;
    public LandingAccuracy? Previous;
    public CardRarity EncounterRarity;
    public string EncounterTag;
    public IReadOnlyDictionary<LandingRigRule, int> Uses = new Dictionary<LandingRigRule, int>();
}

/// <summary>Attribution from one committed creature, retained with the strike for quick feedback and card highlighting.</summary>
public sealed class LandingContribution
{
    public int SourceId { get; }
    public string Label { get; }
    public decimal Bonus { get; }
    public decimal Multiplier { get; }
    public int Attempts { get; }
    public string Explanation { get; }
    public IReadOnlyList<int> SupportingIds { get; }
    /// <summary>Records a resolved contribution without retaining a live rig instance or rerunning its effect.</summary>
    public LandingContribution(int sourceId, string label, decimal bonus, decimal multiplier, int attempts = 0, string explanation = null, IReadOnlyList<int> supportingIds = null)
    {
        SourceId = sourceId; Label = label; Bonus = bonus; Multiplier = multiplier; Attempts = attempts;
        Explanation = string.IsNullOrWhiteSpace(explanation) ? label : explanation;
        var ids = new int[supportingIds?.Count ?? 0]; for (int i = 0; i < ids.Length; i++) ids[i] = supportingIds[i];
        SupportingIds = Array.AsReadOnly(ids);
    }
}

/// <summary>Immutable strike result; scoring resolves before presentation and is never repeated by animation.</summary>
public sealed class LandingScore
{
    public LandingAccuracy Accuracy { get; }
    public decimal Base { get; }
    public decimal Bonuses { get; }
    public decimal Multiplier { get; }
    public decimal Points { get; }
    /// <summary>Closeness of the fish's best point to the zone center at the strike: 1 at the center, 0 at the edge or outside.</summary>
    public double Precision { get; }
    /// <summary>Final whole-strike critical multiplier: 1 unless the strike was Critical.</summary>
    public decimal Critical { get; }
    /// <summary>Final whole-strike streak multiplier, applied after the critical one: 1 + bonus × earlier successful strikes in a row.</summary>
    public decimal Streak { get; }
    /// <summary>The strike after the whole Line has resolved, before the critical and streak multipliers.</summary>
    public decimal PointsBeforeCritical { get; }
    /// <summary>The strike before its streak multiplier: the Line's result × critical.</summary>
    public decimal PointsBeforeStreak => checked(PointsBeforeCritical * Critical);
    public IReadOnlyList<LandingContribution> Contributions { get; }
    /// <summary>
    /// Captures all score components without rounding away fractional multipliers. The Line resolves from the Rod end to the Line
    /// Tip: starting at the accuracy base, each contribution in order adds its bonus, then applies its multiplier. A critical
    /// multiplier, then the streak's, apply last to the whole strike. Bonuses and Multiplier are the totals of the contributions
    /// (their sum and product) and must agree with them; without scoring contributions they apply as (base + bonuses) × multiplier.
    /// </summary>
    public LandingScore(LandingAccuracy accuracy, decimal basis, decimal bonuses, decimal multiplier, LandingContribution[] contributions, double precision = 0, decimal critical = 1, decimal streak = 1)
    {
        if (critical < 1 || streak < 1) throw new ArgumentException("A critical or streak multiplier cannot reduce a strike.");
        Accuracy = accuracy; Base = basis; Bonuses = bonuses; Multiplier = multiplier; Precision = precision; Critical = critical; Streak = streak;
        Contributions = Array.AsReadOnly((LandingContribution[])(contributions ?? Array.Empty<LandingContribution>()).Clone());
        decimal sum = 0, product = 1; bool scoring = false;
        foreach (var item in Contributions)
        {
            if (item.Bonus == 0 && item.Multiplier == 1) continue;
            scoring = true; sum = checked(sum + item.Bonus); product = checked(product * item.Multiplier);
        }
        if (scoring && (sum != bonuses || product != multiplier))
            throw new ArgumentException("A strike's bonus and multiplier totals must match its contributions.");
        PointsBeforeCritical = scoring ? LineValue(basis, Contributions) : checked((basis + bonuses) * multiplier);
        Points = checked(PointsBeforeCritical * critical * streak);
    }

    /// <summary>Resolves the Line from the Rod end to the Line Tip: each contribution adds its bonus, then applies its multiplier.</summary>
    public static decimal LineValue(decimal basis, IReadOnlyList<LandingContribution> contributions)
    {
        decimal value = basis;
        foreach (var item in contributions) value = checked((value + item.Bonus) * item.Multiplier);
        return value;
    }
}

/// <summary>Pure positional scoring over an encounter snapshot; the encountered creature is never part of that snapshot.</summary>
public static class LandingScoring
{
    /// <summary>
    /// Whole-point accuracy base for a successful strike: the minimum at the zone's edge rising linearly to the maximum at its
    /// center (rounded half away from zero); a Miss has no base.
    /// </summary>
    public static decimal AccuracyBase(LandingAccuracy accuracy, double precision, LandingSettings settings)
    {
        if (accuracy == LandingAccuracy.Miss) return 0;
        decimal share = (decimal)Math.Max(0, Math.Min(1, precision));
        return Math.Round(settings.MinimumPoints + (settings.MaximumPoints - settings.MinimumPoints) * share, MidpointRounding.AwayFromZero);
    }

    /// <summary>Resolves eligible rules along the Line, from the Rod end (index 0) to the Line Tip, each creature's rules in authored
    /// order (see LandingScore.LineValue), then a critical hit's and the streak's whole-strike multipliers.</summary>
    public static LandingScore Resolve(LandingAccuracy accuracy, double precision, LandingSettings settings, IReadOnlyList<LandingRigMember> rig, LandingStrikeContext context = null)
    {
        decimal basis = AccuracyBase(accuracy, precision, settings);
        decimal bonus = 0, multiplier = 1;
        decimal substitutedBase = basis;
        var contributions = new List<LandingContribution>();
        for (int i = 0; i < rig.Count; i++)
        {
            LandingRigMember member = rig[i];
            foreach (var rule in member.Rules)
            {
                if (!rule.IsEligible(accuracy, member, context)) continue;
                if (rule.Ability != null && rule.Ability.Kind != RigAbilityKind.LandingBonus && rule.Ability.Kind != RigAbilityKind.LandingMultiplier
                    && rule.Ability.Kind != RigAbilityKind.PeakBase) continue;
                if (!string.IsNullOrWhiteSpace(rule.AdjacentTag)
                    && !(i > 0 && rig[i - 1].HasTag(rule.AdjacentTag))
                    && !(i + 1 < rig.Count && rig[i + 1].HasTag(rule.AdjacentTag))) continue;
                int count = 1;
                if (!string.IsNullOrWhiteSpace(rule.ContiguousTag))
                {
                    count = 0;
                    if (member.HasTag(rule.ContiguousTag))
                    {
                        for (int j = i - 1; j >= 0 && rig[j].HasTag(rule.ContiguousTag); j--) count++;
                        for (int j = i + 1; j < rig.Count && rig[j].HasTag(rule.ContiguousTag); j++) count++;
                    }
                    if (count == 0) continue;
                }
                // A streak-scaled rule grows with the successful strikes in a row, this one included.
                decimal growth = rule.Ability?.Scaling == RigStrikeScaling.ConsecutiveSuccesses ? (context?.Streak ?? 0) + 1 : 1;
                decimal amount = checked(rule.Bonus * count * growth), ruleMultiplier = growth == 1 ? rule.Multiplier : checked(1 + (rule.Multiplier - 1) * growth);
                if (rule.Ability?.Kind == RigAbilityKind.PeakBase)
                {
                    decimal nextBase = Math.Max(substitutedBase, checked(settings.MaximumPoints * rule.Amount));
                    amount = checked(nextBase - substitutedBase); substitutedBase = nextBase;
                }
                bonus = checked(bonus + amount); multiplier = checked(multiplier * ruleMultiplier);
                if (amount != 0 || ruleMultiplier != 1)
                    contributions.Add(new LandingContribution(member.Id, member.Name + ": " + rule.Label, amount, ruleMultiplier, 0, rule.Explanation, rule.SupportingIds));
            }
        }
        decimal critical = accuracy == LandingAccuracy.Critical ? settings.CriticalMultiplier : 1;
        // The streak rewards consistency: every earlier successful strike in a row adds to this successful strike's final multiplier.
        decimal streak = accuracy == LandingAccuracy.Miss || context == null ? 1 : checked(1 + settings.StreakBonus * context.Streak);
        return new LandingScore(accuracy, basis, bonus, multiplier, contributions.ToArray(), precision, critical, streak);
    }
}
