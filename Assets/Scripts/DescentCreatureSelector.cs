using System;
using System.Collections.Generic;

/// <summary>
/// Chooses the creature behind a Branching Descent node from the biome's eligible pool (SlotCreatureSelector.EligiblePool: normal
/// biome creatures, unlocks preserved, Apex excluded). Tag and rarity guarantees resolve rarity to the nearest available tier,
/// ties toward the lower tier, like the slot machine. Duplicate and new-species guarantees read the rig's species; when the rig
/// makes them impossible the node yields an unknown creature and reports why, so the player is never left without an encounter.
/// A Big Haul (High value) node offers only the biome's Trophies (TrophyCreature); waters without one fall back to their most
/// valuable ordinary creatures.
/// </summary>
public static class DescentCreatureSelector
{
    /// <summary>Selects the creature for a guarantee; notice explains a fallback, failure is set only when nothing is eligible.</summary>
    public static bool TrySelect(CardDefinition[] eligible, DescentGuarantee guarantee, ICollection<string> rigSpecies,
        DescentSettings settings, Random random, out CardDefinition creature, out string notice, out string failure, CardDefinition[] trophies = null)
    {
        creature = null; notice = null; failure = null;
        var pool = new List<CardDefinition>(eligible ?? Array.Empty<CardDefinition>());
        pool.RemoveAll(card => card == null);
        if (pool.Count == 0) { failure = "No eligible creature in these waters."; return false; }
        switch (guarantee.Kind)
        {
            case DescentEncounterKind.Tag:
            {
                var matching = pool.FindAll(card => SlotCreatureSelector.HasTag(card, guarantee.Tag));
                if (matching.Count == 0) { failure = "No eligible " + guarantee.Tag + " creature in these waters."; return false; }
                creature = NearestRarity(matching, settings.RollRarity(random), random);
                return true;
            }
            case DescentEncounterKind.Rarity:
                creature = NearestRarity(pool, guarantee.Rarity, random);
                return true;
            case DescentEncounterKind.DuplicateSpecies:
            {
                var owned = pool.FindAll(card => rigSpecies != null && rigSpecies.Contains(card.UniqueId));
                if (owned.Count > 0) { creature = owned[random.Next(owned.Count)]; return true; }
                notice = "No species in your rig lives in these waters, so an unknown creature appeared.";
                break;
            }
            case DescentEncounterKind.NewSpecies:
            {
                var fresh = pool.FindAll(card => rigSpecies == null || !rigSpecies.Contains(card.UniqueId));
                if (fresh.Count > 0) { creature = NearestRarity(fresh, settings.RollRarity(random), random); return true; }
                notice = "Every species of these waters is already in your rig, so an unknown creature appeared.";
                break;
            }
            case DescentEncounterKind.HighValue:
            {
                var trophyPool = Array.FindAll(trophies ?? Array.Empty<CardDefinition>(), card => card != null && card.IsTrophy);
                if (trophyPool.Length > 0) { creature = trophyPool[random.Next(trophyPool.Length)]; return true; }
                pool.Sort((a, b) => b.Value.CompareTo(a.Value));
                int top = Math.Max(1, (pool.Count + 2) / 3);
                int cutoff = pool[top - 1].Value;
                var valuable = pool.FindAll(card => card.Value >= cutoff);
                creature = valuable[random.Next(valuable.Count)];
                return true;
            }
            case DescentEncounterKind.Apex:
            case DescentEncounterKind.Treasure:
                failure = guarantee.Kind + " nodes are not resolved by the creature selector.";
                return false;
        }
        creature = NearestRarity(pool, settings.RollRarity(random), random);
        return true;
    }

    /// <summary>A random creature of the requested rarity, or of the nearest available tier (ties toward the lower tier).</summary>
    public static CardDefinition NearestRarity(List<CardDefinition> candidates, CardRarity requested, Random random)
    {
        int nearest = -1, distance = int.MaxValue;
        foreach (var card in candidates)
        {
            int tier = (int)card.Rarity, current = Math.Abs(tier - (int)requested);
            if (current < distance || current == distance && tier < nearest) { nearest = tier; distance = current; }
        }
        var tierCards = candidates.FindAll(card => (int)card.Rarity == nearest);
        return tierCards[random.Next(tierCards.Count)];
    }
}
