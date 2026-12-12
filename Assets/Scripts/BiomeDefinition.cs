using System;
using UnityEngine;

[CreateAssetMenu(fileName = "New Biome", menuName = "Fishing Cards/Biome Definition")]
public sealed class BiomeDefinition : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string biomeId;
    [SerializeField] private string displayName;
    [TextArea(2, 4)]
    [SerializeField] private string coreIdentity;
    [TextArea(2, 5)]
    [SerializeField] private string strategicTension;
    [SerializeField] private string[] signatureTags = Array.Empty<string>();

    [Header("Depth Structure")]
    [SerializeField] private BiomeDepthTierDefinition[] depthTiers = Array.Empty<BiomeDepthTierDefinition>();
    [SerializeField] private EncounterChainDefinition[] encounterChains = Array.Empty<EncounterChainDefinition>();

    [Header("Apex")]
    [SerializeField] private CardDefinition[] apexEncounters = Array.Empty<CardDefinition>();
    [Tooltip("Trophy species (CardDefinition.IsTrophy) found only on this biome's Big Haul nodes; never listed in a depth tier.")]
    [SerializeField] private CardDefinition[] trophyCreatures = Array.Empty<CardDefinition>();

    [Header("Transition")]
    [SerializeField] private CardDefinition nextWatersEncounter;
    [SerializeField] private BiomeDefinition nextBiome;

    [Header("Branching Descent")]
    [Tooltip("Handcrafted map layouts; one is chosen at random each time an expedition enters this biome.")]
    [SerializeField] private DescentMapTemplate[] descentMaps = Array.Empty<DescentMapTemplate>();

    public string BiomeId => biomeId;
    public string DisplayName => displayName;
    public string CoreIdentity => coreIdentity;
    public string StrategicTension => strategicTension;
    public string[] SignatureTags => signatureTags;
    public BiomeDepthTierDefinition[] DepthTiers => depthTiers;
    public EncounterChainDefinition[] EncounterChains => encounterChains;
    public CardDefinition[] ApexEncounters => apexEncounters;
    /// <summary>The Trophies a Big Haul node in this biome offers.</summary>
    public CardDefinition[] TrophyCreatures => trophyCreatures ?? Array.Empty<CardDefinition>();
    public CardDefinition NextWatersEncounter => nextWatersEncounter;
    public BiomeDefinition NextBiome => nextBiome;
    public DescentMapTemplate[] DescentMaps => descentMaps ?? Array.Empty<DescentMapTemplate>();

    /// <summary>Editor authoring: assigns this biome's Branching Descent templates.</summary>
    public void AuthorDescentMaps(DescentMapTemplate[] templates) { descentMaps = templates ?? Array.Empty<DescentMapTemplate>(); }

    /// <summary>Returns the shallowest authored tier depth for entry into this biome.</summary>
    public int StartingDepth
    {
        get
        {
            int start = int.MaxValue;
            foreach (BiomeDepthTierDefinition tier in depthTiers ?? Array.Empty<BiomeDepthTierDefinition>())
            {
                if (tier != null)
                {
                    start = Math.Min(start, tier.MinimumDepth);
                }
            }

            return start == int.MaxValue ? 0 : Math.Max(0, start);
        }
    }

    /// <summary>
    /// Returns the authored tier containing a depth, or null when the biome has ended.
    /// </summary>
    public BiomeDepthTierDefinition GetDepthTier(int depth)
    {
        if (depthTiers == null)
        {
            return null;
        }

        for (int i = 0; i < depthTiers.Length; i++)
        {
            BiomeDepthTierDefinition tier = depthTiers[i];

            if (tier != null && tier.ContainsDepth(depth))
            {
                return tier;
            }
        }

        return null;
    }

    /// <summary>
    /// Returns the encounter subset authored for a depth, or an empty pool outside all tiers.
    /// </summary>
    public CardDefinition[] GetEncounterPool(int depth)
    {
        BiomeDepthTierDefinition tier = GetDepthTier(depth);
        return tier?.EncounterPool ?? Array.Empty<CardDefinition>();
    }

    /// <summary>Collects normal creatures across every biome tier; depth intervals do not restrict the Navigate map's pool.</summary>
    public CardDefinition[] GetStandardCreaturePool()
    {
        var cards = new System.Collections.Generic.List<CardDefinition>();
        foreach (BiomeDepthTierDefinition tier in depthTiers ?? Array.Empty<BiomeDepthTierDefinition>())
            foreach (CardDefinition card in tier?.EncounterPool ?? Array.Empty<CardDefinition>())
                if (card != null && card.CardType == CardType.Creature && !cards.Contains(card)) cards.Add(card);
        return cards.ToArray();
    }

    /// <summary>
    /// Returns the first depth after all finite tiers, or -1 when no Apex boundary exists.
    /// </summary>
    public int GetApexBoundaryDepth()
    {
        if (depthTiers == null || depthTiers.Length == 0)
        {
            return -1;
        }

        int deepestTierDepth = -1;

        for (int i = 0; i < depthTiers.Length; i++)
        {
            BiomeDepthTierDefinition tier = depthTiers[i];

            if (tier == null)
            {
                continue;
            }

            // An unlimited tier has no later boundary at which an Apex can trigger.
            if (tier.MaximumDepth < 0)
            {
                return -1;
            }

            deepestTierDepth = Math.Max(deepestTierDepth, tier.MaximumDepth);
        }

        return deepestTierDepth < 0 ? -1 : deepestTierDepth + 1;
    }
}

[Serializable]
public sealed class BiomeDepthTierDefinition
{
    [SerializeField] private string tierId;
    [SerializeField] private string displayName;
    [Min(0)]
    [SerializeField] private int minimumDepth;
    [SerializeField] private int maximumDepth = -1;
    [TextArea(2, 5)]
    [SerializeField] private string designIntent;
    [SerializeField] private CardDefinition[] encounterPool = Array.Empty<CardDefinition>();

    public string TierId => tierId;
    public string DisplayName => displayName;
    public int MinimumDepth => minimumDepth;
    public int MaximumDepth => maximumDepth;
    public string DesignIntent => designIntent;
    public CardDefinition[] EncounterPool => encounterPool;

    /// <summary>
    /// Checks whether a run depth falls inside this tier's inclusive authored range.
    /// </summary>
    public bool ContainsDepth(int depth)
    {
        return depth >= minimumDepth && (maximumDepth < 0 || depth <= maximumDepth);
    }
}
