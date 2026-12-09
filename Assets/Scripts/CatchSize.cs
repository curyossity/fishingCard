using System;
using System.Globalization;

/// <summary>
/// Trophy size from overkill and a quick catch: Landing Points beyond the creature's Resistance make the catch bigger, and so do
/// attempts left unused when it is landed, so holding back weak early strikes to set up one huge final strike never pays.
/// Size = 1 + 0.5 × overkill ÷ Resistance + 0.5 × attempts left ÷ attempts at the start, capped at ×3. Each landed copy is
/// stamped with its own size, so its sale value is its base value × that size (whole units, half away from zero), and a
/// typical length shows how big it came out. Pure rules: the Landing runtime decides points, Resistance and attempts; this only
/// converts them.
/// </summary>
public static class CatchSize
{
    /// <summary>How much one Resistance's worth of overkill adds to the size.</summary>
    public const decimal OverkillWeight = .5m;
    /// <summary>How much landing with every attempt still unused would add (scaled by the share of attempts left).</summary>
    public const decimal QuickCatchWeight = .5m;
    /// <summary>The largest size a catch can reach.</summary>
    public const decimal Maximum = 3m;

    /// <summary>
    /// The size a landed creature comes out at: 1 for a bare landing on the last attempt, rising with the surplus points and
    /// with the share of attempts left unused (attempts granted during the fight never count for more than all of them), never
    /// above Maximum. Below Resistance (not landed) it is 1.
    /// </summary>
    public static decimal Factor(decimal points, decimal resistance, int attemptsLeft = 0, int attemptsAtStart = 0)
    {
        if (resistance <= 0 || points < resistance) return 1;
        decimal size = 1 + OverkillWeight * (points - resistance) / resistance + QuickCatchWeight * QuickShare(attemptsLeft, attemptsAtStart);
        return Math.Min(Maximum, size);
    }

    /// <summary>The share of attempts left unused, from 0 (landed on the last) to 1.</summary>
    public static decimal QuickShare(int attemptsLeft, int attemptsAtStart)
        => attemptsAtStart <= 0 || attemptsLeft <= 0 ? 0 : Math.Min(1, (decimal)attemptsLeft / attemptsAtStart);

    /// <summary>A copy's sale value at a size and (optionally) a depth factor (CatchDepth): the base value scaled by both, in whole units.</summary>
    public static int Value(int baseValue, decimal size, decimal depthFactor = 1)
        => checked((int)Math.Round(baseValue * Clamp(size) * Math.Max(1, depthFactor), MidpointRounding.AwayFromZero));

    /// <summary>How much a copy's value gained from coming out bigger than normal: its value at the size minus its value at ×1,
    /// both at the same depth factor, so the gain shown is exactly what the length adds.</summary>
    public static int LengthBonus(int baseValue, decimal size, decimal depthFactor = 1)
        => baseValue <= 0 ? 0 : Value(baseValue, size, depthFactor) - Value(baseValue, 1, depthFactor);

    /// <summary>The catch's length in whole centimetres at a size, or 0 when the species has no authored typical length.</summary>
    public static int LengthCm(CardDefinition creature, decimal size)
        => creature == null || creature.LengthCm <= 0 ? 0 : (int)Math.Round((decimal)creature.LengthCm * Clamp(size), MidpointRounding.AwayFromZero);

    /// <summary>The size as players read it: "×1.62".</summary>
    public static string Multiplier(decimal size) => "×" + Clamp(size).ToString("0.00", CultureInfo.InvariantCulture);

    /// <summary>"92 CM" when the species has a typical length, otherwise the multiplier.</summary>
    public static string Describe(CardDefinition creature, decimal size)
    {
        int length = LengthCm(creature, size);
        return length > 0 ? length + " CM" : Multiplier(size);
    }

    private static decimal Clamp(decimal size) => Math.Max(1, Math.Min(Maximum, size));
}
