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
        if (apexResistanceMultiplier < 1) throw new ArgumentException("The Apex Resistance multiplier must be at least 1.");
        return new DescentSettings(kinds, (int[])rarityGuaranteeWeights.Clone(), (int[])rarityRollWeights.Clone(), (decimal)apexResistanceMultiplier, minimumEncounters);
    }

    /// <summary>Editor authoring of the placeholder tuning.</summary>
    public void Author(int tag, int rarity, int duplicate, int newSpecies, int highValue, int unknown, int[] guarantee, int[] roll, float apexMultiplier, int minimum)
    {
        tagWeight = tag; rarityWeight = rarity; duplicateWeight = duplicate; newSpeciesWeight = newSpecies; highValueWeight = highValue; unknownWeight = unknown;
        rarityGuaranteeWeights = guarantee; rarityRollWeights = roll; apexResistanceMultiplier = apexMultiplier; minimumEncounters = minimum;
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
    private readonly int[] kindWeights, rarityGuaranteeWeights, rarityRollWeights;
    public decimal ApexResistanceMultiplier { get; }
    public int MinimumEncounters { get; }

    /// <summary>kindWeights follow DescentEncounterKind from Tag to Unknown; rarity arrays follow CardRarity.</summary>
    public DescentSettings(int[] kindWeights, int[] rarityGuaranteeWeights, int[] rarityRollWeights, decimal apexResistanceMultiplier, int minimumEncounters)
    {
        this.kindWeights = kindWeights; this.rarityGuaranteeWeights = rarityGuaranteeWeights; this.rarityRollWeights = rarityRollWeights;
        ApexResistanceMultiplier = apexResistanceMultiplier; MinimumEncounters = minimumEncounters;
    }

    /// <summary>A weighted encounter kind for an ordinary node; duplicate species is excluded on the first depth (the rig is empty).</summary>
    public DescentEncounterKind RollKind(System.Random random, bool firstDepth)
    {
        var weights = (int[])kindWeights.Clone();
        if (firstDepth) weights[(int)DescentEncounterKind.DuplicateSpecies] = 0;
        return (DescentEncounterKind)Weighted(weights, random);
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
