using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The painted art of one handcrafted Branching Descent layout: the biome painting, the quiet layer of its fixed routes (bubble
/// trails), where each node's encounter icon sits, and each link's own lit trail as a separate highlight layer. Geometry is in map content
/// units (top-left origin, y down) of a fixed content size, so the background, routes and icons scroll and scale together.
/// Presentation data only: the template's graph still decides which nodes connect and which are reachable.
/// </summary>
[CreateAssetMenu(menuName = "Fishing Cards/Descent Map Art")]
public sealed class DescentMapArt : ScriptableObject
{
    /// <summary>Where one node's encounter icon is centred, in content units.</summary>
    [Serializable]
    public sealed class NodeSpot
    {
        [SerializeField] private string id;
        [SerializeField] private Vector2 center;

        public string Id => id;
        public Vector2 Center => center;

        /// <summary>Serialization constructor.</summary>
        public NodeSpot() { }

        /// <summary>Authoring constructor used by the editor setup.</summary>
        public NodeSpot(string id, Vector2 center) { this.id = id; this.center = center; }
    }

    /// <summary>One link's lit bubble trail, drawn over the same bubbles in the quiet route layer when the link lights.</summary>
    [Serializable]
    public sealed class Route
    {
        [SerializeField] private string from;
        [SerializeField] private string to;
        [SerializeField] private Sprite sprite;
        [SerializeField] private Rect rect;

        public string From => from;
        public string To => to;
        public Sprite Sprite => sprite;
        /// <summary>The sprite's placement in content units (top-left origin, y down).</summary>
        public Rect Rect => rect;

        /// <summary>Serialization constructor.</summary>
        public Route() { }

        /// <summary>Authoring constructor used by the editor setup.</summary>
        public Route(string from, string to, Sprite sprite, Rect rect) { this.from = from; this.to = to; this.sprite = sprite; this.rect = rect; }
    }

    [SerializeField] private Sprite background;
    [SerializeField] private Sprite connections;
    [SerializeField] private Vector2 contentSize = new Vector2(800, 3070);
    [SerializeField] private NodeSpot[] nodes = Array.Empty<NodeSpot>();
    [SerializeField] private Route[] routes = Array.Empty<Route>();

    public Sprite Background => background;
    public Sprite Connections => connections;
    public Vector2 ContentSize => contentSize;
    public IReadOnlyList<NodeSpot> Nodes => nodes ?? Array.Empty<NodeSpot>();
    public IReadOnlyList<Route> Routes => routes ?? Array.Empty<Route>();

    /// <summary>Editor authoring: replaces the art.</summary>
    public void Author(Sprite backgroundLayer, Sprite routeLayer, Vector2 size, NodeSpot[] spots, Route[] links)
    {
        background = backgroundLayer; connections = routeLayer; contentSize = size;
        nodes = spots ?? Array.Empty<NodeSpot>(); routes = links ?? Array.Empty<Route>();
    }

    /// <summary>The content-space centre of a node's icon.</summary>
    public bool TryGetCenter(string id, out Vector2 center)
    {
        foreach (var spot in Nodes)
            if (spot != null && spot.Id == id) { center = spot.Center; return true; }
        center = default; return false;
    }

    /// <summary>The highlight layer of the link from one node to the next, or null.</summary>
    public Route FindRoute(string from, string to)
    {
        foreach (var route in Routes)
            if (route != null && route.From == from && route.To == to) return route;
        return null;
    }

    /// <summary>
    /// Checks the art against a layout: both layers present, one icon spot per node inside the content, and exactly one highlight
    /// layer per link (none for links the layout lacks). Returns null when they match, otherwise the first problem found.
    /// </summary>
    public string Validate(DescentMapTemplate template)
    {
        if (template == null) return name + ": no layout to check against.";
        if (background == null || connections == null) return name + ": the background or route layer is missing.";
        var bounds = new Rect(Vector2.zero, contentSize);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in template.Nodes)
        {
            ids.Add(node.Id);
            if (!TryGetCenter(node.Id, out var center)) return name + ": node " + node.Id + " has no icon position.";
            if (!bounds.Contains(center)) return name + ": node " + node.Id + " sits outside the map.";
        }
        if (Nodes.Count != ids.Count) return name + ": icon positions do not match the layout's nodes.";
        int links = 0;
        foreach (var node in template.Nodes)
            foreach (string next in node.Next)
            {
                links++;
                var route = FindRoute(node.Id, next);
                if (route == null || route.Sprite == null) return name + ": link " + node.Id + "-" + next + " has no highlight layer.";
            }
        if (Routes.Count != links) return name + ": highlight layers do not match the layout's links.";
        return null;
    }
}
