using System;
using System.Collections.Generic;

/// <summary>What one Branching Descent node promises about its encounter.</summary>
public readonly struct DescentGuarantee : IEquatable<DescentGuarantee>
{
    public DescentEncounterKind Kind { get; }
    /// <summary>The guaranteed tag of a Tag node; otherwise null.</summary>
    public string Tag { get; }
    /// <summary>The guaranteed rarity of a Rarity node.</summary>
    public CardRarity Rarity { get; }

    public DescentGuarantee(DescentEncounterKind kind, string tag = null, CardRarity rarity = CardRarity.Common)
    { Kind = kind; Tag = kind == DescentEncounterKind.Tag ? tag : null; Rarity = kind == DescentEncounterKind.Rarity ? rarity : CardRarity.Common; }

    /// <summary>The short label shown on the map node.</summary>
    public string Label => Kind switch
    {
        DescentEncounterKind.Tag => Tag,
        DescentEncounterKind.Rarity => Rarity.ToString(),
        DescentEncounterKind.DuplicateSpecies => "Upgrade",
        DescentEncounterKind.NewSpecies => "New species",
        DescentEncounterKind.HighValue => "High value",
        DescentEncounterKind.Apex => "Apex",
        DescentEncounterKind.Treasure => "Treasure",
        _ => "Unknown"
    };

    /// <summary>One line explaining the guarantee to the player.</summary>
    public string Description => Kind switch
    {
        DescentEncounterKind.Tag => Article(Tag) + " " + Tag + " creature.",
        DescentEncounterKind.Rarity => Article(Rarity.ToString()) + " " + Rarity + " creature.",
        DescentEncounterKind.DuplicateSpecies => "A species already in your rig: landing it upgrades that creature.",
        DescentEncounterKind.NewSpecies => "A species not yet in your rig: landing it expands the rig.",
        DescentEncounterKind.HighValue => "A Trophy: no ability, worth a fortune, and harder to land.",
        DescentEncounterKind.Apex => "The biome's Apex: much harder to land.",
        DescentEncounterKind.Treasure => "Treasure.",
        _ => "Any creature of these waters."
    };

    /// <summary>"An" before a vowel (An Anchored, An Elusive, An Armored), otherwise "A".</summary>
    private static string Article(string word) => !string.IsNullOrEmpty(word) && "AEIOUaeiou".IndexOf(word[0]) >= 0 ? "An" : "A";

    public bool Equals(DescentGuarantee other) => Kind == other.Kind && Tag == other.Tag && Rarity == other.Rarity;
    public override bool Equals(object obj) => obj is DescentGuarantee other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Kind, Tag, Rarity);
}

/// <summary>
/// One biome's Branching Descent for an expedition: the chosen template's nodes with their guarantees (assigned once, at
/// generation, and fixed), the player's position and which nodes are reachable. Read top (start) to bottom (end); choosing a node
/// moves down one depth and only its linked nodes stay reachable, so there is no backtracking. Pure state: no Unity objects or
/// randomness after generation; commands carry the map revision so stale view input is rejected.
/// </summary>
public sealed class DescentMapRuntime
{
    /// <summary>One node of the generated map.</summary>
    public sealed class Node
    {
        public int Index { get; }
        public string Id { get; }
        public int Row { get; }
        public float X { get; }
        public IReadOnlyList<int> Next { get; }
        public DescentGuarantee Guarantee { get; }
        public bool Visited { get; internal set; }

        internal Node(int index, string id, int row, float x, int[] next, DescentGuarantee guarantee)
        { Index = index; Id = id; Row = row; X = x; Next = Array.AsReadOnly(next); Guarantee = guarantee; }
    }

    private readonly Node[] nodes;
    public string BiomeId { get; }
    public string TemplateId { get; }
    public string TemplateName { get; }
    public int RowCount { get; }
    /// <summary>The template's painted map the view draws (presentation only; never consulted by the rules).</summary>
    public DescentMapArt Art { get; }
    public IReadOnlyList<Node> Nodes => nodes;
    /// <summary>The node the player is on; -1 before the first choice.</summary>
    public int CurrentIndex { get; private set; } = -1;
    public Node Current => CurrentIndex >= 0 ? nodes[CurrentIndex] : null;
    /// <summary>Changes on every move, so view commands built against an earlier state are rejected.</summary>
    public long Revision { get; private set; } = 1;
    /// <summary>True once the player stands on the last depth (its encounter resolved by the caller).</summary>
    public bool AtBottom => Current != null && Current.Row == RowCount - 1;

    private DescentMapRuntime(Node[] nodes, string biomeId, DescentMapTemplate template, int rows)
    { this.nodes = nodes; BiomeId = biomeId; TemplateId = template.TemplateId; TemplateName = template.DisplayName; RowCount = rows; Art = template.Art; }

    /// <summary>The nodes the player may choose now: the first depth before any move, then the current node's links.</summary>
    public IReadOnlyList<Node> Reachable()
    {
        var result = new List<Node>();
        if (Current == null) { foreach (var node in nodes) if (node.Row == 0) result.Add(node); }
        else foreach (int next in Current.Next) result.Add(nodes[next]);
        return result;
    }

    /// <summary>Whether a node can be chosen with this revision.</summary>
    public bool CanChoose(long revision, int index)
    {
        if (revision != Revision || index < 0 || index >= nodes.Length) return false;
        foreach (var node in Reachable()) if (node.Index == index) return true;
        return false;
    }

    /// <summary>Moves onto a reachable node (after its encounter was successfully prepared); returns false for stale or illegal input.</summary>
    public bool TryMove(long revision, int index)
    {
        if (!CanChoose(revision, index)) return false;
        CurrentIndex = index; nodes[index].Visited = true; Revision++;
        return true;
    }

    /// <summary>
    /// Builds the map for one biome from a validated template: the first depth offers tag encounters only; every other ordinary
    /// node gets a weighted encounter kind (tags and rarities only those the biome offers); the template's Apex node gets the
    /// Apex; and sibling nodes on a depth avoid identical guarantees where possible (so the first depth offers different tags). Treasure is never placed (its reward is undesigned).
    /// </summary>
    public static DescentMapRuntime Generate(DescentMapTemplate template, string biomeId, DescentSettings settings,
        IReadOnlyCollection<string> availableTags, bool[] availableRarities, Random random)
    {
        if (template == null || settings == null || random == null) throw new ArgumentException("A descent map needs a template, settings and randomness.");
        string error = template.Validate(settings.MinimumEncounters);
        if (error != null) throw new ArgumentException(error);
        if (availableTags == null || availableTags.Count == 0) throw new ArgumentException("The biome has no eligible creature tags for a descent map.");
        var tags = new List<string>(availableTags);
        var source = template.Nodes;
        var index = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < source.Count; i++) index[source[i].Id] = i;
        var rowGuarantees = new Dictionary<int, List<DescentGuarantee>>();
        var result = new Node[source.Count];
        for (int i = 0; i < source.Count; i++)
        {
            var authored = source[i];
            if (!rowGuarantees.TryGetValue(authored.Row, out var siblings)) rowGuarantees[authored.Row] = siblings = new List<DescentGuarantee>();
            DescentGuarantee guarantee = new DescentGuarantee(DescentEncounterKind.Apex);
            if (!authored.Apex)
            {
                // Re-roll a few times so a depth rarely offers the same promise twice.
                for (int attempt = 0; attempt < 8; attempt++)
                {
                    guarantee = Roll(settings, authored.Row == 0, tags, availableRarities, siblings, random);
                    if (!siblings.Contains(guarantee)) break;
                }
            }
            siblings.Add(guarantee);
            var next = new int[authored.Next.Count];
            for (int n = 0; n < next.Length; n++) next[n] = index[authored.Next[n]];
            result[i] = new Node(i, authored.Id, authored.Row, authored.X, next, guarantee);
        }
        return new DescentMapRuntime(result, biomeId, template, template.RowCount);
    }

    /// <summary>One node's guarantee; a tag node takes a tag its depth has not offered yet while one remains.</summary>
    private static DescentGuarantee Roll(DescentSettings settings, bool firstDepth, List<string> tags, bool[] rarities,
        List<DescentGuarantee> siblings, Random random)
    {
        var kind = settings.RollKind(random, firstDepth);
        var fresh = tags.FindAll(tag => !siblings.Exists(s => s.Kind == DescentEncounterKind.Tag && s.Tag == tag));
        var choices = fresh.Count > 0 ? fresh : tags;
        return kind switch
        {
            DescentEncounterKind.Tag => new DescentGuarantee(kind, choices[random.Next(choices.Count)]),
            DescentEncounterKind.Rarity => new DescentGuarantee(kind, null, settings.RollGuaranteedRarity(random, rarities)),
            _ => new DescentGuarantee(kind)
        };
    }
}
