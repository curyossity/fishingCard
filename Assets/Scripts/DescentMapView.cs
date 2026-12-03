using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Navigate phase's map (mockup presentation until the final art is decided): the current biome's Branching Descent drawn
/// top (start) to bottom (end) in a scrollable column, with path lines, one marker per node labelled with its guarantee, the
/// visited path and current position, and the reachable nodes highlighted. Selecting a reachable node (click, or moving the
/// keyboard or gamepad focus onto it) marks it with a halo and a bright path from the current position and shows what it
/// promises; Descend sends the choice to the controller with the map revision it was drawn from. It renders the controller's
/// DescentMapRuntime and never decides guarantees, reachability or creatures.
/// </summary>
public sealed class DescentMapView : MonoBehaviour
{
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private RectTransform content;
    [Tooltip("Inactive node template: a Button with a 'Marker' Image, a 'Ring' Image and a 'Label' TMP_Text.")]
    [SerializeField] private Button nodeTemplate;
    [Tooltip("Inactive path line template: a thin Image stretched and rotated between two nodes.")]
    [SerializeField] private Image edgeTemplate;
    [SerializeField] private TMP_Text title, depth, notice, detailTitle, detailBody, haul;
    [SerializeField] private Button descend;
    [SerializeField] private TMP_Text descendLabel;
    [SerializeField] private BlackMarketTracker contractTracker;
    [Tooltip("Reference pixels between depths; the viewport shows about 3–4 depths.")]
    [SerializeField] private float rowSpacing = 250;
    [SerializeField] private float topMargin = 150, bottomMargin = 170;

    private static readonly Color Dim = new Color(1, 1, 1, .28f), Passed = new Color(1, 1, 1, .45f);
    private static readonly Color PathGold = new Color32(238, 196, 102, 255), PathDim = new Color32(120, 150, 160, 90), PathWalked = new Color32(214, 170, 90, 200);
    private static readonly Color PathOption = new Color32(238, 196, 102, 110);

    private readonly List<Button> nodeButtons = new List<Button>();
    private readonly List<(Image line, int from, int to)> edges = new List<(Image, int, int)>();
    private DescentMapRuntime shownMap;
    private long shownRevision = -1;
    private int selected = -1;
    private FishingRunController controller;

    /// <summary>Whether Present would show the map for this state; lets the phase transition act before the switch.</summary>
    public bool WouldShow(FishingRunController owner) => owner != null && owner.UsesDescentMap && owner.RunActive
        && !owner.LandingFeedbackPending && !owner.LandingOutcomePending && !owner.RigAcquisitionFeedbackVisible
        && (owner.AwaitingRouteChoice || owner.DescentMap == null && owner.SlotFailure != null);

    /// <summary>Shows the map while the run waits for a route choice; rebuilds nodes only when a new map is generated.</summary>
    public void Present(FishingRunController owner)
    {
        bool active = WouldShow(owner);
        gameObject.SetActive(active);
        if (!active) { shownRevision = -1; return; }
        controller = owner;
        if (contractTracker != null) contractTracker.Present(owner);
        var map = owner.DescentMap;
        title.text = (owner.CurrentBiome != null ? owner.CurrentBiome.DisplayName.ToUpperInvariant() : "DESCENT") + "  ·  NAVIGATE";
        haul.text = "HAUL " + owner.Rig.HaulValue;
        notice.text = owner.SlotFailure ?? owner.DescentNotice ?? "";
        if (map == null) { depth.text = ""; detailTitle.text = ""; detailBody.text = ""; descend.gameObject.SetActive(false); return; }
        if (map != shownMap) Build(map);
        int at = map.Current != null ? map.Current.Row + 1 : 0;
        depth.text = "DEPTH " + at + " / " + map.RowCount;
        if (map.Revision != shownRevision)
        {
            shownRevision = map.Revision;
            var reachable = map.Reachable();
            selected = reachable.Count > 0 ? reachable[0].Index : -1;
            Refresh(map);
            ScrollTo(reachable.Count > 0 ? reachable[0].Row : map.RowCount - 1, map.RowCount);
            if (selected >= 0 && nodeButtons[selected].IsInteractable()) nodeButtons[selected].Select();
        }
        ShowDetail(map);
    }

    /// <summary>Creates one marker per node and one line per link for a newly generated map.</summary>
    private void Build(DescentMapRuntime map)
    {
        foreach (var button in nodeButtons) if (button != null) Destroy(button.gameObject);
        foreach (var edge in edges) if (edge.line != null) Destroy(edge.line.gameObject);
        nodeButtons.Clear(); edges.Clear();
        shownMap = map; shownRevision = -1;
        float width = content.rect.width;
        content.sizeDelta = new Vector2(content.sizeDelta.x, topMargin + (map.RowCount - 1) * rowSpacing + bottomMargin);
        foreach (var node in map.Nodes)
            foreach (int next in node.Next)
            {
                var line = Instantiate(edgeTemplate, content); line.gameObject.SetActive(true); line.name = "Path " + node.Id + "-" + map.Nodes[next].Id;
                Stretch(line.rectTransform, Position(node, width), Position(map.Nodes[next], width));
                edges.Add((line, node.Index, next));
            }
        foreach (var node in map.Nodes)
        {
            var button = Instantiate(nodeTemplate, content); button.gameObject.SetActive(true); button.name = "Node " + node.Id;
            var rect = (RectTransform)button.transform; rect.anchoredPosition = Position(node, width);
            button.transform.Find("Marker").GetComponent<Image>().color = KindColor(node.Guarantee.Kind);
            button.transform.Find("Label").GetComponent<TMP_Text>().text = node.Guarantee.Label.ToUpperInvariant();
            int index = node.Index;
            button.onClick.RemoveAllListeners(); button.onClick.AddListener(() => Select(index));
            nodeButtons.Add(button);
        }
        descend.onClick.RemoveAllListeners(); descend.onClick.AddListener(Descend);
    }

    /// <summary>Marks visited, current, reachable and closed-off nodes and paths for the map's current revision.</summary>
    private void Refresh(DescentMapRuntime map)
    {
        var reachable = new HashSet<int>(); foreach (var node in map.Reachable()) reachable.Add(node.Index);
        int currentRow = map.Current?.Row ?? -1;
        foreach (var node in map.Nodes)
        {
            var button = nodeButtons[node.Index];
            bool open = reachable.Contains(node.Index), current = node.Index == map.CurrentIndex;
            button.interactable = open;
            var group = button.GetComponent<CanvasGroup>();
            group.alpha = open || current ? 1 : node.Visited ? .8f : node.Row <= currentRow ? Passed.a : node.Row <= currentRow + 4 ? .7f : Dim.a + .2f;
            var ring = button.transform.Find("Ring").GetComponent<Image>();
            ring.enabled = open || current;
            ring.color = current ? Color.white : PathGold;
        }
        ShowSelection(map);
    }

    /// <summary>The selected node's halo, and the path to it bright gold; paths to the other reachable nodes stay faint gold.</summary>
    private void ShowSelection(DescentMapRuntime map)
    {
        var reachable = new HashSet<int>(); foreach (var node in map.Reachable()) reachable.Add(node.Index);
        for (int i = 0; i < nodeButtons.Count; i++)
        {
            var halo = nodeButtons[i].transform.Find("Selection");
            if (halo != null) halo.GetComponent<Image>().enabled = i == selected && reachable.Contains(i);
        }
        foreach (var (line, from, to) in edges)
        {
            var a = map.Nodes[from]; var b = map.Nodes[to];
            bool leaving = from == map.CurrentIndex && reachable.Contains(to);
            line.color = a.Visited && b.Visited ? PathWalked : leaving ? (to == selected ? PathGold : PathOption) : PathDim;
        }
    }

    /// <summary>Keyboard or gamepad focus moving onto a reachable node selects it, like a click.</summary>
    private void Update()
    {
        if (shownMap == null) return;
        var focused = UnityEngine.EventSystems.EventSystem.current != null ? UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject : null;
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

    /// <summary>Sends the selected node to the controller with the revision this view drew.</summary>
    public void Descend()
    {
        if (controller == null || shownMap == null || selected < 0) return;
        controller.TryChooseDescentNode(shownRevision, selected);
    }

    private void ShowDetail(DescentMapRuntime map)
    {
        bool valid = selected >= 0 && selected < map.Nodes.Count && nodeButtons[selected].interactable;
        descend.gameObject.SetActive(valid);
        if (!valid) { detailTitle.text = map.AtBottom ? "BIOME COMPLETE" : ""; detailBody.text = ""; return; }
        var node = map.Nodes[selected];
        detailTitle.text = node.Guarantee.Label.ToUpperInvariant();
        detailBody.text = node.Guarantee.Description + "\nDepth " + (node.Row + 1) + " of " + map.RowCount + ".";
        descendLabel.text = node.Guarantee.Kind == DescentEncounterKind.Apex ? "FACE THE APEX" : "DESCEND";
    }

    /// <summary>Scrolls so the given depth sits in the upper part of the view, keeping the next few depths visible.</summary>
    private void ScrollTo(int row, int rows)
    {
        if (scroll == null) return;
        Canvas.ForceUpdateCanvases();
        float overflow = content.rect.height - scroll.viewport.rect.height;
        if (overflow <= 0) { scroll.verticalNormalizedPosition = 1; return; }
        float y = topMargin + row * rowSpacing - scroll.viewport.rect.height * .3f;
        scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01(y / overflow);
    }

    private Vector2 Position(DescentMapRuntime.Node node, float width) => new Vector2(Mathf.Lerp(90, width - 90, node.X), -(topMargin + node.Row * rowSpacing));

    private static void Stretch(RectTransform line, Vector2 from, Vector2 to)
    {
        Vector2 delta = to - from;
        line.anchoredPosition = (from + to) / 2;
        line.sizeDelta = new Vector2(delta.magnitude, line.sizeDelta.y);
        line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
    }

    /// <summary>Mockup colour per guarantee kind.</summary>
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
