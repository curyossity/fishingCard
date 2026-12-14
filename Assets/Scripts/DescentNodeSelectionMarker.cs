using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows which Navigate node is chosen: a warm lamp glow (additive) grows in behind the chosen stone and then pulses slowly, the
/// stone bobs gently as if floating, and light drifts along the lit link from the current position toward it. Everything runs on
/// the unscaled clock; under reduced motion the glow stands still at rest, the stone stays put and the link is lit without
/// drifting. It owns the chosen stone's offset and restores it when the choice moves, the marker hides, or it is disabled.
/// Presentation only: the map view decides which node is chosen.
/// </summary>
public sealed class DescentNodeSelectionMarker : MonoBehaviour
{
    [Tooltip("The warm additive glow, drawn just behind the chosen node.")]
    [SerializeField] private Image glow;
    [Tooltip("Material for the chosen link's lit trail (Deepwater/UI Route Flow); copied, so the asset is never changed.")]
    [SerializeField] private Material routeFlow;
    [Tooltip("The glow's size around a node, in map content units.")]
    [SerializeField, Min(1)] private float glowSize = 170;
    [Tooltip("How long the glow takes to grow in, and how long one slow pulse takes.")]
    [SerializeField, Min(.01f)] private float growSeconds = .22f, pulseSeconds = 1.6f;
    [Tooltip("How high the chosen stone bobs, in content units, and how long one bob takes.")]
    [SerializeField, Min(0)] private float bobHeight = 3;
    [SerializeField, Min(.01f)] private float bobSeconds = 2.4f;
    [Tooltip("The glow's resting brightness and how much it pulses.")]
    [SerializeField, Range(0, 1)] private float glowAlpha = .75f, glowPulse = .15f;

    private RectTransform target, stone;
    private Vector2 stoneRest;
    private Image route;
    private Material flow;
    private float shownAt;
    private static readonly int Clock = Shader.PropertyToID("_Clock"), From = Shader.PropertyToID("_From"),
        To = Shader.PropertyToID("_To"), Size = Shader.PropertyToID("_Size");

    /// <summary>The node the marker lights, or null while hidden.</summary>
    public RectTransform Target => target;
    /// <summary>The glow's current size as a share of its resting size (1 once grown in).</summary>
    public float GlowGrowth { get; private set; }
    /// <summary>The chosen stone's current lift above its resting place, in content units.</summary>
    public float StoneLift => stone != null ? stone.anchoredPosition.y - stoneRest.y : 0;
    /// <summary>Whether the chosen link's light is drifting toward the node.</summary>
    public bool RouteFlowing => route != null && flow != null && route.material == flow;

    /// <summary>
    /// Lights a node (its 'Icon' child bobs) and the link to it with drifting light, and starts the glow growing in unless the
    /// same node is already lit. A null route leaves no link drifting (the first depth has no link to its nodes).
    /// </summary>
    public void Show(RectTransform node, RectTransform nodeStone, Image chosenRoute, Vector2 routeFrom, Vector2 routeTo)
    {
        if (node == null) { Hide(); return; }
        if (node != target)
        {
            RestoreStone();
            target = node; stone = nodeStone; stoneRest = stone != null ? stone.anchoredPosition : Vector2.zero;
            shownAt = Time.unscaledTime;
            // The glow sits just behind the chosen node among the map's other nodes. It is first moved to the end, so inserting
            // it at the node's place cannot land it on the wrong side of the node.
            if (glow != null && glow.transform.parent == node.parent) { glow.transform.SetAsLastSibling(); glow.transform.SetSiblingIndex(node.GetSiblingIndex()); }
        }
        SetRoute(chosenRoute, routeFrom, routeTo);
        if (glow != null) glow.enabled = true;
        Evaluate(Time.unscaledTime - shownAt);
    }

    /// <summary>Hides the marker and restores the stone and the link it owned.</summary>
    public void Hide()
    {
        RestoreStone(); SetRoute(null, default, default);
        target = null; GlowGrowth = 0;
        if (glow != null) glow.enabled = false;
    }

    /// <summary>
    /// Poses the marker for a time since the node was chosen: the glow grows in and then pulses, the stone bobs, and the link's
    /// light drifts. Under reduced motion everything rests.
    /// </summary>
    public void Evaluate(float elapsed)
    {
        if (target == null) return;
        bool still = LandingScoreRush.ReducedMotionPreferred;
        float grow = still ? 1 : Mathf.Clamp01(elapsed / growSeconds);
        float pulse = still || grow < 1 ? 0 : -Mathf.Cos((elapsed - growSeconds) * 2 * Mathf.PI / pulseSeconds);
        GlowGrowth = Mathf.Lerp(.6f, 1, 1 - (1 - grow) * (1 - grow));
        if (glow != null)
        {
            var rect = glow.rectTransform;
            rect.anchoredPosition = target.anchoredPosition; rect.sizeDelta = Vector2.one * glowSize * GlowGrowth;
            glow.canvasRenderer.SetAlpha(glowAlpha + glowPulse * pulse);
        }
        if (stone != null)
            stone.anchoredPosition = stoneRest + Vector2.up * (still ? 0 : bobHeight * Mathf.Sin(elapsed * 2 * Mathf.PI / bobSeconds));
        if (RouteFlowing) flow.SetFloat(Clock, Time.unscaledTime);
    }

    /// <summary>Advances the marker on the unscaled clock.</summary>
    private void Update() { if (target != null) Evaluate(Time.unscaledTime - shownAt); }

    /// <summary>Hidden until a node is chosen.</summary>
    private void Awake() { if (target == null && glow != null) glow.enabled = false; }

    /// <summary>Restores the stone and link it owns when the phase closes.</summary>
    private void OnDisable() => Hide();

    /// <summary>Releases the runtime copy of the flow material.</summary>
    private void OnDestroy()
    {
        if (flow == null) return;
        if (Application.isPlaying) Destroy(flow); else DestroyImmediate(flow);
    }

    /// <summary>Gives the chosen link the drifting light (not under reduced motion) and returns any previous link to plain.</summary>
    private void SetRoute(Image chosenRoute, Vector2 from, Vector2 to)
    {
        if (route != null && route != chosenRoute) route.material = null;
        route = chosenRoute;
        if (route == null || routeFlow == null || LandingScoreRush.ReducedMotionPreferred) { if (route != null) route.material = null; return; }
        if (flow == null) flow = new Material(routeFlow) { name = routeFlow.name + " (chosen link)" };
        var size = route.rectTransform.rect.size;
        flow.SetVector(Size, size); flow.SetVector(From, from); flow.SetVector(To, to); flow.SetFloat(Clock, Time.unscaledTime);
        route.material = flow;
    }

    /// <summary>Returns the bobbing stone to its resting place.</summary>
    private void RestoreStone()
    {
        if (stone != null) stone.anchoredPosition = stoneRest;
        stone = null;
    }
}
