using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>One species as a contract reads the rig: the species and its own level from duplicate captures, in rig order.</summary>
public readonly struct BlackMarketRigEntry
{
    public readonly CardDefinition Species;
    public readonly int Level;
    public BlackMarketRigEntry(CardDefinition species, int level) { Species = species; Level = Math.Max(1, level); }
}

/// <summary>A contract's standing against a rig: its progress number, the number that meets it and the bonus it pays.</summary>
public readonly struct BlackMarketProgress
{
    public readonly BlackMarketContractDefinition Contract;
    public readonly int Count;
    public readonly int Target;
    public BlackMarketProgress(BlackMarketContractDefinition contract, int count)
    { Contract = contract; Count = count; Target = contract != null ? contract.Target : 0; }
    public bool HasContract => Contract != null;
    /// <summary>Whether the requirement is met.</summary>
    public bool Complete => Contract != null && Count >= Target;
    /// <summary>The percentage the contract pays as the rig stands: its bonus when met, else nothing.</summary>
    public int BonusPercent => Complete ? Contract.BonusPercent : 0;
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
/// Black Market rules: reading the rig species by species, the rounded-up percentage bonus, offer eligibility against the
/// content the player can actually find, and seeded offers. Pure; never touches gameplay randomness or the rig.
/// </summary>
public static class BlackMarketRuntime
{
    /// <summary>Distinct species (by stable creature id, else by definition) among the given creatures, in order.</summary>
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

    /// <summary>The rig as a contract reads it: each attached species once, in rig order, at its own level.</summary>
    public static List<BlackMarketRigEntry> Entries(IEnumerable<CardInstance> members)
    {
        var list = (members ?? Enumerable.Empty<CardInstance>()).Where(m => m != null && m.Definition != null).ToList();
        var species = UniqueSpecies(list.Select(m => m.Definition));
        return species.Select(s => new BlackMarketRigEntry(s, list.Where(m => Same(m.Definition, s)).Max(m => m.Level))).ToList();
    }

    /// <summary>Species given without a rig (tests, offers): each once, in the given order, at level 1.</summary>
    public static List<BlackMarketRigEntry> Entries(IEnumerable<CardDefinition> creatures) =>
        UniqueSpecies(creatures).Select(s => new BlackMarketRigEntry(s, 1)).ToList();

    private static bool Same(CardDefinition a, CardDefinition b) =>
        a == b || !string.IsNullOrEmpty(a.UniqueId) && string.Equals(a.UniqueId, b.UniqueId, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The contract's progress number over the rig's species: species with its tag; distinct tags; for a combination, each tag's
    /// species up to the threshold, summed; all species; species of its rarity or rarer; the highest level any species reached;
    /// or the longest run of its tag in consecutive positions.
    /// </summary>
    public static int Count(BlackMarketContractDefinition contract, IReadOnlyList<BlackMarketRigEntry> rig)
    {
        if (contract == null || rig == null) return 0;
        string tag = contract.Tags.Length > 0 ? contract.Tags[0] : null;
        switch (contract.Requirement)
        {
            case BlackMarketRequirement.SpeciesWithTag: return tag == null ? 0 : rig.Count(e => CreaturePool.HasTag(e.Species, tag));
            case BlackMarketRequirement.DistinctTags: return CreatureTagVocabulary.All.Count(t => rig.Any(e => CreaturePool.HasTag(e.Species, t)));
            case BlackMarketRequirement.EachTag: return contract.Tags.Sum(t => Math.Min(contract.Threshold, rig.Count(e => CreaturePool.HasTag(e.Species, t))));
            case BlackMarketRequirement.DistinctSpecies: return rig.Count;
            case BlackMarketRequirement.SpeciesOfRarity: return rig.Count(e => e.Species.Rarity >= contract.Rarity);
            case BlackMarketRequirement.SpeciesAtLevel: return rig.Count == 0 ? 0 : rig.Max(e => e.Level);
            case BlackMarketRequirement.AdjacentTag:
                int best = 0, run = 0;
                foreach (var entry in rig) { run = tag != null && CreaturePool.HasTag(entry.Species, tag) ? run + 1 : 0; best = Math.Max(best, run); }
                return best;
            default: return 0;
        }
    }

    /// <summary>The contract's count over species given without a rig (in the given order, at level 1).</summary>
    public static int Count(BlackMarketContractDefinition contract, IEnumerable<CardDefinition> creatures) => Count(contract, Entries(creatures));

    /// <summary>The contract's count over the creatures attached to the rig, in rig order, at their own levels.</summary>
    public static int Count(BlackMarketContractDefinition contract, IEnumerable<CardInstance> members) => Count(contract, Entries(members));

    /// <summary>A contract's standing against the rig.</summary>
    public static BlackMarketProgress Evaluate(BlackMarketContractDefinition contract, IReadOnlyList<BlackMarketRigEntry> rig) =>
        new BlackMarketProgress(contract, Count(contract, rig));

    /// <summary>A contract's standing against the creatures attached to the rig, in rig order.</summary>
    public static BlackMarketProgress Evaluate(BlackMarketContractDefinition contract, IEnumerable<CardInstance> members) => Evaluate(contract, Entries(members));

    /// <summary>A contract's standing against species given without a rig (in the given order, at level 1).</summary>
    public static BlackMarketProgress Evaluate(BlackMarketContractDefinition contract, IEnumerable<CardDefinition> creatures) => Evaluate(contract, Entries(creatures));

    /// <summary>The percentage of the normal haul, rounded up to a whole unit; never negative, saturating instead of overflowing.</summary>
    public static int Bonus(int normalHaul, int percent)
    {
        if (normalHaul <= 0 || percent <= 0) return 0;
        long scaled = (long)normalHaul * percent;
        long bonus = (scaled + 99) / 100;
        return bonus > int.MaxValue ? int.MaxValue : (int)bonus;
    }

    /// <summary>Settles a contract on the rig as it stands at expedition end against the resolved normal haul.</summary>
    public static BlackMarketSettlement Settle(BlackMarketContractDefinition contract, IReadOnlyList<BlackMarketRigEntry> rig, int normalHaul)
    {
        var progress = Evaluate(contract, rig);
        return new BlackMarketSettlement(progress, Math.Max(0, normalHaul), Bonus(normalHaul, progress.BonusPercent));
    }

    /// <summary>Settles a contract on the attached creatures, in rig order.</summary>
    public static BlackMarketSettlement Settle(BlackMarketContractDefinition contract, IEnumerable<CardInstance> members, int normalHaul) =>
        Settle(contract, Entries(members), normalHaul);

    /// <summary>Settles a contract on species given without a rig (in the given order, at level 1).</summary>
    public static BlackMarketSettlement Settle(BlackMarketContractDefinition contract, IEnumerable<CardDefinition> creatures, int normalHaul) =>
        Settle(contract, Entries(creatures), normalHaul);

    /// <summary>
    /// Whether the requirement can be met with the species the player can currently find. Any species can be upgraded by catching
    /// it again, and species can be placed side by side, so a level contract needs one species and a side-by-side contract needs
    /// enough species of its tag.
    /// </summary>
    public static bool IsEligible(BlackMarketContractDefinition contract, IEnumerable<CardDefinition> available)
    {
        if (contract == null || contract.Validate() != null) return false;
        var species = Entries(available);
        switch (contract.Requirement)
        {
            case BlackMarketRequirement.SpeciesAtLevel: return species.Count > 0;
            case BlackMarketRequirement.AdjacentTag: return species.Count(e => CreaturePool.HasTag(e.Species, contract.Tags[0])) >= contract.Threshold;
            default: return Count(contract, species) >= contract.Target;
        }
    }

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
