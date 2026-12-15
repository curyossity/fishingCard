using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The Navigate phase: the current biome's Branching Descent painted inside the Tackle machine, beside the rig cabinet. The
/// template's painted map (DescentMapArt) fills the machine's window as one scrolling content: the biome painting, its quiet
/// layer of every route drawn as a trail of pale bubbles, a layer of lit links (each link's own trail with yellowish rims), and a
/// layer of encounter icons at their authored positions. The visited path's links (dimmed) and the link to the selected node
/// light; the whole route layer never lights. The chosen node is lit by DescentNodeSelectionMarker (a warm glow, a gentle bob and
/// light drifting along its link) while the other open choices dim. A node's name shows only while the pointer is over it, on a parchment scroll that
/// unrolls beside the icon (DescentNodeNameScroll); the console's detail names the selected node for keyboard and gamepad. Selecting a reachable node (click, or moving keyboard or gamepad focus onto it) shows what it promises;
/// Descend (or Space) sends the choice to the controller with the map revision it was drawn from. It renders the controller's
/// DescentMapRuntime and never decides guarantees, reachability or creatures.
/// </summary>
public sealed class DescentMapView : MonoBehaviour
{
    [Header("Map")]
    [SerializeField] private ScrollRect scroll;
    [Tooltip("The scrolling map content (top-left pivot); sized to the painted map and scaled to the window's width.")]
    [SerializeField] private RectTransform content;
    [SerializeField] private Image mapBackground, mapConnections;
    [Tooltip("Runtime layers above the route layer: lit links, then encounter icons.")]
    [SerializeField] private RectTransform routeLayer, nodeLayer;
    [Tooltip("Inactive highlight template: an Image given one link's lit bubble trail.")]
    [SerializeField] private Image routeTemplate;
    [Tooltip("Inactive node template: a Button with 'Selection', 'Ring', 'Marker' and 'Icon' Images and a DescentNodeNameScroll.")]
    [SerializeField] private Button nodeTemplate;
    [Tooltip("Painted encounter runes, by node label (DescentGuarantee.Label), each fitted to every stone. A node whose label has none keeps its coloured marker.")]
    [SerializeField] private NodeIcon[] nodeIcons = Array.Empty<NodeIcon>();
    [Tooltip("The carved stones a rune is laid on; the nodes of a map cycle through them in reading order.")]
    [SerializeField] private Sprite[] nodeStones = Array.Empty<Sprite>();
    [Tooltip("Lights the chosen node: glow, bob and the drifting light along its link.")]
    [SerializeField] private DescentNodeSelectionMarker selectionMarker;
    [Header("Machine")]
    [SerializeField] private TMP_Text title, haul, notice, routesOpen, detail;
    [SerializeField] private Button descend;
    [SerializeField] private TMP_Text descendLabel;
    [SerializeField] private InputAction descendInput = new InputAction("Descend", InputActionType.Button, "<Keyboard>/space");
    [Header("Rig")]
    [SerializeField] private ScrollRect rigScroll;
    [SerializeField] private RectTransform rigContent;
    [SerializeField] private TackleRigCardView rigCardPrefab;
    [SerializeField] private TMP_Text emptyRig;
    [SerializeField] private BlackMarketTracker contractTracker;
    [Tooltip("Where in the window (0 top .. 1 bottom) the nodes to choose from are scrolled to.")]
    [SerializeField, Range(0, 1)] private float focusHeight = .62f;

    /// <summary>One painted encounter rune, the node label (a creature tag, a rarity or an encounter kind) that shows it, and
    /// where it sits on each stone (Fits[i] belongs to nodeStones[i]).</summary>
    [Serializable]
    public struct NodeIcon
    {
        public string Label;
        public Sprite Icon;
        public RuneFit[] Fits;
    }

    /// <summary>A rune's placement on one stone so the whole rune lies on the stone's flat face: its scale about the node's centre
    /// and its offset as a fraction of the node's size (y up).</summary>
    [Serializable]
    public struct RuneFit
    {
        public float Scale;
        public Vector2 Offset;
    }

    /// <summary>Content-unit size of a painted icon, and how much a selected one grows (the selection marker also lights it).</summary>
    public const float IconSize = 64, SelectedIconScale = 1.15f;
    /// <summary>The tint of the open choices that are not chosen, so the chosen stone stands out among them.</summary>
    public static readonly Color DimmedChoice = new Color(.62f, .62f, .62f, 1);

    /// <summary>Ring and halo colours, and the lit-link tints: a lit trail's rims are painted yellow, so the link to the selected node
    /// shows it as painted and a travelled link is dimmed and partly transparent, so the choice ahead stays the brightest.</summary>
    private static readonly Color Cream = new Color32(233, 220, 177, 255), Gold = new Color32(238, 196, 102, 255);
    private static readonly Color Selected = Color.white, Travelled = new Color32(205, 190, 165, 165);

    private readonly List<Button> nodeButtons = new List<Button>();
    private readonly Dictionary<(int from, int to), Image> routes = new Dictionary<(int, int), Image>();
    private readonly List<TackleRigCardView> rigCards = new List<TackleRigCardView>();
    private readonly List<CardInstance> rigOrder = new List<CardInstance>();
    private DescentMapRuntime shownMap;
    private long shownRevision = -1;
    private int selected = -1;
    private FishingRunController controller;

    /// <summary>Whether Present would show the map for this state; lets the phase transition act before the switch.</summary>
    public bool WouldShow(FishingRunController owner) => owner != null && owner.UsesDescentMap && owner.RunActive
        && !owner.LandingFeedbackPending && !owner.LandingOutcomePending && !owner.RigAcquisitionFeedbackVisible
        && (owner.AwaitingRouteChoice || owner.DescentMap == null && owner.ExpeditionFailure != null);

    private void Awake() { descendInput.performed += OnDescendInput; }
    /// <summary>Enables only this phase's keyboard action.</summary>
    private void OnEnable() { descendInput.Enable(); }
    /// <summary>Releases input on phase exit.</summary>
    private void OnDisable() { descendInput.Disable(); }
    /// <summary>Releases the action owned by this view.</summary>
    private void OnDestroy() { descendInput.performed -= OnDescendInput; descendInput.Dispose(); }

    /// <summary>Shows the map while the run waits for a route choice; rebuilds the icons only when a new map is generated.</summary>
    public void Present(FishingRunController owner)
    {
        bool active = WouldShow(owner);
        gameObject.SetActive(active);
        if (!active) { shownRevision = -1; return; }
        controller = owner;
        if (contractTracker != null) contractTracker.Present(owner);
        title.text = (owner.CurrentBiome != null ? owner.CurrentBiome.DisplayName.ToUpperInvariant() : "DESCENT") + " / NAVIGATE";
        RefreshRig(owner.Rig.Members);
        haul.text = "HAUL " + owner.Rig.HaulValue;
        string message = owner.ExpeditionFailure ?? owner.DescentNotice;
        notice.text = string.IsNullOrEmpty(message) ? "CHOOSE A ROUTE, THEN DESCEND" : message;
        var map = owner.DescentMap;
        if (map == null || map.Art == null)
        {
            routesOpen.text = ""; detail.text = map == null ? "" : "This map has no painted art."; descend.interactable = false;
            return;
        }
        if (map != shownMap) Build(map);
        if (map.Revision != shownRevision)
        {
            shownRevision = map.Revision;
            var reachable = map.Reachable();
            selected = reachable.Count > 0 ? reachable[0].Index : -1;
            Refresh(map);
            ScrollTo(map, reachable.Count > 0 ? reachable[0] : map.Current);
            if (selected >= 0 && nodeButtons[selected].IsInteractable()) nodeButtons[selected].Select();
        }
        ShowDetail(map);
    }

    /// <summary>Lays a newly generated map's painting, highlight layers and icons into the window's content.</summary>
    private void Build(DescentMapRuntime map)
    {
        if (selectionMarker != null) selectionMarker.Hide();
        foreach (var button in nodeButtons) if (button != null) Destroy(button.gameObject);
        foreach (var route in routes.Values) if (route != null) Destroy(route.gameObject);
        nodeButtons.Clear(); routes.Clear();
        shownMap = map; shownRevision = -1;
        var art = map.Art;
        // The content keeps the painted map's own size and aspect; one uniform scale fits it to the window's width.
        content.sizeDelta = art.ContentSize;
        float fit = scroll.viewport.rect.width / art.ContentSize.x;
        content.localScale = new Vector3(fit, fit, 1);
        mapBackground.sprite = art.Background; mapConnections.sprite = art.Connections;
        var index = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var node in map.Nodes) index[node.Id] = node.Index;
        foreach (var node in map.Nodes)
            foreach (int next in node.Next)
            {
                var source = art.FindRoute(node.Id, map.Nodes[next].Id);
                if (source == null) continue;
                var line = Instantiate(routeTemplate, routeLayer); line.name = "Route " + node.Id + "-" + map.Nodes[next].Id;
                line.sprite = source.Sprite; Place(line.rectTransform, source.Rect);
                line.gameObject.SetActive(false);
                routes[(node.Index, next)] = line;
            }
        var stones = StoneOrder(map, nodeStones != null ? nodeStones.Length : 0);
        foreach (var node in map.Nodes)
        {
            var button = Instantiate(nodeTemplate, nodeLayer); button.gameObject.SetActive(true); button.name = "Node " + node.Id;
            art.TryGetCenter(node.Id, out var center);
            ((RectTransform)button.transform).anchoredPosition = new Vector2(center.x, -center.y);
            var marker = button.transform.Find("Marker").GetComponent<Image>();
            marker.color = KindColor(node.Guarantee.Kind);
            var painted = nodeStones != null && nodeStones.Length > 0 ? IconFor(node.Guarantee) : null;
            var icon = button.transform.Find("Icon").GetComponent<Image>();
            var rune = icon.transform.Find("Rune").GetComponent<Image>();
            icon.enabled = rune.enabled = painted != null; marker.enabled = painted == null;
            if (painted != null)
            {
                // The painted stone with its rune replaces the dot and its circles: no reachable ring or selection halo; a
                // selected stone grows, carrying its rune.
                button.targetGraphic = icon;
                Centre(icon.rectTransform, IconSize);
                int stone = stones[node.Index];
                icon.sprite = nodeStones[stone]; rune.sprite = painted;
                var place = FitFor(node.Guarantee, stone);
                Centre(rune.rectTransform, IconSize);
                rune.rectTransform.anchoredPosition = place.Offset * IconSize; rune.rectTransform.localScale = new Vector3(place.Scale, place.Scale, 1);
            }
            button.GetComponent<DescentNodeNameScroll>().SetName(node.Guarantee.Label.ToUpperInvariant());
            int nodeIndex = node.Index;
            button.onClick.RemoveAllListeners(); button.onClick.AddListener(() => Select(nodeIndex));
            nodeButtons.Add(button);
        }
        descend.onClick.RemoveAllListeners(); descend.onClick.AddListener(Descend);
    }

    /// <summary>Marks visited, current, reachable and passed-by icons for the map's current revision.</summary>
    private void Refresh(DescentMapRuntime map)
    {
        var reachable = Reachable(map);
        int currentRow = map.Current?.Row ?? -1;
        foreach (var node in map.Nodes)
        {
            var button = nodeButtons[node.Index];
            bool open = reachable.Contains(node.Index), current = node.Index == map.CurrentIndex;
            button.interactable = open;
            button.GetComponent<CanvasGroup>().alpha = open || current ? 1 : node.Visited ? .85f : node.Row <= currentRow ? .35f : .7f;
            var ring = button.transform.Find("Ring").GetComponent<Image>();
            ring.enabled = (open || current) && !HasIcon(node.Index);
            ring.color = current ? Cream : Gold;
        }
        routesOpen.text = map.AtBottom ? "BIOME COMPLETE" : reachable.Count + (reachable.Count == 1 ? " ROUTE OPEN" : " ROUTES OPEN");
        ShowSelection(map);
    }

    /// <summary>
    /// The chosen node and the lit links: the selection marker lights the chosen stone (a node without a painted icon keeps its
    /// halo) and the other open choices dim; every link already travelled lights dimmed, and the one link from the current
    /// position to the chosen node lights with light drifting toward it. Every other link stays the quiet route layer.
    /// </summary>
    private void ShowSelection(DescentMapRuntime map)
    {
        var reachable = Reachable(map);
        bool any = reachable.Contains(selected);
        for (int i = 0; i < nodeButtons.Count; i++)
        {
            bool chosen = i == selected && any, icon = HasIcon(i);
            nodeButtons[i].transform.Find("Selection").GetComponent<Image>().enabled = chosen && !icon;
            var face = nodeButtons[i].transform.Find("Icon");
            face.localScale = Vector3.one * (chosen && icon ? SelectedIconScale : 1);
            var tint = any && !chosen && reachable.Contains(i) ? DimmedChoice : Color.white;
            face.GetComponent<Image>().color = tint; face.Find("Rune").GetComponent<Image>().color = tint;
        }
        Image chosenRoute = null;
        foreach (var entry in routes)
        {
            var a = map.Nodes[entry.Key.from]; var b = map.Nodes[entry.Key.to];
            bool travelled = a.Visited && b.Visited, chosen = entry.Key.from == map.CurrentIndex && entry.Key.to == selected && any;
            entry.Value.gameObject.SetActive(travelled || chosen);
            entry.Value.color = chosen ? Selected : Travelled;
            if (chosen) chosenRoute = entry.Value;
        }
        if (selectionMarker == null) return;
        if (!any || !HasIcon(selected)) { selectionMarker.Hide(); return; }
        Vector2 from = default, to = default;
        if (chosenRoute != null)
        {
            var source = map.Art.FindRoute(map.Current.Id, map.Nodes[selected].Id);
            from = RouteUnits(map, map.Current.Id, source.Rect); to = RouteUnits(map, map.Nodes[selected].Id, source.Rect);
        }
        selectionMarker.Show((RectTransform)nodeButtons[selected].transform, (RectTransform)nodeButtons[selected].transform.Find("Icon"), chosenRoute, from, to);
    }

    /// <summary>A node's centre in a link sprite's own units (origin at the sprite's bottom-left, y up).</summary>
    private static Vector2 RouteUnits(DescentMapRuntime map, string nodeId, Rect bounds)
    {
        map.Art.TryGetCenter(nodeId, out var center);
        return new Vector2(center.x - bounds.x, bounds.height - (center.y - bounds.y));
    }

    /// <summary>The marker lighting the chosen node (validation and tests).</summary>
    public DescentNodeSelectionMarker SelectionMarker => selectionMarker;

    /// <summary>Keyboard or gamepad focus moving onto a reachable node selects it, like a click.</summary>
    private void Update()
    {
        if (shownMap == null) return;
        var focused = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (focused == null) return;
        for (int i = 0; i < nodeButtons.Count; i++)
            if (nodeButtons[i] != null && nodeButtons[i].gameObject == focused && i != selected) { Select(i); return; }
    }

    /// <summary>Selects a reachable node to inspect; Descend confirms it.</summary>
    public void Select(int index)
    {
        if (shownMap == null || index < 0 || index >= nodeButtons.Count || !nodeButtons[index].interactable) return;
        selected = index; ShowSelection(shownMap); ShowDetail(shownMap);
    }

    /// <summary>The node index currently selected for Descend, or -1.</summary>
    public int SelectedNode => selected;

    /// <summary>The lit highlight layer of a link, or null when the link is not lit (validation and tests).</summary>
    public Image LitRoute(int from, int to) => routes.TryGetValue((from, to), out var line) && line.gameObject.activeSelf ? line : null;

    /// <summary>How many links are lit.</summary>
    public int LitRouteCount { get { int lit = 0; foreach (var line in routes.Values) if (line.gameObject.activeSelf) lit++; return lit; } }

    /// <summary>Sends the selected node to the controller with the revision this view drew.</summary>
    public void Descend()
    {
        if (controller == null || shownMap == null || selected < 0 || !descend.interactable) return;
        controller.TryChooseDescentNode(shownRevision, selected);
    }

    /// <summary>Space descends unless another menu or text input outside this phase holds the keyboard focus.</summary>
    private void OnDescendInput(InputAction.CallbackContext context)
    {
        var focused = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (focused != null && !focused.transform.IsChildOf(transform)) return;
        Descend();
    }

    /// <summary>The selected node's promise on the console readout, and Descend's availability and caption.</summary>
    private void ShowDetail(DescentMapRuntime map)
    {
        bool valid = selected >= 0 && selected < map.Nodes.Count && nodeButtons[selected].interactable;
        descend.interactable = valid;
        var feedback = descend.GetComponent<TackleButtonFeedback>(); if (feedback != null) feedback.RefreshAvailability();
        if (!valid) { detail.text = ""; descendLabel.text = "DESCEND"; return; }
        var node = map.Nodes[selected];
        detail.text = node.Guarantee.Label.ToUpperInvariant() + ": " + node.Guarantee.Description;
        descendLabel.text = node.Guarantee.Kind == DescentEncounterKind.Apex ? "FACE THE APEX" : "DESCEND";
    }

    /// <summary>Scrolls so a node sits at the focus height of the window, clamped to the map's ends.</summary>
    private void ScrollTo(DescentMapRuntime map, DescentMapRuntime.Node node)
    {
        if (node == null || !map.Art.TryGetCenter(node.Id, out var center)) return;
        Canvas.ForceUpdateCanvases();
        float scale = content.localScale.y, view = scroll.viewport.rect.height;
        float overflow = content.rect.height * scale - view;
        if (overflow <= 0) { scroll.verticalNormalizedPosition = 1; return; }
        scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01((center.y * scale - view * focusHeight) / overflow);
    }

    private static HashSet<int> Reachable(DescentMapRuntime map)
    {
        var set = new HashSet<int>(); foreach (var node in map.Reachable()) set.Add(node.Index);
        return set;
    }

    /// <summary>Places a top-left anchored layer at a content-space rectangle (top-left origin, y down).</summary>
    private static void Place(RectTransform rect, Rect bounds)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(bounds.x, -bounds.y); rect.sizeDelta = bounds.size;
    }

    /// <summary>Reuses rig-card views by instance identity and keeps longer rigs scrollable without a card cap.</summary>
    private void RefreshRig(CardInstance[] rig)
    {
        rig = rig ?? Array.Empty<CardInstance>();
        bool changed = rigOrder.Count != rig.Length;
        for (int i = 0; i < rig.Length && !changed; i++) changed |= !ReferenceEquals(rig[i], rigOrder[i]);
        var ordered = new List<TackleRigCardView>();
        var tags = RigRuntime.ReadTags(rig);
        for (int i = 0; i < rig.Length; i++)
        {
            CardInstance instance = rig[i];
            var card = rigCards.Find(view => ReferenceEquals(view.BoundInstance, instance));
            if (card == null) card = rigCards.Find(view => !ordered.Contains(view) && Array.IndexOf(rig, view.BoundInstance) < 0);
            if (card == null) card = Instantiate(rigCardPrefab, rigContent);
            ordered.Add(card);
            card.gameObject.SetActive(true);
            card.Bind(instance, false, tags[i]);
            ((RectTransform)card.transform).anchoredPosition = new Vector2(0, -20 - i * TackleRigCardView.ColumnPitch);
            card.SetColumnLink(i == 0);
            card.transform.SetSiblingIndex(i);
        }
        foreach (var card in rigCards) if (!ordered.Contains(card)) { card.gameObject.SetActive(false); ordered.Add(card); }
        rigCards.Clear(); rigCards.AddRange(ordered);
        rigContent.sizeDelta = new Vector2(315, Mathf.Max(825, 20 + rig.Length * TackleRigCardView.ColumnPitch));
        if (changed) rigScroll.verticalNormalizedPosition = 1;
        rigOrder.Clear(); rigOrder.AddRange(rig);
        emptyRig.gameObject.SetActive(rig.Length == 0);
    }

    /// <summary>The painted rune for a node's guarantee, or null while its kind still uses the coloured marker.</summary>
    public Sprite IconFor(DescentGuarantee guarantee)
    {
        if (nodeIcons == null) return null;
        foreach (var entry in nodeIcons)
            if (entry.Icon != null && string.Equals(entry.Label, guarantee.Label, StringComparison.OrdinalIgnoreCase)) return entry.Icon;
        return null;
    }

    /// <summary>
    /// Which stone each node is carved on, by node index: the nodes in reading order (depth by depth, left to right) cycle through
    /// the stones from a start fixed by the layout, so neighbours along a depth always differ and a layout always looks the same.
    /// Presentation only: no gameplay randomness is consumed.
    /// </summary>
    public static int[] StoneOrder(DescentMapRuntime map, int stoneCount)
    {
        var result = new int[map.Nodes.Count];
        if (stoneCount <= 0) return result;
        int start = 0;
        foreach (char c in map.TemplateId ?? "") start = (start * 31 + c) % stoneCount;
        var order = new List<DescentMapRuntime.Node>(map.Nodes);
        order.Sort((a, b) => a.Row != b.Row ? a.Row.CompareTo(b.Row) : a.X.CompareTo(b.X));
        for (int i = 0; i < order.Count; i++) result[order[i].Index] = (start + i) % stoneCount;
        return result;
    }

    /// <summary>Where a label's rune sits on a stone; centred at full size when no fit was authored.</summary>
    public RuneFit FitFor(DescentGuarantee guarantee, int stone)
    {
        foreach (var entry in nodeIcons)
            if (entry.Icon != null && string.Equals(entry.Label, guarantee.Label, StringComparison.OrdinalIgnoreCase))
                return entry.Fits != null && stone >= 0 && stone < entry.Fits.Length ? entry.Fits[stone] : new RuneFit { Scale = 1 };
        return new RuneFit { Scale = 1 };
    }

    /// <summary>The stone sprites nodes are carved on (validation).</summary>
    public IReadOnlyList<Sprite> NodeStones => nodeStones;

    /// <summary>The rune image laid on a node's stone (validation).</summary>
    public Image NodeRune(int index) =>
        index < 0 || index >= nodeButtons.Count ? null : nodeButtons[index].transform.Find("Icon/Rune").GetComponent<Image>();

    /// <summary>Whether a node shows a painted icon (and so has no ring or halo).</summary>
    private bool HasIcon(int index) => nodeButtons[index].transform.Find("Icon").GetComponent<Image>().enabled;

    /// <summary>The image showing a node on the map: its painted icon when it has one, otherwise its coloured marker.</summary>
    public Image NodeFace(int index)
    {
        if (index < 0 || index >= nodeButtons.Count) return null;
        var icon = nodeButtons[index].transform.Find("Icon").GetComponent<Image>();
        return icon.enabled ? icon : nodeButtons[index].transform.Find("Marker").GetComponent<Image>();
    }

    /// <summary>Centres a child on its node at a square size.</summary>
    private static void Centre(RectTransform rect, float size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(size, size);
    }

    /// <summary>Marker colour per guarantee kind, for a node whose label has no painted icon (Treasure).</summary>
    public static Color KindColor(DescentEncounterKind kind) => kind switch
    {
        DescentEncounterKind.Tag => new Color32(72, 160, 168, 255),
        DescentEncounterKind.Rarity => new Color32(150, 104, 196, 255),
        DescentEncounterKind.DuplicateSpecies => new Color32(104, 168, 92, 255),
        DescentEncounterKind.NewSpecies => new Color32(84, 132, 214, 255),
        DescentEncounterKind.HighValue => new Color32(222, 178, 72, 255),
        DescentEncounterKind.Apex => new Color32(196, 62, 52, 255),
        DescentEncounterKind.Treasure => new Color32(236, 214, 150, 255),
        _ => new Color32(150, 150, 150, 255)
    };
}
