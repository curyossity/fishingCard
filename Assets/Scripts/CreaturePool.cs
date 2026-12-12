using System;
using System.Collections.Generic;

/// <summary>Builds the creature pools a biome offers to the Branching Descent and the Black Market, and reads authored tags.</summary>
public static class CreaturePool
{
    /// <summary>Builds a distinct biome pool, excluding Apex, Trophy and locked creatures, with no normal-creature depth limits.</summary>
    public static CardDefinition[] EligiblePool(IEnumerable<CardDefinition> pool, string biomeId, Func<CardDefinition, bool> unlocked)
        => Eligible(pool, biomeId, unlocked, false);

    /// <summary>The biome's eligible Trophies (see CardDefinition.IsTrophy), which only Big Haul nodes offer and every other pool excludes.</summary>
    public static CardDefinition[] TrophyPool(IEnumerable<CardDefinition> pool, string biomeId, Func<CardDefinition, bool> unlocked)
        => Eligible(pool, biomeId, unlocked, true);

    /// <summary>Filters one kind of creature (ordinary or Trophy) available in the biome, unlocked and uniquely identified.</summary>
    private static CardDefinition[] Eligible(IEnumerable<CardDefinition> pool, string biomeId, Func<CardDefinition, bool> unlocked, bool trophies)
    {
        var result = new List<CardDefinition>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (CardDefinition card in pool ?? Array.Empty<CardDefinition>())
        {
            if (card != null && card.CardType == CardType.Creature && !CreatureTagVocabulary.IsSingleTag(card.Tags))
                throw new ArgumentException("Creature " + card.DisplayName + " requires exactly one supported gameplay tag.");
            if (card == null || card.CardType != CardType.Creature || card.IsTrophy != trophies || !card.IsAvailableInBiome(biomeId)
                || (unlocked != null ? !unlocked(card) : !string.IsNullOrWhiteSpace(card.RequiredCreatureUnlockId)) || result.Contains(card)
                || (int)card.Rarity < 0 || (int)card.Rarity > 3
                || !string.IsNullOrEmpty(card.UniqueId) && !ids.Add(card.UniqueId)) continue;
            result.Add(card);
        }
        return result.ToArray();
    }

    /// <summary>Matches authored tags without borrowing rig tag modifiers.</summary>
    public static bool HasTag(CardDefinition card, string tag)
    { return Array.Exists(card.Tags ?? Array.Empty<string>(), value => string.Equals(value, tag, StringComparison.OrdinalIgnoreCase)); }
}
