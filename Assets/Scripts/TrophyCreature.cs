using System;

/// <summary>
/// Trophy rules: a Trophy species has no ability but a base value several times its rarity's, resists harder to land, and is
/// found only on Big Haul (High value) Navigate nodes, which offer nothing else while the waters hold a Trophy. Trophies still
/// carry one tag, so tag counts, chains and Black Market contracts include them.
/// </summary>
public static class TrophyCreature
{
    /// <summary>How much harder a Trophy resists than an ordinary creature at the same depth.</summary>
    public const decimal ResistanceMultiplier = 1.3m;

    /// <summary>The Resistance an encounter lands at: raised (and rounded up) for a Trophy, unchanged otherwise.</summary>
    public static decimal Resistance(CardDefinition encounter, decimal resistance)
        => encounter != null && encounter.IsTrophy ? Math.Ceiling(resistance * ResistanceMultiplier) : resistance;
}
