using System;

/// <summary>
/// Sale value grows with depth: a creature keeps its base value, and each landed copy is worth more the deeper it was caught.
/// Depth factor = BiomeStep ^ (biomes passed this expedition) × (1 + PerDepth × depth reached in the current biome), where the
/// first depth of a biome is 1. The factor multiplies the copy's value with its trophy size (CatchSize) when it is caught; players
/// only ever see the resulting value. Pure rules with balancing placeholders.
/// </summary>
public static class CatchDepth
{
    /// <summary>Value gained per depth reached within a biome.</summary>
    public const decimal PerDepth = .08m;
    /// <summary>Value multiplier for each biome further along the expedition.</summary>
    public const decimal BiomeStep = 1.5m;

    /// <summary>The value factor for a catch at a depth (1 = the biome's first depth) in the n-th biome of the expedition (0 = the first).</summary>
    public static decimal Factor(int depthInBiome, int biomeOrdinal)
    {
        decimal biome = 1;
        for (int i = 0; i < Math.Max(0, biomeOrdinal); i++) biome *= BiomeStep;
        return biome * (1 + PerDepth * Math.Max(0, depthInBiome));
    }
}
