using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows which Navigate node is chosen: brass corner brackets snap onto the chosen stone (with a small overshoot) and then breathe
/// slowly in and out, a warm lamp glow (additive) lights the water behind it, the stone bobs gently as if floating, and light
/// drifts along the lit link from the current position toward it. Everything runs on the unscaled clock; under reduced motion
/// the brackets and glow stand still at rest, the stone stays put and the link is lit without drifting. It owns the chosen
/// stone's offset and restores it when the choice moves, the marker hides, or it is disabled. Presentation only: the map view
/// decides which node is chosen.
/// </summary>
public sealed class DescentNodeSelectionMarker : MonoBehaviour
{
    [Tooltip("The nine-sliced brass corner brackets, drawn above the chosen node.")]
    [SerializeField] private Image brackets;
    [Tooltip("The warm additive glow, drawn just behind the chosen node.")]
    [SerializeField] private Image glow;
    [Tooltip("Material for the chosen link's lit trail (Deepwater/UI Route Flow); copied, so the asset is never changed.")]
    [SerializeField] private Material routeFlow;
    [Tooltip("Bracket frame size around a node, and glow size, in map content units.")]
    [SerializeField, Min(1)] private float frameSize = 88, glowSize = 170;
    [Tooltip("How far out the brackets start before snapping in, and how far they breathe out, in content units.")]
    [SerializeField, Min(0)] private float snapDistance = 16, breathe = 3;
    [SerializeField, Min(.01f)] private float snapSeconds = .22f, breatheSeconds = 1.6f;
    [Tooltip("How high the chosen stone bobs, in content units, and how long one bob takes.")]
    [SerializeField, Min(0)] private float bobHeight = 3;
    [SerializeField, Min(.01f)] private float bobSeconds = 2.4f;
    [Tooltip("The glow's resting brightness and how much it pulses with the breathing.")]
    [SerializeField, Range(0, 1)] private float glowAlpha = .75f, glowPulse = .15f;

    private RectTransform target, stone;
    private Vector2 stoneRest;
    private Image route;
    private Material flow;
    private float shownAt;
    private static readonly int Clock = Shader.PropertyToID("_Clock"), From = Shader.PropertyToID("_From"),
        To = Shader.PropertyToID("_To"), Size = Shader.PropertyToID("_Size");

    /// <summary>The node the marker frames, or null while hidden.</summary>
    public RectTransform Target => target;
    /// <summary>The brackets' current distance outside their resting frame, in content units (0 at rest).</summary>
    public float BracketOffset { get; private set; }
    /// <summary>The chosen stone's current lift above its resting place, in content units.</summary>
    public float StoneLift => stone != null ? stone.anchoredPosition.y - stoneRest.y : 0;
    /// <summary>Whether the chosen link's light is drifting toward the node.</summary>
    public bool RouteFlowing => route != null && flow != null && route.material == flow;

    /// <summary>
    /// Frames a node (its 'Icon' child bobs), lights the link to it with drifting light, and starts the snap unless the same node
    /// is already framed. A null route leaves no link drifting (the first depth has no link to its nodes).
    /// </summary>
    public void Show(RectTransform node, RectTransform nodeStone, Image chosenRoute, Vector2 routeFrom, Vector2 routeTo)
    {
        if (node == null) { Hide(); return; }
        if (node != target)
        {
            RestoreStone();
            target = node; stone = nodeStone; stoneRest = stone != null ? stone.anchoredPosition : Vector2.zero;
            shownAt = Time.unscaledTime;
            // The glow sits just behind the chosen node and the brackets just in front of it, among the map's other nodes.
            var layer = node.parent;
            // Each is first moved to the end, so inserting it at the node's place cannot land it on the wrong side of the node.
            if (glow != null && glow.transform.parent == layer) { glow.transform.SetAsLastSibling(); glow.transform.SetSiblingIndex(node.GetSiblingIndex()); }
            if (brackets != null && brackets.transform.parent == layer) { brackets.transform.SetAsLastSibling(); brackets.transform.SetSiblingIndex(node.GetSiblingIndex() + 1); }
        }
        SetRoute(chosenRoute, routeFrom, routeTo);
        SetVisible(true);
        Evaluate(Time.unscaledTime - shownAt);
    }

    /// <summary>Hides the marker and restores the stone and the link it owned.</summary>
    public void Hide()
    {
        RestoreStone(); SetRoute(null, default, default);
        target = null; BracketOffset = 0;
        SetVisible(false);
    }

    /// <summary>
    /// Poses the marker for a time since the node was chosen: the brackets snap in with an overshoot and then breathe, the glow
    /// grows in and pulses, the stone bobs, and the link's light drifts. Under reduced motion everything rests.
    /// </summary>
    public void Evaluate(float elapsed)
    {
        if (target == null) return;
        bool still = LandingScoreRush.ReducedMotionPreferred;
        float snap = still ? 1 : Mathf.Clamp01(elapsed / snapSeconds);
        float breath = still || snap < 1 ? 0 : .5f - .5f * Mathf.Cos((elapsed - snapSeconds) * 2 * Mathf.PI / breatheSeconds);
        BracketOffset = (1 - EaseOutBack(snap)) * snapDistance + breath * breathe;
        Vector2 centre = target.anchoredPosition;
        if (brackets != null)
        {
            var rect = brackets.rectTransform;
            rect.anchoredPosition = centre; rect.sizeDelta = Vector2.one * (frameSize + 2 * BracketOffset);
            brackets.canvasRenderer.SetAlpha(still ? 1 : Mathf.Clamp01(elapsed / (snapSeconds * .4f)));
        }
        if (glow != null)
        {
            var rect = glow.rectTransform;
            float grow = still ? 1 : Mathf.Lerp(.6f, 1, 1 - (1 - snap) * (1 - snap));
            rect.anchoredPosition = centre; rect.sizeDelta = Vector2.one * glowSize * grow;
            glow.canvasRenderer.SetAlpha(glowAlpha + glowPulse * (breath * 2 - 1) * (still ? 0 : 1));
        }
        if (stone != null)
            stone.anchoredPosition = stoneRest + Vector2.up * (still ? 0 : bobHeight * Mathf.Sin(elapsed * 2 * Mathf.PI / bobSeconds));
        if (RouteFlowing) flow.SetFloat(Clock, Time.unscaledTime);
    }

    /// <summary>Advances the marker on the unscaled clock.</summary>
    private void Update() { if (target != null) Evaluate(Time.unscaledTime - shownAt); }

    /// <summary>Hidden until a node is chosen.</summary>
    private void Awake() { if (target == null) SetVisible(false); }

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

    /// <summary>Shows or hides both parts of the marker.</summary>
    private void SetVisible(bool visible)
    {
        if (brackets != null) brackets.enabled = visible;
        if (glow != null) glow.enabled = visible;
    }

    /// <summary>Ease-out with a small overshoot past the target, then settling on it.</summary>
    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1;
        return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2);
    }
}
