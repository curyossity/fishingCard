using System;
using UnityEngine;

/// <summary>Authored prototype tuning; an expedition receives a validated immutable copy.</summary>
[CreateAssetMenu(fileName = "LandingChallenge", menuName = "Fishing Cards/Landing Challenge Profile")]
public sealed class LandingChallengeProfile : ScriptableObject
{
    [SerializeField, Min(1)] private int attempts = 4;
    [SerializeField, Min(1)] private int defaultResistance = 40;
    [SerializeField, Min(0)] private int resistancePerDepth = 10;
    [Tooltip("Compounding Resistance growth per depth descended (1 = none). It widens the gap between depths so Resistance keeps pace with a rig whose score compounds.")]
    [SerializeField, Min(1)] private float resistanceGrowth = 1.12f;
    [Header("Precision Scoring")]
    [Tooltip("Accuracy base for a hit at the very edge of the zone; it grows linearly to the maximum at the center.")]
    [SerializeField, Min(0)] private float minimumPoints = 1;
    [Tooltip("Accuracy base for a hit at the exact center of the zone.")]
    [SerializeField, Min(0)] private float maximumPoints = 20;
    [Tooltip("Share of the zone's width, centered, that scores a critical hit. Not drawn on the track.")]
    [SerializeField, Range(.01f, 1)] private float criticalShare = .10f;
    [Tooltip("Final multiplier on the whole strike (after the rig) for a critical hit.")]
    [SerializeField, Min(1)] private float criticalMultiplier = 1.3f;
    [Tooltip("Streak: each earlier successful strike in a row adds this to a successful strike's final multiplier (.25 = x1.25, x1.5, x1.75...). A Miss resets it.")]
    [SerializeField, Min(0)] private float streakBonus = .25f;
    [Header("Track")]
    [SerializeField, Range(.01f, .99f), UnityEngine.Serialization.FormerlySerializedAs("goodWidth")] private float zoneWidth = .24f;
    [Tooltip("Width of the moving fish, drawn at exactly this width. A strike counts the best point the fish covers.")]
    [SerializeField, Range(.001f, .1f), UnityEngine.Serialization.FormerlySerializedAs("indicatorWidth")] private float fishWidth = 48f / 965f;
    [SerializeField, Min(.1f)] private float zonePeriod = 3.4f;
    [SerializeField, Min(.01f)] private float fishSpeed = .26f;
    [SerializeField, Min(.1f)] private float feedbackSeconds = .22f;
    [Header("Ability Assistance Limits")]
    [SerializeField, Range(0, .95f)] private float maximumZoneGrowth = .75f;
    [SerializeField, Range(.01f, .99f), UnityEngine.Serialization.FormerlySerializedAs("maximumAssistedGoodWidth")] private float maximumAssistedZoneWidth = .9f;
    [SerializeField, Range(0, .95f)] private float maximumFishSlow = .75f;
    [Header("Movement Prototype")]
    [SerializeField, Min(.01f)] private float burstNormalSeconds = 1.8f, burstWarningSeconds = .35f, burstSeconds = .45f;
    [SerializeField, Min(0)] private float warningSpeedMultiplier = .25f, burstSpeedMultiplier = 2.6f;
    [SerializeField, Min(.01f)] private float erraticStepSeconds = .65f;
    [SerializeField] private float[] erraticPositions = { .12f, .75f, .75f, .4f, .65f, .18f, .18f, .5f, .12f };
    [Tooltip("Tethered (Anchored): the fish sways around an anchor point, holds there, then glides to the next anchor in this closed loop.")]
    [SerializeField] private float[] tetherAnchors = { .3f, .72f, .45f, .2f, .8f, .3f };
    [SerializeField, Min(.01f)] private float tetherHoldSeconds = 2.2f, tetherShiftSeconds = .55f, tetherSwayPeriod = 1.1f;
    [Tooltip("Half the sway's width in track units; every anchor must keep the sway inside the track.")]
    [SerializeField, Min(0)] private float tetherSwayAmplitude = .07f;
    [Tooltip("Plodding (Armored): heavy, regular steps of this length (track units), each a short eased push followed by a rest.")]
    [SerializeField, Min(.01f)] private float plodStepLength = .16f, plodStepSeconds = .4f, plodRestSeconds = .6f;

    /// <summary>Rejects invalid authoring before a run can change its current state.</summary>
    public LandingSettings CreateSettings()
    {
        return new LandingSettings(attempts, defaultResistance, resistancePerDepth, minimumPoints, maximumPoints, criticalMultiplier,
            zoneWidth, criticalShare, fishWidth, zonePeriod, fishSpeed, feedbackSeconds,
            new LandingMotionSettings(burstNormalSeconds, burstWarningSeconds, burstSeconds, warningSpeedMultiplier,
                burstSpeedMultiplier, erraticStepSeconds, Array.ConvertAll(erraticPositions, value => (double)value),
                new LandingTetherSettings(Array.ConvertAll(tetherAnchors, value => (double)value), tetherHoldSeconds, tetherShiftSeconds, tetherSwayPeriod, tetherSwayAmplitude),
                new LandingPlodSettings(plodStepLength, plodStepSeconds, plodRestSeconds)),
            maximumZoneGrowth, maximumAssistedZoneWidth, maximumFishSlow, resistanceGrowth, streakBonus);
    }
}

/// <summary>Frozen challenge tuning; widths and speeds are normalized to the track rather than pixels.</summary>
public sealed class LandingSettings
{
    public int Attempts { get; }
    public int DefaultResistance { get; }
    public int ResistancePerDepth { get; }
    /// <summary>Compounding Resistance growth per depth descended (1 = linear growth only).</summary>
    public decimal ResistanceGrowth { get; }
    /// <summary>Accuracy base at the zone's edge and at its exact center; hits between them scale linearly with precision.</summary>
    public decimal MinimumPoints { get; }
    public decimal MaximumPoints { get; }
    /// <summary>Final whole-strike multiplier for a critical hit.</summary>
    public decimal CriticalMultiplier { get; }
    /// <summary>What each earlier successful strike in a row adds to a successful strike's final streak multiplier.</summary>
    public decimal StreakBonus { get; }
    /// <summary>Zone width as a share of the track.</summary>
    public double ZoneWidth { get; }
    /// <summary>Centered share of the zone's width that scores a critical hit.</summary>
    public double CriticalShare { get; }
    /// <summary>Absolute critical core width on the track before assistance.</summary>
    public double CriticalWidth => ZoneWidth * CriticalShare;
    /// <summary>Width of the moving fish; a strike counts the best point it covers.</summary>
    public double FishWidth { get; }
    public double ZonePeriod { get; }
    public double FishSpeed { get; }
    public double FeedbackSeconds { get; }
    public LandingMotionSettings Motion { get; }
    public double MaximumZoneGrowth { get; }
    public double MaximumAssistedZoneWidth { get; }
    public double MaximumFishSlow { get; }
    /// <summary>The equipped Rod's slowing per successful strike in a row (0 without one); a Miss resets the run.</summary>
    public double StreakSlowStep { get; }
    /// <summary>The most the equipped Rod's streak slowing can reach.</summary>
    public double StreakSlowMaximum { get; }

    /// <summary>
    /// Returns a copy carrying the equipped Rod's Landing effects: the critical core's width and the critical multiplier scaled,
    /// and the fish slowed by each successful strike in a row. The profile's own tuning stays unchanged.
    /// </summary>
    public LandingSettings WithRod(double criticalWidthScale, decimal criticalMultiplierScale, double streakSlowStep, double streakSlowMaximum)
    {
        if (!Finite(criticalWidthScale) || criticalWidthScale <= 0 || criticalMultiplierScale < 1 || !Finite(streakSlowStep) || streakSlowStep < 0
            || !Finite(streakSlowMaximum) || streakSlowMaximum < 0 || streakSlowMaximum > MaximumFishSlow)
            throw new ArgumentException("A Rod's Landing effects must keep a critical core, never weaken a critical hit and stay within the fish-slow limit.");
        return new LandingSettings(this, Math.Min(1, CriticalShare * criticalWidthScale), Math.Round(CriticalMultiplier * criticalMultiplierScale, 4),
            streakSlowStep, streakSlowMaximum);
    }

    /// <summary>Copies validated tuning with the Rod's critical core, critical multiplier and streak slowing.</summary>
    private LandingSettings(LandingSettings source, double criticalShare, decimal criticalMultiplier, double streakSlowStep, double streakSlowMaximum)
    {
        Attempts = source.Attempts; DefaultResistance = source.DefaultResistance; ResistancePerDepth = source.ResistancePerDepth;
        ResistanceGrowth = source.ResistanceGrowth; MinimumPoints = source.MinimumPoints; MaximumPoints = source.MaximumPoints;
        StreakBonus = source.StreakBonus; ZoneWidth = source.ZoneWidth; FishWidth = source.FishWidth; ZonePeriod = source.ZonePeriod;
        FishSpeed = source.FishSpeed; FeedbackSeconds = source.FeedbackSeconds; Motion = source.Motion;
        MaximumZoneGrowth = source.MaximumZoneGrowth; MaximumAssistedZoneWidth = source.MaximumAssistedZoneWidth; MaximumFishSlow = source.MaximumFishSlow;
        CriticalShare = criticalShare; CriticalMultiplier = criticalMultiplier;
        StreakSlowStep = streakSlowStep; StreakSlowMaximum = streakSlowMaximum;
    }

    /// <summary>Creates an immutable configuration and validates the zone, its critical core, finite motion and nonnegative scoring.</summary>
    public LandingSettings(int attempts, int resistance, int resistancePerDepth, float minimumPoints, float maximumPoints, float criticalMultiplier,
        double zoneWidth, double criticalShare, double fishWidth, double zonePeriod, double fishSpeed, double feedbackSeconds, LandingMotionSettings motion = null,
        double maximumZoneGrowth = .75, double maximumAssistedZoneWidth = .9, double maximumFishSlow = .75, double resistanceGrowth = 1, double streakBonus = 0)
    {
        if (!Finite(streakBonus) || streakBonus < 0 || streakBonus > 10)
            throw new ArgumentException("The streak bonus must be between 0 and 10.");
        if (!Finite(resistanceGrowth) || resistanceGrowth < 1 || resistanceGrowth > 10)
            throw new ArgumentException("Resistance growth per depth must be between 1 and 10.");
        if (attempts < 1 || resistance < 1 || resistancePerDepth < 0 || !Finite(minimumPoints) || !Finite(maximumPoints) || !Finite(criticalMultiplier)
            || minimumPoints < 0 || maximumPoints < minimumPoints || criticalMultiplier < 1 || !Finite(zoneWidth) || !Finite(criticalShare) || !Finite(fishWidth)
            || zoneWidth <= 0 || zoneWidth >= 1 || criticalShare <= 0 || criticalShare > 1 || fishWidth <= 0 || fishWidth >= 1
            || !Finite(zonePeriod) || zonePeriod <= 0 || !Finite(fishSpeed) || fishSpeed <= 0
            || !Finite(feedbackSeconds) || feedbackSeconds < 0)
            throw new ArgumentException("Landing tuning requires finite positive movement, a zone with a critical core, attempts and Resistance.");
        if (!Finite(maximumZoneGrowth) || maximumZoneGrowth < 0 || maximumZoneGrowth > .95
            || !Finite(maximumAssistedZoneWidth) || maximumAssistedZoneWidth <= 0 || maximumAssistedZoneWidth >= 1
            || !Finite(maximumFishSlow) || maximumFishSlow < 0 || maximumFishSlow > .95)
            throw new ArgumentException("Ability assistance limits must preserve a bounded zone and positive fish movement.");
        Attempts = attempts; DefaultResistance = resistance; ResistancePerDepth = resistancePerDepth;
        MinimumPoints = (decimal)minimumPoints; MaximumPoints = (decimal)maximumPoints; CriticalMultiplier = (decimal)criticalMultiplier;
        ZoneWidth = zoneWidth; CriticalShare = criticalShare; FishWidth = fishWidth;
        ZonePeriod = zonePeriod; FishSpeed = fishSpeed; FeedbackSeconds = feedbackSeconds;
        Motion = motion ?? LandingMotionSettings.Prototype();
        MaximumZoneGrowth = maximumZoneGrowth; MaximumAssistedZoneWidth = maximumAssistedZoneWidth; MaximumFishSlow = maximumFishSlow;
        StreakBonus = Math.Round((decimal)streakBonus, 4);
        ResistanceGrowth = Math.Round((decimal)resistanceGrowth, 4); // Authored as a float; keep the intended value exactly.
    }

    /// <summary>
    /// Resolves an optional creature-specific base independently of Weight: (base + per-depth step × depth) × growth^depth, rounded
    /// up to whole points. The compounding growth widens the gap between depths so Resistance keeps pace with a rig whose score
    /// multiplies as it grows; with growth 1 it is the plain linear curve.
    /// </summary>
    public decimal Resistance(int creatureBase, int progressedDepth)
    {
        int depth = Math.Max(0, progressedDepth);
        decimal resistance = checked((creatureBase > 0 ? creatureBase : DefaultResistance) + (decimal)depth * ResistancePerDepth);
        for (int i = 0; i < depth; i++) resistance = checked(resistance * ResistanceGrowth);
        return Math.Ceiling(resistance);
    }

    /// <summary>Identifies invalid authored floating-point values before entering a challenge.</summary>
    private static bool Finite(double value) { return !double.IsNaN(value) && !double.IsInfinity(value); }
}

/// <summary>Immutable analytical movement parameters, including copied loop keys for learnable erratic motion.</summary>
public sealed class LandingMotionSettings
{
    public double NormalSeconds { get; }
    public double WarningSeconds { get; }
    public double BurstSeconds { get; }
    public double WarningMultiplier { get; }
    public double BurstMultiplier { get; }
    public double ErraticStepSeconds { get; }
    public System.Collections.Generic.IReadOnlyList<double> ErraticPositions { get; }
    /// <summary>Anchored creatures' sway-and-shift motion.</summary>
    public LandingTetherSettings Tether { get; }
    /// <summary>Armored creatures' heavy step-and-rest motion.</summary>
    public LandingPlodSettings Plod { get; }
    /// <summary>Validates finite motion and a continuous normalized loop before any challenge is entered.</summary>
    public LandingMotionSettings(double normal, double warning, double burst, double warningMultiplier, double burstMultiplier, double step, double[] positions,
        LandingTetherSettings tether = null, LandingPlodSettings plod = null)
    {
        foreach (double value in new[] { normal, warning, burst, warningMultiplier, burstMultiplier, step })
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0) throw new ArgumentException("Movement values must be finite and nonnegative.");
        if (normal <= 0 || warning <= 0 || burst <= 0 || step <= 0 || positions == null || positions.Length < 2
            || positions[0] != positions[positions.Length - 1]) throw new ArgumentException("Movement needs positive periods and a closed erratic loop.");
        foreach (double value in positions)
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0 || value > 1) throw new ArgumentException("Erratic keys must stay within the track.");
        NormalSeconds = normal; WarningSeconds = warning; BurstSeconds = burst;
        WarningMultiplier = warningMultiplier; BurstMultiplier = burstMultiplier; ErraticStepSeconds = step;
        ErraticPositions = Array.AsReadOnly((double[])positions.Clone());
        Tether = tether ?? LandingTetherSettings.Prototype();
        Plod = plod ?? LandingPlodSettings.Prototype();
    }
    /// <summary>Supplies explicit prototype defaults for isolated model fixtures and callers without an authored asset.</summary>
    public static LandingMotionSettings Prototype()
    { return new LandingMotionSettings(1.8, .35, .45, .25, 2.6, .65, new[] { .12, .75, .75, .4, .65, .18, .18, .5, .12 }); }
}

/// <summary>
/// Tethered motion (Anchored creatures): the fish sways around an anchor, holds there, then glides to the next anchor of a
/// closed loop. Every anchor keeps the whole sway inside the track.
/// </summary>
public sealed class LandingTetherSettings
{
    public System.Collections.Generic.IReadOnlyList<double> Anchors { get; }
    public double HoldSeconds { get; }
    public double ShiftSeconds { get; }
    public double SwayPeriod { get; }
    public double SwayAmplitude { get; }
    /// <summary>Validates positive timing and a closed anchor loop whose sway stays on the track.</summary>
    public LandingTetherSettings(double[] anchors, double hold, double shift, double swayPeriod, double swayAmplitude)
    {
        foreach (double value in new[] { hold, shift, swayPeriod, swayAmplitude })
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0) throw new ArgumentException("Tether values must be finite and nonnegative.");
        if (hold <= 0 || shift <= 0 || swayPeriod <= 0 || swayAmplitude >= .5 || anchors == null || anchors.Length < 2 || anchors[0] != anchors[anchors.Length - 1])
            throw new ArgumentException("Tethered motion needs positive periods, a sway narrower than the track and a closed anchor loop.");
        foreach (double value in anchors)
            if (double.IsNaN(value) || double.IsInfinity(value) || value < swayAmplitude || value > 1 - swayAmplitude)
                throw new ArgumentException("Every tether anchor must keep its sway inside the track.");
        Anchors = Array.AsReadOnly((double[])anchors.Clone());
        HoldSeconds = hold; ShiftSeconds = shift; SwayPeriod = swayPeriod; SwayAmplitude = swayAmplitude;
    }
    /// <summary>Explicit prototype defaults for fixtures and callers without an authored asset.</summary>
    public static LandingTetherSettings Prototype() { return new LandingTetherSettings(new[] { .3, .72, .45, .2, .8, .3 }, 2.2, .55, 1.1, .07); }
}

/// <summary>Plodding motion (Armored creatures): equal heavy steps, each an eased push followed by a rest, reflected at the track ends.</summary>
public sealed class LandingPlodSettings
{
    public double StepLength { get; }
    public double StepSeconds { get; }
    public double RestSeconds { get; }
    /// <summary>Validates a positive step that stays shorter than the track.</summary>
    public LandingPlodSettings(double stepLength, double stepSeconds, double restSeconds)
    {
        foreach (double value in new[] { stepLength, stepSeconds, restSeconds })
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0) throw new ArgumentException("Plodding values must be finite and positive.");
        if (stepLength >= 1) throw new ArgumentException("A plodding step must be shorter than the track.");
        StepLength = stepLength; StepSeconds = stepSeconds; RestSeconds = restSeconds;
    }
    /// <summary>Explicit prototype defaults for fixtures and callers without an authored asset.</summary>
    public static LandingPlodSettings Prototype() { return new LandingPlodSettings(.16, .4, .6); }
}
