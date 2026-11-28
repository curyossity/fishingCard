using System;
using System.Collections.Generic;
using System.Linq;

public enum BlackMarketTier { None, Partial, Full }

/// <summary>A contract's standing against a set of species: the unique-species count, the tier reached and its bonus percentage.</summary>
public readonly struct BlackMarketProgress
{
    public readonly BlackMarketContractDefinition Contract;
    public readonly int Count;
    public readonly BlackMarketTier Tier;
    public readonly int BonusPercent;
    public BlackMarketProgress(BlackMarketContractDefinition contract, int count, BlackMarketTier tier, int bonusPercent)
    { Contract = contract; Count = count; Tier = tier; BonusPercent = bonusPercent; }
    public bool HasContract => Contract != null;
    public int Target => Contract != null ? Contract.FullThreshold : 0;
}

/// <summary>The settled contract at expedition end: its progress, the normal haul it applied to and the rounded-up bonus.</summary>
public readonly struct BlackMarketSettlement
{
    public readonly BlackMarketProgress Progress;
    public readonly int NormalHaul;
    public readonly int Bonus;
    public BlackMarketSettlement(BlackMarketProgress progress, int normalHaul, int bonus) { Progress = progress; NormalHaul = normalHaul; Bonus = bonus; }
    public BlackMarketContractDefinition Contract => Progress.Contract;
    public int Total => NormalHaul + Bonus;
}

/// <summary>
/// Black Market rules: unique-species counting, tiers, the rounded-up percentage bonus, offer eligibility against the content
/// the player can actually find, and seeded offers. Pure; never touches gameplay randomness or the rig.
/// </summary>
public static class BlackMarketRuntime
{
    /// <summary>Distinct species (by stable creature id, else by definition) among the given creatures.</summary>
    public static List<CardDefinition> UniqueSpecies(IEnumerable<CardDefinition> creatures)
    {
        var result = new List<CardDefinition>(); var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var card in creatures ?? Enumerable.Empty<CardDefinition>())
        {
            if (card == null || result.Contains(card)) continue;
            if (!string.IsNullOrEmpty(card.UniqueId) && !ids.Add(card.UniqueId)) continue;
            result.Add(card);
        }
        return result;
    }

    /// <summary>The contract's count over unique species: species with its tag, distinct tags, or how many of its tags appear.</summary>
    public static int Count(BlackMarketContractDefinition contract, IEnumerable<CardDefinition> creatures)
    {
        if (contract == null) return 0;
        var species = UniqueSpecies(creatures);
        switch (contract.Requirement)
        {
            case BlackMarketRequirement.SpeciesWithTag:
                return species.Count(card => contract.Tags.Length == 1 && SlotCreatureSelector.HasTag(card, contract.Tags[0]));
            case BlackMarketRequirement.DistinctTags:
                return CreatureTagVocabulary.All.Count(tag => species.Any(card => SlotCreatureSelector.HasTag(card, tag)));
            case BlackMarketRequirement.EachTag:
                return contract.Tags.Count(tag => species.Any(card => SlotCreatureSelector.HasTag(card, tag)));
            default: return 0;
        }
    }

    /// <summary>The highest threshold a count reaches; rewards are not cumulative.</summary>
    public static BlackMarketTier TierFor(BlackMarketContractDefinition contract, int count)
    {
        if (contract == null) return BlackMarketTier.None;
        if (count >= contract.FullThreshold) return BlackMarketTier.Full;
        return contract.HasPartial && count >= contract.PartialThreshold ? BlackMarketTier.Partial : BlackMarketTier.None;
    }

    public static int BonusPercent(BlackMarketContractDefinition contract, BlackMarketTier tier) => contract == null ? 0
        : tier == BlackMarketTier.Full ? contract.FullBonusPercent : tier == BlackMarketTier.Partial ? contract.PartialBonusPercent : 0;

    /// <summary>A contract's standing against the creatures attached to the rig.</summary>
    public static BlackMarketProgress Evaluate(BlackMarketContractDefinition contract, IEnumerable<CardDefinition> attached)
    {
        int count = Count(contract, attached); var tier = TierFor(contract, count);
        return new BlackMarketProgress(contract, count, tier, BonusPercent(contract, tier));
    }

    /// <summary>The percentage of the normal haul, rounded up to a whole unit; never negative, saturating instead of overflowing.</summary>
    public static int Bonus(int normalHaul, int percent)
    {
        if (normalHaul <= 0 || percent <= 0) return 0;
        long scaled = (long)normalHaul * percent;
        long bonus = (scaled + 99) / 100;
        return bonus > int.MaxValue ? int.MaxValue : (int)bonus;
    }

    /// <summary>Settles a contract on the rig as it stands at expedition end against the resolved normal haul.</summary>
    public static BlackMarketSettlement Settle(BlackMarketContractDefinition contract, IEnumerable<CardDefinition> attached, int normalHaul)
    {
        var progress = Evaluate(contract, attached);
        return new BlackMarketSettlement(progress, Math.Max(0, normalHaul), Bonus(normalHaul, progress.BonusPercent));
    }

    /// <summary>Whether the full threshold is reachable with the species the player can currently find.</summary>
    public static bool IsEligible(BlackMarketContractDefinition contract, IEnumerable<CardDefinition> available)
        => contract != null && contract.Validate() == null && Count(contract, available) >= contract.FullThreshold;

    /// <summary>
    /// Draws up to the pool's offer count of distinct eligible contracts with the given random source (a dedicated stream,
    /// never the expedition's). Order follows the draw.
    /// </summary>
    public static BlackMarketContractDefinition[] Offer(BlackMarketContractPool pool, IEnumerable<CardDefinition> available, Random random)
    {
        if (pool == null || random == null) return Array.Empty<BlackMarketContractDefinition>();
        var species = UniqueSpecies(available);
        var eligible = pool.Contracts.Where(c => c != null).Distinct().Where(c => IsEligible(c, species)).ToList();
        for (int i = eligible.Count - 1; i > 0; i--) { int j = random.Next(i + 1); (eligible[i], eligible[j]) = (eligible[j], eligible[i]); }
        return eligible.Take(Math.Max(0, pool.OfferCount)).ToArray();
    }
}
