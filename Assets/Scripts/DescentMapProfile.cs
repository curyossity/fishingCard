using System;
using UnityEngine;

/// <summary>The encounter kinds a Branching Descent node can guarantee.</summary>
public enum DescentEncounterKind
{
    Tag,
    Rarity,
    DuplicateSpecies,
    NewSpecies,
    HighValue,
    Unknown,
    Apex,
    /// <summary>Planned; its reward is not designed, so generation never places it.</summary>
    Treasure
}

/// <summary>
/// Editable Branching Descent tuning: how often each encounter kind is assigned to a node, which rarities a rarity node may
/// guarantee, the rarity roll for nodes that do not fix one, the Apex node's Resistance multiplier and the minimum encounters per
/// biome. All values are balancing placeholders (see Docs/Branching Descent Mechanic.md).
/// </summary>
[CreateAssetMenu(menuName = "Fishing Cards/Descent Map Profile")]
public sealed class DescentMapProfile : ScriptableObject
{
    [Header("Encounter kind weights")]
    [SerializeField, Min(0)] private int tagWeight = 30;
    [SerializeField, Min(0)] private int rarityWeight = 15;
    [SerializeField, Min(0)] private int duplicateWeight = 15;
    [SerializeField, Min(0)] private int newSpeciesWeight = 15;
    [SerializeField, Min(0)] private int highValueWeight = 10;
    [SerializeField, Min(0)] private int unknownWeight = 15;
    [Header("Rarity a rarity node guarantees (Common, Uncommon, Rare, Legendary)")]
    [SerializeField] private int[] rarityGuaranteeWeights = { 0, 60, 30, 10 };
    [Header("Rarity roll for nodes that do not fix one (Common, Uncommon, Rare, Legendary)")]
    [SerializeField] private int[] rarityRollWeights = { 60, 28, 10, 2 };
    [Header("Rarity roll for those nodes while the worn Reel makes creatures rarer (Common, Uncommon, Rare, Legendary)")]
    [SerializeField] private int[] rarerRollWeights = { 45, 35, 17, 3 };
    [Header("Apex and length")]
    [SerializeField, Min(1)] private float apexResistanceMultiplier = 1.5f;
    [SerializeField, Min(1)] private int minimumEncounters = 10;

    public int MinimumEncounters => minimumEncounters;

    /// <summary>Validates and freezes the tuning for one expedition, so editing the asset mid-run cannot change a map.</summary>
    public DescentSettings CreateSettings()
    {
        int[] kinds = { tagWeight, rarityWeight, duplicateWeight, newSpeciesWeight, highValueWeight, unknownWeight };
        if (Sum(kinds) <= 0) throw new ArgumentException("Descent encounter weights must not all be zero.");
        if (rarityGuaranteeWeights == null || rarityGuaranteeWeights.Length != 4 || Sum(rarityGuaranteeWeights) <= 0)
            throw new ArgumentException("Descent rarity guarantee weights need four non-negative values with a positive total.");
        if (rarityRollWeights == null || rarityRollWeights.Length != 4 || Sum(rarityRollWeights) <= 0)
            throw new ArgumentException("Descent rarity roll weights need four non-negative values with a positive total.");
        if (rarerRollWeights == null || rarerRollWeights.Length != 4 || Sum(rarerRollWeights) <= 0)
            throw new ArgumentException("The rarer-creature rarity roll needs four non-negative values with a positive total.");
        if (apexResistanceMultiplier < 1) throw new ArgumentException("The Apex Resistance multiplier must be at least 1.");
        return new DescentSettings(kinds, (int[])rarityGuaranteeWeights.Clone(), (int[])rarityRollWeights.Clone(), (decimal)apexResistanceMultiplier, minimumEncounters,
            (int[])rarerRollWeights.Clone());
    }

    /// <summary>Editor authoring of the placeholder tuning, including the roll used while the worn Reel makes creatures rarer.</summary>
    public void Author(int tag, int rarity, int duplicate, int newSpecies, int highValue, int unknown, int[] guarantee, int[] roll, int[] rarerRoll, float apexMultiplier, int minimum)
    {
        tagWeight = tag; rarityWeight = rarity; duplicateWeight = duplicate; newSpeciesWeight = newSpecies; highValueWeight = highValue; unknownWeight = unknown;
        rarityGuaranteeWeights = guarantee; rarityRollWeights = roll; rarerRollWeights = rarerRoll; apexResistanceMultiplier = apexMultiplier; minimumEncounters = minimum;
    }

    private static int Sum(int[] values)
    {
        int total = 0;
        foreach (int value in values) { if (value < 0) throw new ArgumentException("Descent weights must not be negative."); total = checked(total + value); }
        return total;
    }
}

/// <summary>Immutable Branching Descent tuning for one expedition.</summary>
public sealed class DescentSettings
{
    private readonly int[] kindWeights, rarityGuaranteeWeights, rarityRollWeights, rarerRollWeights;
    public decimal ApexResistanceMultiplier { get; }
    public int MinimumEncounters { get; }

    /// <summary>kindWeights follow DescentEncounterKind from Tag to Unknown; rarity arrays follow CardRarity. The rarer roll replaces
    /// the ordinary one while the worn Reel makes creatures rarer; without one supplied it equals the ordinary roll.</summary>
    public DescentSettings(int[] kindWeights, int[] rarityGuaranteeWeights, int[] rarityRollWeights, decimal apexResistanceMultiplier, int minimumEncounters,
        int[] rarerRollWeights = null)
    {
        this.kindWeights = kindWeights; this.rarityGuaranteeWeights = rarityGuaranteeWeights; this.rarityRollWeights = rarityRollWeights;
        this.rarerRollWeights = rarerRollWeights ?? rarityRollWeights;
        ApexResistanceMultiplier = apexResistanceMultiplier; MinimumEncounters = minimumEncounters;
    }

    /// <summary>The weight of an encounter kind a node is assigned by (0 for kinds generation never places).</summary>
    public int KindWeight(DescentEncounterKind kind) => (int)kind < kindWeights.Length ? kindWeights[(int)kind] : 0;
    /// <summary>The weight of a rarity in the roll for nodes that do not fix one.</summary>
    public int RarityRollWeight(CardRarity rarity) => rarityRollWeights[(int)rarity];

    /// <summary>
    /// Returns a copy carrying the worn Reel's map effects: the rarer rarity roll for nodes that do not fix one, no Unknown nodes,
    /// and Upgrade (duplicate species) nodes weighted up by a percentage. The profile's own tuning stays unchanged.
    /// </summary>
    public DescentSettings WithReel(bool rarerCreatures, bool noUnknownNodes, int moreUpgradePercent)
    {
        if (moreUpgradePercent < 0) throw new ArgumentException("A Reel cannot make Upgrade nodes rarer.");
        var kinds = (int[])kindWeights.Clone();
        if (noUnknownNodes) kinds[(int)DescentEncounterKind.Unknown] = 0;
        kinds[(int)DescentEncounterKind.DuplicateSpecies] = checked(kinds[(int)DescentEncounterKind.DuplicateSpecies] * (100 + moreUpgradePercent) / 100);
        int total = 0; foreach (int weight in kinds) total = checked(total + Math.Max(0, weight));
        if (total <= 0) throw new ArgumentException("A Reel left no encounter kind a node can be assigned.");
        return new DescentSettings(kinds, (int[])rarityGuaranteeWeights.Clone(), (int[])(rarerCreatures ? rarerRollWeights : rarityRollWeights).Clone(),
            ApexResistanceMultiplier, MinimumEncounters, (int[])rarerRollWeights.Clone());
    }

    /// <summary>A weighted encounter kind for an ordinary node. A biome's first depth always offers tag encounters only, so
    /// every descent begins with a choice between tags.</summary>
    public DescentEncounterKind RollKind(System.Random random, bool firstDepth)
    {
        if (firstDepth) return DescentEncounterKind.Tag;
        return (DescentEncounterKind)Weighted((int[])kindWeights.Clone(), random);
    }

    /// <summary>The rarity a rarity node guarantees, among the rarities the biome actually offers.</summary>
    public CardRarity RollGuaranteedRarity(System.Random random, bool[] available)
    {
        var weights = (int[])rarityGuaranteeWeights.Clone();
        bool any = false;
        for (int i = 0; i < weights.Length; i++) { if (!available[i]) weights[i] = 0; any |= weights[i] > 0; }
        if (!any) for (int i = 0; i < weights.Length; i++) weights[i] = available[i] ? 1 : 0;
        return (CardRarity)Weighted(weights, random);
    }

    /// <summary>The requested rarity for a node that does not fix one (resolved to the nearest available tier by the selector).</summary>
    public CardRarity RollRarity(System.Random random) => (CardRarity)Weighted(rarityRollWeights, random);

    private static int Weighted(int[] weights, System.Random random)
    {
        int total = 0; foreach (int w in weights) total += Math.Max(0, w);
        if (total <= 0) return 0;
        int roll = random.Next(total);
        for (int i = 0; i < weights.Length; i++) { roll -= Math.Max(0, weights[i]); if (roll < 0) return i; }
        return weights.Length - 1;
    }
}
