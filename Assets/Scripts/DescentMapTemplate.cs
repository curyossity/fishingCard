using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One handcrafted Branching Descent layout for a biome: rows of encounter nodes read top (biome start) to bottom (biome end),
/// with the links from each node to the nodes it opens on the next row and the position of the optional Apex node. Layout only:
/// encounter guarantees are assigned when an expedition generates the map (DescentMapRuntime).
/// </summary>
[CreateAssetMenu(menuName = "Fishing Cards/Descent Map Template")]
public sealed class DescentMapTemplate : ScriptableObject
{
    /// <summary>One authored node: its row (depth), horizontal position across the map (0 left .. 1 right) and onward links.</summary>
    [Serializable]
    public sealed class Node
    {
        [SerializeField] private string id;
        [SerializeField, Min(0)] private int row;
        [SerializeField, Range(0, 1)] private float x = .5f;
        [SerializeField] private string[] next = Array.Empty<string>();
        [SerializeField] private bool apex;

        public string Id => id;
        public int Row => row;
        public float X => x;
        public IReadOnlyList<string> Next => next ?? Array.Empty<string>();
        public bool Apex => apex;

        /// <summary>Serialization constructor.</summary>
        public Node() { }

        /// <summary>Authoring constructor used by the editor setup.</summary>
        public Node(string id, int row, float x, bool apex, params string[] next)
        { this.id = id; this.row = row; this.x = x; this.apex = apex; this.next = next ?? Array.Empty<string>(); }
    }

    [SerializeField] private string templateId;
    [SerializeField] private string displayName;
    [SerializeField] private Node[] nodes = Array.Empty<Node>();
    [Tooltip("The layout's painted map: background, route layer, icon positions and per-link highlights.")]
    [SerializeField] private DescentMapArt art;

    public string TemplateId => templateId;
    public string DisplayName => displayName;
    public IReadOnlyList<Node> Nodes => nodes ?? Array.Empty<Node>();
    public DescentMapArt Art => art;

    /// <summary>The number of depths (rows) in this layout.</summary>
    public int RowCount
    {
        get { int rows = 0; foreach (var node in Nodes) if (node != null) rows = Math.Max(rows, node.Row + 1); return rows; }
    }

    /// <summary>Editor authoring: replaces the layout.</summary>
    public void Author(string id, string name, Node[] layout) { templateId = id; displayName = name; nodes = layout ?? Array.Empty<Node>(); }

    /// <summary>Editor authoring: assigns the layout's painted map (null for a layout not yet painted).</summary>
    public void AuthorArt(DescentMapArt painted) { art = painted; }

    /// <summary>
    /// Checks the layout rules: unique ids; contiguous rows of 1–3 nodes; every link goes one row down; every node but the last
    /// row's has an onward link and every node but the first row's is reachable; exactly one Apex node, near the end, on a row with
    /// another choice so it stays optional; and at least minimumEncounters rows, so every route has that many encounters.
    /// Returns null when valid, otherwise the first problem found.
    /// </summary>
    public string Validate(int minimumEncounters)
    {
        var byId = new Dictionary<string, Node>(StringComparer.Ordinal);
        foreach (var node in Nodes)
        {
            if (node == null || string.IsNullOrWhiteSpace(node.Id)) return name + ": a node has no id.";
            if (!byId.TryAdd(node.Id, node)) return name + ": duplicate node id " + node.Id + ".";
        }
        int rows = RowCount;
        if (rows < Math.Max(1, minimumEncounters)) return name + ": " + rows + " depths, fewer than the required " + minimumEncounters + " encounters.";
        var perRow = new int[rows]; var incoming = new HashSet<string>(StringComparer.Ordinal);
        Node apex = null; int apexCount = 0;
        foreach (var node in Nodes)
        {
            perRow[node.Row]++;
            if (node.Apex) { apex = node; apexCount++; }
            if (node.Row < rows - 1 && node.Next.Count == 0) return name + ": node " + node.Id + " leads nowhere.";
            foreach (string link in node.Next)
            {
                if (!byId.TryGetValue(link ?? "", out Node target)) return name + ": node " + node.Id + " links to a missing node " + link + ".";
                if (target.Row != node.Row + 1) return name + ": node " + node.Id + " must link one depth down.";
                incoming.Add(target.Id);
            }
        }
        for (int r = 0; r < rows; r++)
            if (perRow[r] < 1 || perRow[r] > 3) return name + ": depth " + (r + 1) + " has " + perRow[r] + " choices (1–3 allowed).";
        foreach (var node in Nodes)
            if (node.Row > 0 && !incoming.Contains(node.Id)) return name + ": node " + node.Id + " cannot be reached.";
        if (apexCount != 1) return name + ": needs exactly one Apex node, found " + apexCount + ".";
        if (apex.Row < rows - 3) return name + ": the Apex node must be within the last three depths.";
        if (perRow[apex.Row] < 2) return name + ": the Apex node's depth needs another choice so the Apex stays optional.";
        return null;
    }
}
