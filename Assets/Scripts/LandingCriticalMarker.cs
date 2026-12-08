using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// The critical-hit marker: when a strike lands in the zone's hidden critical core, a fishing float plunks onto the water where
/// the fish struck, is pulled under as if by a bite, then bobs back up on a damped spring, each push sending out a pixel ripple,
/// with a CRITICAL label popping above it; then everything fades. It samples the score presentation's clock, owns only its own
/// transforms, rings and opacity, and clears on skip, interruption and phase exit. Reduced motion keeps the float resting in
/// one still ring and the label without its pop.
/// </summary>
public sealed class LandingCriticalMarker : MonoBehaviour
{
    /// <summary>Label pop and settle; the whole marker holds, then fades (seconds from the strike).</summary>
    public const float PopSeconds = .08f, SettleSeconds = .2f, FadeAt = 1.1f, FadeSeconds = .3f;
    public const float PopScale = 1.3f, StartScale = .4f;
    /// <summary>The float slams <see cref="Lift"/> reference pixels onto the water in <see cref="DropSeconds"/>, is driven up to
    /// <see cref="SinkDepth"/> under and back to the surface within <see cref="PlungeSeconds"/>, then bobs with period
    /// <see cref="BobPeriod"/>, its swing decaying with time constant
    /// <see cref="BobDecay"/>.</summary>
    public const float DropSeconds = .05f, Lift = 32, SinkDepth = 26, PlungeSeconds = .12f, BobPeriod = .5f, BobDecay = .4f;
    /// <summary>Ripples: one at the plunk and one at each of the next two pushes down, each living <see cref="RippleSeconds"/>.</summary>
    public const int RippleCount = 3;
    public const float RippleSeconds = .9f, RippleStartRadius = 10, RippleRadius = 62, ReducedRippleRadius = 34;
    private static readonly float[] RippleStrength = { 1, .6f, .35f };
    [SerializeField] private RectTransform track;
    [SerializeField] private RectTransform root;
    [SerializeField] private RectTransform floatImage;
    [SerializeField] private LandingRippleGraphic farRipples, nearRipples;
    [SerializeField] private TMP_Text label;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Vector2 floatRest;
    private readonly List<Vector2> rings = new List<Vector2>(RippleCount);

    /// <summary>Label scale at an age after the strike: grows past full size, then settles; constant under reduced motion.</summary>
    public static float Scale(float age, bool reduced)
    {
        if (reduced) return 1;
        if (age < 0) return StartScale;
        if (age < PopSeconds) return Mathf.Lerp(StartScale, PopScale, 1 - (1 - age / PopSeconds) * (1 - age / PopSeconds));
        return Mathf.Lerp(PopScale, 1, Mathf.SmoothStep(0, 1, Mathf.Clamp01((age - PopSeconds) / (SettleSeconds - PopSeconds))));
    }

    /// <summary>Marker opacity: full from the strike until it fades out.</summary>
    public static float Opacity(float age) => age < 0 ? 0 : 1 - Mathf.Clamp01((age - FadeAt) / FadeSeconds);

    /// <summary>
    /// The float's height above its resting line in reference pixels, snapped to the art's two-pixel grid: it falls onto the
    /// water, is pulled under first, then swings back up past rest and settles (a damped spring). Zero under reduced motion.
    /// </summary>
    public static float Bob(float age, bool reduced)
    {
        if (reduced) return 0;
        float height;
        if (age < 0) height = Lift;
        // It slams in accelerating (cubic, so it is still speeding up at the surface) and is driven straight under.
        else if (age < DropSeconds) { float fall = age / DropSeconds; height = Lift * (1 - fall * fall * fall); }
        else
        {
            // The plunge is a quick half swing under, carrying the slam's momentum; the bob that follows starts upward.
            float t = age - DropSeconds, swing = SinkDepth * Mathf.Exp(-t / BobDecay);
            height = t < PlungeSeconds ? -swing * Mathf.Sin(Mathf.PI * t / PlungeSeconds)
                : swing * Mathf.Sin(2 * Mathf.PI * (t - PlungeSeconds) / BobPeriod);
        }
        return Mathf.Round(height / LandingRippleGraphic.Cell) * LandingRippleGraphic.Cell;
    }

    /// <summary>When ripple <paramref name="index"/> leaves the float: the plunk, then each later push down.</summary>
    public static float RippleStart(int index) => index == 0 ? DropSeconds : DropSeconds + PlungeSeconds + (index - .5f) * BobPeriod;

    /// <summary>One ripple's horizontal radius and opacity at an age: it spreads quickly then slows, fading as it goes, and
    /// later ripples are smaller and fainter. Under reduced motion only the first stays, still and half faded.</summary>
    public static bool Ripple(float age, int index, bool reduced, out float radius, out float opacity)
    {
        radius = opacity = 0;
        if (index < 0 || index >= RippleCount || age < 0) return false;
        if (reduced)
        {
            if (index != 0) return false;
            radius = ReducedRippleRadius; opacity = .6f; return true;
        }
        float life = (age - RippleStart(index)) / RippleSeconds;
        if (life < 0 || life >= 1) return false;
        float spread = 1 - (1 - life) * (1 - life) * (1 - life);
        float strength = RippleStrength[index];
        radius = Mathf.Lerp(RippleStartRadius, RippleRadius * (.55f + .45f * strength), spread);
        opacity = strength * (1 - life);
        return true;
    }

    /// <summary>Shows the marker for a critical strike at its frozen fish position; hides it for any other strike.</summary>
    public void Render(LandingStrikeReceipt receipt, float age, bool reduced)
    {
        if (root == null || track == null) return;
        bool show = receipt?.Score != null && receipt.Score.Accuracy == LandingAccuracy.Critical && Opacity(age) > 0;
        root.gameObject.SetActive(show);
        if (!show) return;
        // The marker sits on the track's parent (so the track's mask cannot clip it) at the fish's track position.
        Rect bounds = track.rect;
        root.localPosition = track.localPosition + new Vector3(Mathf.Lerp(bounds.xMin, bounds.xMax, Mathf.Clamp01((float)receipt.FishPosition)), bounds.center.y);
        if (group != null) group.alpha = Opacity(age);
        if (label != null) label.rectTransform.localScale = Vector3.one * Scale(age, reduced);
        if (floatImage != null) floatImage.anchoredPosition = floatRest + new Vector2(0, Bob(age, reduced));
        rings.Clear();
        for (int i = 0; i < RippleCount; i++)
            if (Ripple(age, i, reduced, out float radius, out float opacity)) rings.Add(new Vector2(radius, opacity));
        if (farRipples != null) farRipples.SetRings(rings);
        if (nearRipples != null) nearRipples.SetRings(rings);
    }

    /// <summary>Hides the marker and restores its rest pose.</summary>
    public void Clear()
    {
        if (root == null) return;
        Rest();
        root.gameObject.SetActive(false);
    }

    /// <summary>Restores the rest pose and transparency without changing activation (safe while being disabled).</summary>
    private void Rest()
    {
        if (group != null) group.alpha = 0;
        if (label != null) label.rectTransform.localScale = Vector3.one;
        if (floatImage != null) floatImage.anchoredPosition = floatRest;
        rings.Clear();
        if (farRipples != null) farRipples.SetRings(rings);
        if (nearRipples != null) nearRipples.SetRings(rings);
    }

    private void OnDisable() { if (root != null) Rest(); }
}
