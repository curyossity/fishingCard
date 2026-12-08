using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Expedition-owned ordered species, duplicate upgrades, derived abilities and accumulated haul.</summary>
public sealed class RigRuntime
{
    private List<CardInstance> members = new List<CardInstance>();
    private List<CardInstance> removed = new List<CardInstance>();
    private int nextId = 1;
    public long Revision { get; private set; }
    public CardInstance[] Members => members.ToArray();
    public int HaulValue => checked(members.Sum(m => m.HaulValueContribution) + removed.Sum(m => m.HaulValueContribution));

    /// <summary>Finds species by stable identity rather than asset reference, tag, display name or position.</summary>
    public CardInstance FindSpecies(string id) => members.Find(m => string.Equals(m.Definition.UniqueId, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// How the rig reads at one moment, derived from committed members only and never stored. Copy rule-benders take the ability,
    /// level, devoured growth and owning tag of the first non-copying creature downstream; level auras raise every creature's
    /// level; counts-as rule-benders add tags from printed tags only, so their order never matters. Black Market contracts and
    /// the members' own tags keep the printed tags.
    /// </summary>
    private sealed class Reading
    {
        public RigAbilitySpec[] Abilities;
        public int[] Levels, OwnLevels, Devoured, Sources;
        public string[] OwnerTags;
        public HashSet<string>[] Tags;
    }

    /// <summary>Resolves copies first (their level auras count), then levels, then counts-as tags.</summary>
    private Reading Read()
    {
        int n = members.Count;
        var reading = new Reading { Abilities = new RigAbilitySpec[n], Levels = new int[n], OwnLevels = new int[n], Devoured = new int[n],
            Sources = new int[n], OwnerTags = new string[n], Tags = new HashSet<string>[n] };
        for (int i = n - 1; i >= 0; i--)
            reading.Sources[i] = HasKind(members[i].PrimaryAbility, RigAbilityKind.CopyDownstreamAbility) ? i + 1 < n ? reading.Sources[i + 1] : -1 : i;
        int levelBonus = 0;
        for (int i = 0; i < n; i++)
        {
            int source = reading.Sources[i];
            if (source < 0) continue;
            foreach (var effect in members[source].PrimaryAbility.Effects)
                if (effect.Kind == RigAbilityKind.LevelAura) levelBonus = checked(levelBonus + (int)effect.Amount(members[source].Level));
        }
        for (int i = 0; i < n; i++) reading.OwnLevels[i] = checked(members[i].Level + levelBonus);
        for (int i = 0; i < n; i++)
        {
            int source = reading.Sources[i] < 0 ? i : reading.Sources[i];
            reading.Abilities[i] = members[source].PrimaryAbility; reading.Levels[i] = reading.OwnLevels[source];
            reading.Devoured[i] = reading.Sources[i] < 0 ? 0 : members[source].DevouredLevels; reading.OwnerTags[i] = members[source].Tags[0];
            reading.Tags[i] = new HashSet<string>(members[i].Tags, StringComparer.OrdinalIgnoreCase);
        }
        for (int i = 0; i < n; i++)
        {
            if (reading.Sources[i] < 0) continue;
            foreach (var effect in reading.Abilities[i].Effects)
            {
                if (effect.Kind == RigAbilityKind.CopyUpstreamTag && i > 0) reading.Tags[i].UnionWith(members[i - 1].Tags);
                if (effect.Kind != RigAbilityKind.CountsAsTag) continue;
                for (int j = 0; j < n; j++)
                    if (effect.ValueTarget == RigValueTarget.Self ? j == i : j != i && Math.Abs(j - i) <= 2) reading.Tags[j].Add(effect.Tag);
            }
        }
        return reading;
    }

    /// <summary>
    /// Every member's tags as the rig currently reads them, in snapshot order: its own tags first, then any tag a rule-bender
    /// (counts-as or copy-upstream) lends it, in canonical order. Snapshots that are not all rig creatures keep their own tags.
    /// </summary>
    public static string[][] ReadTags(CardInstance[] snapshot)
    {
        snapshot = snapshot ?? Array.Empty<CardInstance>();
        if (snapshot.Any(m => m == null || !m.IsRigCreature || m.PrimaryAbility == null))
            return snapshot.Select(m => m == null ? Array.Empty<string>() : (string[])m.Tags.Clone()).ToArray();
        var reading = new RigRuntime { members = snapshot.ToList() }.Read();
        return snapshot.Select((m, i) => m.Tags.Concat(CreatureTagVocabulary.Normalize(reading.Tags[i].ToArray())
            .Where(t => !m.HasTag(t))).ToArray()).ToArray();
    }

    /// <summary>Whether an ability contains a component of the kind.</summary>
    private static bool HasKind(RigAbilitySpec ability, RigAbilityKind kind) => ability != null && ability.Effects.Any(e => e.Kind == kind);
    /// <summary>Whether placing this species eats a chosen neighbour (Devour).</summary>
    public static bool Devours(CardDefinition creature) => creature != null && HasKind(creature.PrimaryAbility.Snapshot(), RigAbilityKind.Devour);

    /// <summary>The neighbours a devouring species would face in a gap, nearest the Rod first; empty for other species or upgrades.</summary>
    public int[] DevourCandidates(CardDefinition creature, int position)
    {
        if (!Devours(creature) || FindSpecies(creature.UniqueId) != null || position < 0 || position > members.Count) return Array.Empty<int>();
        var result = new List<int>();
        if (position > 0) result.Add(members[position - 1].InstanceId);
        if (position < members.Count) result.Add(members[position].InstanceId);
        return result.ToArray();
    }

    /// <summary>Projects current positional amounts using the same reading as gameplay, including zero/inactive components.</summary>
    public static RigEffectProjection[] ProjectEffects(CardInstance[] snapshot)
    {
        var rig = new RigRuntime { members = (snapshot ?? Array.Empty<CardInstance>()).ToList() }; var reading = rig.Read(); var result = new List<RigEffectProjection>();
        for (int source = 0; source < rig.members.Count; source++)
        {
            var ability = reading.Abilities[source];
            for (int index = 0; index < ability.Effects.Count; index++)
            {
                var effect = ability.Effects[index];
                if (effect.Trigger != RigAbilityTrigger.Continuous && effect.Trigger != RigAbilityTrigger.Strike || effect.IsRuleBender) continue;
                int positions = rig.Count(source, effect, reading);
                result.Add(new RigEffectProjection(rig.members[source].InstanceId, index, positions, effect, checked(rig.AmountAt(source, effect, reading) * positions)));
            }
        }
        return result.ToArray();
    }

    /// <summary>Inspects positional dependencies and continuous value recipients in an independent committed or preview snapshot.</summary>
    public static RigAbilityLinks InspectAbility(CardInstance[] snapshot, int instanceId)
    {
        var rig = new RigRuntime { members = (snapshot ?? Array.Empty<CardInstance>()).ToList() }; var reading = rig.Read();
        int index = rig.members.FindIndex(m => m.InstanceId == instanceId);
        var supports = new HashSet<int>(); var recipients = new HashSet<int>();
        if (index >= 0)
        {
            if (reading.Sources[index] >= 0 && reading.Sources[index] != index) supports.Add(rig.members[index + 1].InstanceId);
            foreach (var effect in reading.Abilities[index].Effects)
            {
                if (effect.Kind == RigAbilityKind.CountsAsTag || effect.Kind == RigAbilityKind.LevelAura)
                {
                    for (int target = 0; target < rig.members.Count; target++)
                        if (target != index && (effect.Kind == RigAbilityKind.LevelAura || Math.Abs(target - index) <= 2)) recipients.Add(rig.members[target].InstanceId);
                    continue;
                }
                if (effect.Kind == RigAbilityKind.CopyUpstreamTag) { if (index > 0) supports.Add(rig.members[index - 1].InstanceId); continue; }
                // Completed acquisition grants cannot be strengthened by a future insertion.
                if (effect.Trigger != RigAbilityTrigger.Continuous && effect.Trigger != RigAbilityTrigger.Strike || effect.IsRuleBender
                    || rig.Count(index, effect, reading) == 0 || rig.AmountAt(index, effect, reading) == 0) continue;
                supports.UnionWith(rig.SupportingMembers(index, effect, reading));
                if (effect.Trigger == RigAbilityTrigger.Continuous
                    && (effect.Kind == RigAbilityKind.ValueBonus || effect.Kind == RigAbilityKind.ValueMultiplier))
                    for (int target = 0; target < rig.members.Count; target++)
                        if (target != index && rig.Targets(index, target, effect, reading) && HasTag(reading, target, effect.TargetTag))
                            recipients.Add(rig.members[target].InstanceId);
            }
        }
        return new RigAbilityLinks(supports, recipients);
    }

    /// <summary>Reports valid gaps, including continuous insertion restrictions, without changing the rig.</summary>
    public bool CanInsert(CardDefinition creature, int position, out string reason)
    {
        reason = null;
        if (creature == null || position < 0 || position > members.Count) { reason = "Invalid insertion position."; return false; }
        if (FindSpecies(creature.UniqueId) != null) { reason = "This species upgrades its existing position automatically."; return false; }
        var reading = Read();
        for (int i = 0; i < members.Count; i++)
            foreach (var rule in reading.Abilities[i].Effects)
            {
                if (rule.Trigger != RigAbilityTrigger.Continuous || rule.IsRuleBender || Count(i, rule, reading) == 0) continue;
                if (rule.Kind == RigAbilityKind.BlockInsertionBefore && position <= i
                    || rule.Kind == RigAbilityKind.BlockInsertionAfter && position > i)
                { reason = members[i].Definition.DisplayName + " blocks insertion " + (rule.Kind == RigAbilityKind.BlockInsertionBefore ? "before" : "after") + " it."; return false; }
            }
        return true;
    }

    /// <summary>Simulates complete acquisition (of a copy at its trophy size and catch depth, devouring the chosen neighbour when the
    /// species devours) on independent snapshots; no live revision, events, levels or value can change.</summary>
    public bool TryPreview(CardDefinition creature, int position, out CardInstance[] preview, out int haul, out string error, decimal size = 1, decimal depthFactor = 1, int devourTargetId = -1)
    {
        preview = Array.Empty<CardInstance>(); haul = HaulValue;
        var candidate = Clone();
        if (!candidate.TryAcquireCore(creature, position, size, depthFactor, devourTargetId, out _, out error)) return false;
        preview = candidate.Members; haul = candidate.HaulValue; return true;
    }

    /// <summary>Atomically inserts a new species (devouring the chosen neighbour when the species devours) or upgrades an existing
    /// one with a copy at its trophy size and catch depth, rejecting stale commands and numeric overflow.</summary>
    public bool TryAcquire(long revision, CardDefinition creature, int position, out bool upgraded, out string error, decimal size = 1, decimal depthFactor = 1, int devourTargetId = -1)
    {
        upgraded = false; error = null;
        if (revision != Revision) { error = "The rig changed. Review placement again."; return false; }
        var candidate = Clone();
        if (!candidate.TryAcquireCore(creature, position, size, depthFactor, devourTargetId, out upgraded, out error)) return false;
        Commit(candidate);
        return true;
    }

    /// <summary>Supports explicitly authorized removal effects; collected base value is retained and live positional bonuses are recalculated.</summary>
    public bool TryRemoveByAbility(long revision, int instanceId, out string error)
    {
        error = null;
        if (revision != Revision) return false;
        var candidate = Clone(); var target = candidate.members.Find(m => m.InstanceId == instanceId);
        if (target == null) return false;
        try
        {
            candidate.Remove(target); candidate.Recalculate();
            Commit(candidate); return true;
        }
        catch (OverflowException) { error = "Rig sale value exceeds supported whole-unit precision."; return false; }
    }

    /// <summary>Moves a member out of the line, keeping the value it collected (without positional bonuses) in the haul.</summary>
    private void Remove(CardInstance target)
    {
        members.Remove(target); target.SetRigValue(checked(target.AccumulatedBaseValue + target.TriggeredRigValue)); removed.Add(target);
    }

    /// <summary>Captures all earned value before cleanup, including duplicates and preserved base value from removed creatures.</summary>
    public CardInstance[] CreateHaulSnapshot() => members.Concat(removed).Select(m => m.CreateSnapshot()).ToArray();

    /// <summary>Clears all temporary levels, copies and value while invalidating commands from the previous expedition.</summary>
    public void Reset() { members.Clear(); removed.Clear(); nextId = 1; Revision++; }

    /// <summary>Builds immutable current-level scoring and assistance from committed positions only, as the rig reads (copies,
    /// level auras and counts-as tags included).</summary>
    public LandingRigMember[] SnapshotForLanding(out int extraAttempts, out int protectedMisses)
    {
        extraAttempts = protectedMisses = 0; var result = new List<LandingRigMember>(); var reading = Read();
        for (int i = 0; i < members.Count; i++)
        {
            var member = members[i]; var rules = new List<LandingRigRule>(); var ability = reading.Abilities[i];
            bool copied = reading.Sources[i] >= 0 && reading.Sources[i] != i;
            foreach (var effect in ability.Effects)
            {
                if (effect.Trigger != RigAbilityTrigger.Continuous && effect.Trigger != RigAbilityTrigger.Strike || effect.IsRuleBender) continue;
                int positions = Count(i, effect, reading);
                decimal amount = checked(AmountAt(i, effect, reading) * positions);
                if (amount == 0) continue;
                string label = (copied ? member.PrimaryAbility.Name + ": " : "") + ability.Name + " (Lv " + reading.Levels[i] + ")";
                if (effect.Kind == RigAbilityKind.LandingBonus || effect.Kind == RigAbilityKind.LandingMultiplier
                    || effect.Kind == RigAbilityKind.PeakBase || effect.Kind == RigAbilityKind.ZoneWidth
                    || effect.Kind == RigAbilityKind.CriticalWidth || effect.Kind == RigAbilityKind.SlowInZone
                    || effect.Kind == RigAbilityKind.ExtraAttempts || effect.Kind == RigAbilityKind.MissProtection)
                    rules.Add(LandingRigRule.FromAbility(label, effect, amount,
                        RigAbilityText.Describe(ability, reading.Levels[i], false)
                        + (effect.PerPosition && IsCounted(effect.Count)
                            ? "\nCounted " + positions + (effect.Count == RigPositionCount.DistinctTagsBefore || effect.Count == RigPositionCount.DistinctOtherTags ? " different tags."
                                : effect.Count == RigPositionCount.AdjacentLevels || effect.Count == RigPositionCount.DevouredLevels ? " levels." : " matching creatures.") : ""),
                        SupportingMembers(i, effect, reading)));
                if (effect.Kind == RigAbilityKind.ExtraAttempts && effect.Trigger == RigAbilityTrigger.Continuous) extraAttempts = checked(extraAttempts + (int)amount);
                if (effect.Kind == RigAbilityKind.MissProtection) protectedMisses = checked(protectedMisses + (int)amount);
            }
            result.Add(new LandingRigMember(member.InstanceId, member.Definition.DisplayName, CatchAttachmentRole.Catch, reading.Tags[i].ToArray(), rules.ToArray(), reading.Levels[i], member.Definition.Rarity));
        }
        return result.ToArray();
    }

    /// <summary>Counts that number positions (rather than switching a rule on or off) are explained with their count.</summary>
    private static bool IsCounted(RigPositionCount count) => count != RigPositionCount.Once && count != RigPositionCount.Center && count != RigPositionCount.LineTip
        && count != RigPositionCount.DifferentNeighbors && count != RigPositionCount.LastThree && count != RigPositionCount.BothNeighbors;

    /// <summary>Applies only the matching acquisition trigger; continuous derivation never retriggers a grant. A newly placed
    /// devouring species eats the chosen neighbour (required when it has any): the neighbour leaves the line, its collected value
    /// stays in the haul, and its levels become the devourer's growth.</summary>
    private bool TryAcquireCore(CardDefinition creature, int position, decimal size, decimal depthFactor, int devourTargetId, out bool upgraded, out string error)
    {
        upgraded = false; error = null;
        try
        {
            if (creature == null) { error = "No landed creature."; return false; }
            var member = FindSpecies(creature.UniqueId); upgraded = member != null;
            if (!upgraded)
            {
                if (!CanInsert(creature, position, out error)) return false;
                int[] prey = DevourCandidates(creature, position);
                if (prey.Length > 0 && Array.IndexOf(prey, devourTargetId) < 0) { error = "Choose the neighbour " + creature.DisplayName + " devours."; return false; }
                member = CardInstance.CreateRigCreature(nextId++, creature, size, depthFactor); members.Insert(position, member);
                if (prey.Length > 0)
                {
                    var eaten = members.Find(m => m.InstanceId == devourTargetId);
                    member.AddDevouredLevels(eaten.Level); Remove(eaten);
                }
            }
            else member.UpgradeRigCreature(size, depthFactor);
            int index = members.IndexOf(member); var reading = Read();
            foreach (var effect in member.PrimaryAbility.Effects)
                if (effect.Trigger == (upgraded ? RigAbilityTrigger.Upgraded : RigAbilityTrigger.Acquired) && effect.Kind == RigAbilityKind.ValueBonus)
                    member.GrantRigValue(checked((int)(AmountAt(index, effect, reading) * Count(index, effect, reading))));
            Recalculate();
            SnapshotForLanding(out _, out _); // Validate new power before committing a potentially unusable build.
            _ = HaulValue;
            return true;
        }
        catch (ArgumentException exception) { error = exception.Message; return false; }
        catch (OverflowException) { error = "Rig growth exceeds supported numeric precision. Review ability tuning."; return false; }
    }

    /// <summary>Derives all flat value bonuses before multiplier products from base accumulated value, never from previous derived totals.</summary>
    private void Recalculate()
    {
        var reading = Read();
        var bonuses = new decimal[members.Count]; var multipliers = Enumerable.Repeat(1m, members.Count).ToArray();
        for (int source = 0; source < members.Count; source++)
            foreach (var effect in reading.Abilities[source].Effects)
            {
                if (effect.Trigger != RigAbilityTrigger.Continuous || effect.Kind != RigAbilityKind.ValueBonus && effect.Kind != RigAbilityKind.ValueMultiplier) continue;
                decimal amount = checked(AmountAt(source, effect, reading) * Count(source, effect, reading));
                for (int target = 0; target < members.Count; target++)
                {
                    if (!Targets(source, target, effect, reading) || !HasTag(reading, target, effect.TargetTag)) continue;
                    if (effect.Kind == RigAbilityKind.ValueBonus) bonuses[target] = checked(bonuses[target] + amount);
                    else multipliers[target] = checked(multipliers[target] * (1 + amount));
                }
            }
        for (int i = 0; i < members.Count; i++)
            members[i].SetRigValue(checked((int)((members[i].AccumulatedBaseValue + members[i].TriggeredRigValue + bonuses[i]) * multipliers[i])));
    }

    /// <summary>The amount a component gives at a position: at its reading level, using the Line Tip amount at the tip.</summary>
    private decimal AmountAt(int index, RigAbilityEffect effect, Reading reading) => effect.Amount(reading.Levels[index], index == members.Count - 1);

    /// <summary>Counts qualifying positions once, regardless of their copy count or level, then applies the position divisor.</summary>
    private int Count(int index, RigAbilityEffect effect, Reading reading)
    {
        int n = members.Count;
        if (effect.Count == RigPositionCount.Once) return 1;
        if (effect.Count == RigPositionCount.Center) return index > 0 && index * 2 == n - 1 ? 1 : 0;
        if (effect.Count == RigPositionCount.LineTip) return index == n - 1 ? 1 : 0;
        if (effect.Count == RigPositionCount.LastThree) return index >= n - 3 ? 1 : 0;
        if (effect.Count == RigPositionCount.DevouredLevels) return reading.Devoured[index];
        if (effect.Count == RigPositionCount.DifferentNeighbors)
            return index > 0 && index + 1 < n && !string.Equals(members[index - 1].Tags[0], members[index + 1].Tags[0], StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        if (effect.Count == RigPositionCount.DistinctTagsBefore || effect.Count == RigPositionCount.DistinctOtherTags)
        {
            var tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int j = 0; j < n; j++)
                if (effect.Count == RigPositionCount.DistinctTagsBefore ? j < index : j != index)
                    foreach (string tag in reading.Tags[j])
                        if (effect.Count != RigPositionCount.DistinctOtherTags || !reading.Tags[index].Contains(tag)) tags.Add(tag);
            return effect.PerPosition ? tags.Count : tags.Count > 0 ? 1 : 0;
        }
        int count = 0;
        switch (effect.Count)
        {
            case RigPositionCount.ContiguousOther:
            case RigPositionCount.Chain:
                if (!HasTag(reading, index, effect.Tag)) return 0;
                if (effect.Count == RigPositionCount.Chain) count++;
                for (int j = index - 1; j >= 0 && HasTag(reading, j, effect.Tag); j--) count++;
                for (int j = index + 1; j < n && HasTag(reading, j, effect.Tag); j++) count++;
                break;
            case RigPositionCount.BothNeighbors:
                count = index > 0 && index + 1 < n && HasTag(reading, index - 1, effect.Tag) && HasTag(reading, index + 1, effect.Tag) ? 2 : 0; break;
            case RigPositionCount.AfterUntilTag:
                for (int j = index + 1; j < n && !HasTag(reading, j, effect.Tag); j++) count++;
                break;
            case RigPositionCount.RodEndOthersTimesTag:
                if (index != 0) return 0;
                for (int j = 0; j < n; j++) if (HasTag(reading, j, effect.Tag)) count++;
                count = checked(count * (n - 1)); break;
            case RigPositionCount.AdjacentLevels:
                for (int j = Math.Max(0, index - 1); j <= Math.Min(n - 1, index + 1); j++)
                    if (j != index && HasTag(reading, j, effect.Tag)) count = checked(count + reading.OwnLevels[j]);
                break;
            default:
                for (int j = 0; j < n; j++)
                {
                    bool location = effect.Count == RigPositionCount.Adjacent ? Math.Abs(j - index) == 1
                        : effect.Count == RigPositionCount.Before ? j < index : effect.Count == RigPositionCount.After ? j > index : j != index;
                    if (location && HasTag(reading, j, effect.Tag)) count++;
                }
                break;
        }
        count /= effect.PositionsPerUnit;
        return effect.PerPosition ? count : count > 0 ? 1 : 0;
    }

    /// <summary>Freezes positional enablers beside their resolved count; views never reconstruct rig conditions.</summary>
    private int[] SupportingMembers(int index, RigAbilityEffect effect, Reading reading)
    {
        var result = new List<int>(); int n = members.Count;
        if (reading.Sources[index] >= 0 && reading.Sources[index] != index) result.Add(members[index + 1].InstanceId);
        switch (effect.Count)
        {
            case RigPositionCount.Once: case RigPositionCount.Center: case RigPositionCount.LineTip: case RigPositionCount.LastThree: case RigPositionCount.DevouredLevels:
                return result.ToArray();
            case RigPositionCount.ContiguousOther: case RigPositionCount.Chain:
                if (!HasTag(reading, index, effect.Tag)) return result.ToArray();
                for (int j = index - 1; j >= 0 && HasTag(reading, j, effect.Tag); j--) result.Add(members[j].InstanceId);
                for (int j = index + 1; j < n && HasTag(reading, j, effect.Tag); j++) result.Add(members[j].InstanceId);
                return result.ToArray();
            case RigPositionCount.AfterUntilTag:
                for (int j = index + 1; j < n && !HasTag(reading, j, effect.Tag); j++) result.Add(members[j].InstanceId);
                return result.ToArray();
            case RigPositionCount.RodEndOthersTimesTag:
                for (int j = 0; j < n; j++) if (j != index && HasTag(reading, j, effect.Tag)) result.Add(members[j].InstanceId);
                return result.ToArray();
        }
        for (int j = 0; j < n; j++)
        {
            bool matches = effect.Count == RigPositionCount.Adjacent || effect.Count == RigPositionCount.DifferentNeighbors || effect.Count == RigPositionCount.BothNeighbors
                || effect.Count == RigPositionCount.AdjacentLevels ? Math.Abs(j - index) == 1
                : effect.Count == RigPositionCount.Before || effect.Count == RigPositionCount.DistinctTagsBefore ? j < index
                : effect.Count == RigPositionCount.After ? j > index : j != index;
            if (matches && HasTag(reading, j, effect.Tag)
                && (effect.Count != RigPositionCount.DistinctOtherTags || !reading.Tags[j].Any(tag => reading.Tags[index].Contains(tag)))) result.Add(members[j].InstanceId);
        }
        return result.ToArray();
    }

    /// <summary>Resolves directional value recipients with index zero nearest the Rod.</summary>
    private bool Targets(int source, int target, RigAbilityEffect effect, Reading reading)
    {
        if (effect.ValueTarget == RigValueTarget.UntilNextSameTag)
        {
            if (target <= source) return false;
            for (int j = source + 1; j <= target; j++)
                if (HasTag(reading, j, reading.OwnerTags[source])) return false;
            return true;
        }
        if (effect.ValueTarget == RigValueTarget.Chain)
        {
            string tag = string.IsNullOrWhiteSpace(effect.TargetTag) ? reading.OwnerTags[source] : effect.TargetTag;
            if (!HasTag(reading, source, tag)) return false;
            for (int j = Math.Min(source, target); j <= Math.Max(source, target); j++) if (!HasTag(reading, j, tag)) return false;
            return true;
        }
        return effect.ValueTarget == RigValueTarget.Self ? source == target
        : effect.ValueTarget == RigValueTarget.Adjacent ? Math.Abs(source - target) == 1
        : effect.ValueTarget == RigValueTarget.WithinTwo ? source != target && Math.Abs(source - target) <= 2
        : effect.ValueTarget == RigValueTarget.Before ? target < source : effect.ValueTarget == RigValueTarget.After ? target > source : true;
    }
    /// <summary>An empty tag filter includes every species without requiring a universal tag; tags include counts-as grants.</summary>
    private static bool HasTag(Reading reading, int index, string tag) => string.IsNullOrWhiteSpace(tag) || reading.Tags[index].Contains(tag.Trim());
    /// <summary>Creates a fully independent candidate for transactional changes and placement previews.</summary>
    private RigRuntime Clone() => new RigRuntime { members = members.Select(m => m.CreateSnapshot()).ToList(),
        removed = removed.Select(m => m.CreateSnapshot()).ToList(), nextId = nextId, Revision = Revision };

    /// <summary>Commits a prevalidated state while preserving existing object identities for pooled views and scroll state.</summary>
    private void Commit(RigRuntime candidate)
    {
        var existing = members.Concat(removed).ToDictionary(m => m.InstanceId);
        Func<CardInstance, CardInstance> adopt = next =>
        {
            if (!existing.TryGetValue(next.InstanceId, out var original)) return next;
            original.ApplyRigCandidate(next); return original;
        };
        members = candidate.members.Select(adopt).ToList(); removed = candidate.removed.Select(adopt).ToList();
        nextId = candidate.nextId; Revision++;
    }
}
