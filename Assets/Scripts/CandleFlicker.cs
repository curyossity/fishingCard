using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Animates the Black Market candle: steps through authored pixel flame frames (Tools/Art/make_black_market_candle.py) and
/// lets the candle light the room around it: a wide, edgeless warm light over the corner and a smaller core at the flame,
/// whose brightness and size drift with a gentle candle flicker. The frame order and the flicker are fixed functions of time
/// (Perlin noise on the clock), so they never draw on any random source. Runs on the unscaled clock and never touches
/// gameplay state; with reduced motion preferred it holds the first frame with steady light. Disabling restores that rest pose.
/// </summary>
public sealed class CandleFlicker : MonoBehaviour
{
    [SerializeField] private Image flame;
    [SerializeField] private CanvasGroup glow, core;
    [SerializeField] private Sprite[] frames = Array.Empty<Sprite>();
    [Tooltip("Order the frames play in; repeats. Indexes into Frames.")]
    [SerializeField] private int[] sequence = { 0, 1, 2, 3, 4, 5, 6, 7 };
    [SerializeField, Min(1)] private float framesPerSecond = 9;
    [Tooltip("Resting alpha of the wide room light and of the core at the flame.")]
    [SerializeField, Range(0, 1)] private float glowAlpha = .14f, coreAlpha = .22f;
    [Tooltip("Fraction the lights' brightness flickers around their resting alpha.")]
    [SerializeField, Range(0, 1)] private float flicker = .22f;
    [Tooltip("Fraction the lights' size breathes with the flicker.")]
    [SerializeField, Range(0, .2f)] private float breathe = .04f;
    [Tooltip("How fast the flicker drifts; candle light changes a few times a second.")]
    [SerializeField, Min(.1f)] private float flickerSpeed = 2.4f;
    private float startTime;
    private int shown = -1;

    public int FrameCount => frames.Length;
    public int CurrentFrame => Mathf.Max(0, shown);

    /// <summary>Starts the flicker from its rest frame each time the screen opens.</summary>
    private void OnEnable() { startTime = Time.unscaledTime; Rest(); }

    /// <summary>Leaves the candle in its rest pose so a hidden screen never keeps a mid-flicker frame.</summary>
    private void OnDisable() { Rest(); }

    /// <summary>Advances the flame frame and the glow for the elapsed unscaled time; only swaps sprites when the frame changes.</summary>
    private void Update()
    {
        if (frames.Length == 0) return;
        if (LandingScoreRush.ReducedMotionPreferred) { if (shown != 0) Rest(); return; }
        float t = Time.unscaledTime - startTime;
        int step = (int)(t * framesPerSecond);
        int frame = sequence.Length > 0 ? Mathf.Clamp(sequence[step % sequence.Length], 0, frames.Length - 1) : step % frames.Length;
        if (frame != shown) Show(frame);
        // A slow drift with a quicker shiver on top; the core follows the same light, a little livelier.
        float slow = Mathf.PerlinNoise(t * flickerSpeed, .37f) * 2 - 1, quick = Mathf.PerlinNoise(t * flickerSpeed * 3.1f, 4.2f) * 2 - 1;
        Light(slow * .7f + quick * .3f);
    }

    /// <summary>The first frame with the lights at rest.</summary>
    private void Rest()
    {
        shown = -1;
        if (frames.Length > 0) Show(0);
        Light(0);
    }

    /// <summary>Sets both lights for a flicker value from -1 (dimmest) to 1 (brightest).</summary>
    private void Light(float value)
    {
        if (glow != null)
        {
            glow.alpha = Mathf.Clamp01(glowAlpha * (1 + flicker * value));
            glow.transform.localScale = Vector3.one * (1 + breathe * value);
        }
        if (core != null) core.alpha = Mathf.Clamp01(coreAlpha * (1 + flicker * 1.3f * value));
    }

    /// <summary>Shows one flame frame.</summary>
    private void Show(int frame)
    {
        shown = frame;
        if (flame != null) flame.sprite = frames[frame];
    }
}
