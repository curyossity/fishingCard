using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What an ability component does. The rule-benders change how the rig itself is read rather than scoring: CountsAsTag makes the
/// creatures it reaches count as Tag, CopyUpstreamTag adds the upstream neighbour's printed tag to the holder, CopyDownstreamAbility
/// uses the ability and level of the creature immediately downstream, LevelAura makes every creature act Amount levels higher, and
/// Devour eats a chosen neighbour when the holder is placed.
/// </summary>
public enum RigAbilityKind { LandingBonus, LandingMultiplier, ValueBonus, ValueMultiplier, ExtraAttempts, MissProtection, BlockInsertionBefore, BlockInsertionAfter, PeakBase, ZoneWidth, CriticalWidth, SlowInZone,
    CountsAsTag, CopyUpstreamTag, CopyDownstreamAbility, LevelAura, Devour }
public enum RigAbilityTrigger { Continuous, Acquired, Upgraded, Strike }
/// <summary>
/// How many positions an amount counts (index 0 is the Rod End). BothNeighbors counts 2 when both neighbours match the tag;
/// LastThree is active in the three positions nearest the Line Tip; AfterUntilTag counts every creature downstream, stopping
/// before the next creature with the tag; RodEndOthersTimesTag (only at the Rod End) counts the other creatures times the creatures
/// with the tag; Chain counts the unbroken same-tag run including the holder; AdjacentLevels sums the neighbours' levels;
/// DevouredLevels is the levels the holder has eaten.
/// </summary>
public enum RigPositionCount { Once, Adjacent, ContiguousOther, Before, After, Other, DifferentNeighbors, Center, LineTip, DistinctTagsBefore, DistinctOtherTags,
    BothNeighbors, LastThree, AfterUntilTag, RodEndOthersTimesTag, Chain, AdjacentLevels, DevouredLevels }
/// <summary>Who receives a value or tag grant: Chain is the holder's unbroken run of the target tag, WithinTwo every other creature up to two positions away.</summary>
public enum RigValueTarget { Self, Adjacent, Before, After, All, UntilNextSameTag, Chain, WithinTwo }
public enum RigStrikeCondition { Always, FirstSuccessful, FirstCritical, PreviousCritical, PreviousMiss, HalfResistance, FinalAttempt, HigherRarity, EncounterTag, FirstHit, FirstMiss, TwoSuccessful,
    EncounterRarity, EncounterRarityAtLeast }
/// <summary>Strike-time growth of a scoring amount: ConsecutiveSuccesses multiplies it by the successful strikes in a row, this one included.</summary>
public enum RigStrikeScaling { None, ConsecutiveSuccesses }

/// <summary>One authored creature ability with related components, stepped level progression and optional coefficient caps.</summary>
[Serializable]
public sealed class CreatureAbilityDefinition
{
    [SerializeField] private string name;
    [SerializeField, TextArea, Tooltip("Use {amount}, {multiplier}, {percent} and {attempts} to keep short descriptions aligned with current-level tuning.")] private string description;
    [SerializeField] private CreatureAbilityEffectDefinition[] effects = Array.Empty<CreatureAbilityEffectDefinition>();

    /// <summary>Copies authoring into immutable expedition data; empty abilities grant no invented effects.</summary>
    public RigAbilitySpec Snapshot()
    {
        var rules = new List<RigAbilityEffect>();
        foreach (var effect in effects ?? Array.Empty<CreatureAbilityEffectDefinition>())
            if (effect != null) rules.Add(effect.Snapshot());
        return new RigAbilitySpec(name, description, rules.ToArray());
    }
}

/// <summary>Data-driven component of a single ability; multiplier amounts are additive growth above x1.</summary>
[Serializable]
public sealed class CreatureAbilityEffectDefinition
{
    [SerializeField] private RigAbilityKind kind;
    [SerializeField] private RigAbilityTrigger trigger;
    [SerializeField] private LandingAccuracyFilter accuracy;
    [SerializeField, Min(0)] private float amount;
    [SerializeField, Min(0), Tooltip("Linear growth per level for utility effects. Landing Point bonuses and multipliers must leave this at 0: they follow the shared level curves (RigAbilityEffect.LevelCurve / MultiplierCurve).")] private float amountPerLevel;
    [SerializeField] private RigPositionCount count;
    [SerializeField] private string tag;
    [SerializeField] private bool perPosition = true;
    [SerializeField] private RigValueTarget valueTarget;
    [SerializeField] private string targetTag;
    [SerializeField] private RigStrikeCondition condition;
    [SerializeField] private string encounterTag;
    [SerializeField, Min(0)] private int triggerLimit;
    [SerializeField, Min(1)] private int levelsPerIncrement = 1;
    [SerializeField, Min(0)] private float maximumAmount;
    [SerializeField, Min(0), Tooltip("Base amount used instead of Amount while the holder is the Line Tip; 0 keeps Amount.")] private float lineTipAmount;
    [SerializeField, Min(0), Tooltip("Counted positions needed per unit (2 = one per two creatures); 0 or 1 counts every position.")] private int positionsPerUnit = 1;
    [SerializeField, Tooltip("The encountered creature's rarity for the EncounterRarity conditions.")] private CardRarity encounterRarity;
    [SerializeField] private RigStrikeScaling scaling;

    /// <summary>Validates effect boundaries before any rig or reward state can change.</summary>
    public RigAbilityEffect Snapshot() => new RigAbilityEffect(kind, trigger, accuracy, amount, amountPerLevel, count, tag, perPosition, valueTarget, targetTag,
        condition, encounterTag, triggerLimit, levelsPerIncrement == 0 ? 1 : levelsPerIncrement, maximumAmount, lineTipAmount,
        positionsPerUnit < 1 ? 1 : positionsPerUnit, encounterRarity, scaling);
}

/// <summary>Frozen primary ability; its components are shared safely by independent previews and result snapshots.</summary>
public sealed class RigAbilitySpec
{
    public string Name { get; }
    public string Description { get; }
    public IReadOnlyList<RigAbilityEffect> Effects { get; }
    /// <summary>Copies components so authoring changes cannot mutate an attached creature's progression.</summary>
    public RigAbilitySpec(string name, string description, RigAbilityEffect[] effects)
    {
        Name = string.IsNullOrWhiteSpace(name) ? "Ability unassigned" : name;
        Description = description ?? "";
        Effects = Array.AsReadOnly((RigAbilityEffect[])(effects ?? Array.Empty<RigAbilityEffect>()).Clone());
    }
}

/// <summary>Immutable ability component with explicit scope, trigger and upgrade scaling.</summary>
public sealed class RigAbilityEffect
{
    public RigAbilityKind Kind { get; }
    public RigAbilityTrigger Trigger { get; }
    public LandingAccuracyFilter Accuracy { get; }
    public decimal BaseAmount { get; }
    public decimal PerLevel { get; }
    public RigPositionCount Count { get; }
    public string Tag { get; }
    public bool PerPosition { get; }
    public RigValueTarget ValueTarget { get; }
    public string TargetTag { get; }
    public RigStrikeCondition Condition { get; }
    public string EncounterTag { get; }
    public int TriggerLimit { get; }
    public int LevelsPerIncrement { get; }
    public decimal MaximumAmount { get; }
    /// <summary>Base amount while the holder is the Line Tip (0 = no change).</summary>
    public decimal LineTipAmount { get; }
    public int PositionsPerUnit { get; }
    public CardRarity EncounterRarity { get; }
    public RigStrikeScaling Scaling { get; }
    /// <summary>Rule-benders change how the rig is read; they never score, grant value or assist directly.</summary>
    public bool IsRuleBender => Kind == RigAbilityKind.CountsAsTag || Kind == RigAbilityKind.CopyUpstreamTag || Kind == RigAbilityKind.CopyDownstreamAbility
        || Kind == RigAbilityKind.LevelAura || Kind == RigAbilityKind.Devour;

    /// <summary>Rejects invalid enum/numeric authoring and unsupported triggers rather than silently ignoring it.</summary>
    public RigAbilityEffect(RigAbilityKind kind, RigAbilityTrigger trigger, LandingAccuracyFilter accuracy, float amount, float perLevel,
        RigPositionCount count = RigPositionCount.Once, string tag = null, bool perPosition = true,
        RigValueTarget target = RigValueTarget.Self, string targetTag = null, RigStrikeCondition condition = RigStrikeCondition.Always,
        string encounterTag = null, int triggerLimit = 0, int levelsPerIncrement = 1, float maximumAmount = 0, float lineTipAmount = 0,
        int positionsPerUnit = 1, CardRarity encounterRarity = CardRarity.Common, RigStrikeScaling scaling = RigStrikeScaling.None)
    {
        if (!Enum.IsDefined(typeof(RigAbilityKind), kind) || !Enum.IsDefined(typeof(RigAbilityTrigger), trigger)
            || !Enum.IsDefined(typeof(RigPositionCount), count) || !Enum.IsDefined(typeof(RigValueTarget), target)
            || !Enum.IsDefined(typeof(LandingAccuracyFilter), accuracy) || float.IsNaN(amount) || float.IsInfinity(amount)
            || float.IsNaN(perLevel) || float.IsInfinity(perLevel) || amount < 0 || perLevel < 0)
            throw new ArgumentException("Creature abilities require supported operations and finite nonnegative scaling.");
        if (!Enum.IsDefined(typeof(RigStrikeCondition), condition) || triggerLimit < 0 || levelsPerIncrement < 1
            || float.IsNaN(maximumAmount) || float.IsInfinity(maximumAmount) || maximumAmount < 0 || maximumAmount > 0 && maximumAmount < amount)
            throw new ArgumentException("Invalid ability condition, trigger limit or level progression.");
        if (float.IsNaN(lineTipAmount) || float.IsInfinity(lineTipAmount) || lineTipAmount < 0 || positionsPerUnit < 1
            || !Enum.IsDefined(typeof(CardRarity), encounterRarity) || !Enum.IsDefined(typeof(RigStrikeScaling), scaling))
            throw new ArgumentException("Invalid Line Tip amount, position divisor, encounter rarity or strike scaling.");
        if (kind == RigAbilityKind.Devour ? trigger != RigAbilityTrigger.Acquired || amount != 1 || perLevel != 0
            : trigger != RigAbilityTrigger.Continuous && trigger != RigAbilityTrigger.Strike && (kind != RigAbilityKind.ValueBonus || target != RigValueTarget.Self))
            throw new ArgumentException("Acquired/Upgraded triggers support self sale-value grants and a single Devour on placement only.");
        if ((kind == RigAbilityKind.CountsAsTag || kind == RigAbilityKind.CopyUpstreamTag || kind == RigAbilityKind.CopyDownstreamAbility || kind == RigAbilityKind.LevelAura)
            && trigger != RigAbilityTrigger.Continuous)
            throw new ArgumentException("Rule-benders apply continuously.");
        if (kind == RigAbilityKind.CountsAsTag && (target != RigValueTarget.WithinTwo && target != RigValueTarget.Self
            || !Array.Exists(CreatureTagVocabulary.All, t => string.Equals(t, tag?.Trim(), StringComparison.OrdinalIgnoreCase))))
            throw new ArgumentException("Counts-as grants require a supported tag and a Self or WithinTwo reach.");
        if (trigger == RigAbilityTrigger.Strike && kind != RigAbilityKind.ExtraAttempts)
            throw new ArgumentException("Strike grants support additional attempts only.");
        if (trigger == RigAbilityTrigger.Strike && triggerLimit < 1)
            throw new ArgumentException("Strike attempt grants require a finite per-encounter trigger limit.");
        bool scoring = kind == RigAbilityKind.LandingBonus || kind == RigAbilityKind.LandingMultiplier || kind == RigAbilityKind.PeakBase;
        if (scaling != RigStrikeScaling.None && !scoring)
            throw new ArgumentException("Strike scaling requires a scoring rule.");
        if ((condition != RigStrikeCondition.Always || triggerLimit > 0) && !scoring && trigger != RigAbilityTrigger.Strike)
            throw new ArgumentException("Encounter conditions and trigger limits require a scoring rule or strike grant.");
        if (scoring && trigger != RigAbilityTrigger.Continuous)
            throw new ArgumentException("Scoring rules must use the continuous strike evaluator.");
        if (FollowsLevelCurve(kind) && (perLevel != 0 || levelsPerIncrement != 1))
            throw new ArgumentException("Landing Point bonuses and multipliers grow by the shared level curves, not by per-level amounts.");
        bool wholeUnits = kind == RigAbilityKind.ValueBonus || kind == RigAbilityKind.ExtraAttempts || kind == RigAbilityKind.MissProtection
            || kind == RigAbilityKind.BlockInsertionBefore || kind == RigAbilityKind.BlockInsertionAfter || kind == RigAbilityKind.LevelAura;
        if (wholeUnits && (amount % 1 != 0 || perLevel % 1 != 0 || maximumAmount % 1 != 0 || lineTipAmount % 1 != 0))
            throw new ArgumentException("Value, attempt and restriction components require whole-unit scaling; no rounding rule is implied.");
        if (kind == RigAbilityKind.ValueMultiplier && (amount % 1 != 0 || perLevel % 1 != 0))
            throw new ArgumentException("Fractional sale multipliers need an explicit economy rounding policy.");
        if ((kind == RigAbilityKind.ZoneWidth || kind == RigAbilityKind.CriticalWidth || kind == RigAbilityKind.SlowInZone)
            && (trigger != RigAbilityTrigger.Continuous || maximumAmount <= 0 || maximumAmount > .95f))
            throw new ArgumentException("Motion and zone assistance require a continuous rule capped at 95% or less.");
        if (condition == RigStrikeCondition.EncounterTag && !Array.Exists(CreatureTagVocabulary.All, t => string.Equals(t, encounterTag, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Encounter conditions require a supported creature tag.");
        Kind = kind; Trigger = trigger; Accuracy = accuracy; BaseAmount = (decimal)amount; PerLevel = (decimal)perLevel;
        Count = count; Tag = tag?.Trim(); PerPosition = perPosition; ValueTarget = target; TargetTag = targetTag?.Trim();
        Condition = condition; EncounterTag = encounterTag; TriggerLimit = triggerLimit; LevelsPerIncrement = levelsPerIncrement; MaximumAmount = (decimal)maximumAmount;
        LineTipAmount = (decimal)lineTipAmount; PositionsPerUnit = positionsPerUnit; EncounterRarity = encounterRarity; Scaling = scaling;
    }
    /// <summary>Whether a kind's amount grows by the shared level curves: Landing Point bonuses and multipliers do, so levelling the
    /// creatures that score is what lets a run's rig snowball; utility effects (attempts, protection, zone help, sale value, level
    /// aura) grow linearly by their authored per-level amount instead.</summary>
    public static bool FollowsLevelCurve(RigAbilityKind kind) => kind == RigAbilityKind.LandingBonus || kind == RigAbilityKind.LandingMultiplier;

    /// <summary>The Landing Point bonus curve, (L² + 1) / 2: ×1, ×2.5, ×5, ×8.5, ×13, ×18.5… Each level-up adds base × (L − ½),
    /// so every level is worth more than the last (a +2 bonus grows +2, +5, +10, +17, +26).</summary>
    public static decimal LevelCurve(int level)
    {
        if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
        return checked(((decimal)level * level + 1) / 2);
    }

    /// <summary>The multiplier curve: a multiplier's extra part grows with the level (×1.3 becomes ×1.6, ×1.9, ×2.2…). It is
    /// gentler than the bonus curve because multipliers compound with each other and with the already-growing bonuses.</summary>
    public static decimal MultiplierCurve(int level)
    {
        if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
        return level;
    }

    /// <summary>Levels have no gameplay cap; checked arithmetic rejects unsupported numeric overflow atomically. At the Line Tip
    /// an authored Line Tip amount replaces the base amount. Landing Point bonuses follow LevelCurve rounded up to whole points;
    /// a multiplier's extra part (×1.3 is 0.3) follows MultiplierCurve to two decimals.</summary>
    public decimal Amount(int level, bool atLineTip = false)
    {
        if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
        decimal baseAmount = atLineTip && LineTipAmount > 0 ? LineTipAmount : BaseAmount;
        decimal value = Kind == RigAbilityKind.LandingBonus ? Math.Ceiling(checked(baseAmount * LevelCurve(level)))
            : Kind == RigAbilityKind.LandingMultiplier ? Math.Round(checked(baseAmount * MultiplierCurve(level)), 2, MidpointRounding.AwayFromZero)
            : checked(baseAmount + PerLevel * ((level - 1) / LevelsPerIncrement));
        return MaximumAmount > 0 ? Math.Min(value, MaximumAmount) : value;
    }
}
