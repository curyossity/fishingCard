using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Plays the tackle shop's idle loop (authored by Tools/Art/make_walrus_shop_idle.py, timed by its scene.json): the walrus
/// breathes (his upper body swells smoothly upward over the planted forearms) and blinks (lid overlays on the upper body),
/// the hanging lamp swings gently about its chain top while its flame plays its own frame loop (a PixelFX flame sheet) and
/// the lamp's warm light breathes with it, and a few dust motes drift through the light. Purely presentational: it runs on the
/// unscaled clock, draws on no random source and never touches gameplay state. With reduced motion preferred it holds the
/// rest pose (eyes open, lamp still, steady light, no dust); disabling restores that pose.
/// </summary>
public sealed class ShopKeeperIdle : MonoBehaviour
{
    [Serializable] private struct Mote { public RectTransform rect; public Image image; public Vector2 origin; public float cycles, phase; }

    [Header("Keeper")]
    [SerializeField] private RectTransform upperBody;
    [Tooltip("Reference pixels the upper body rises at the top of the in-breath.")]
    [SerializeField] private float breathRise = 2.9f;
    [SerializeField] private Image lids;
    [SerializeField] private Sprite lidsHalf, lidsClosed;
    [Header("Lamp")]
    [SerializeField] private RectTransform lamp;
    [SerializeField] private float swayDegrees = .7f, swayCycles = 2;
    [Tooltip("The flame on the wick, riding on the lamp; it plays its own loop of frames.")]
    [SerializeField] private Image flame;
    [SerializeField] private Sprite[] flameFrames = Array.Empty<Sprite>();
    [SerializeField, Min(1)] private float flameFramesPerSecond = 20;
    [Tooltip("A small additive glow on the chimney glass, riding on the lamp.")]
    [SerializeField] private CanvasGroup glassGlow;
    [SerializeField, Range(0, 1)] private float glassGlowAlpha = .3f, glassGlowFlicker = .5f;
    [Tooltip("The lamp's warm light over the room and the lamp itself, drawn in front of the lamp.")]
    [SerializeField] private CanvasGroup light;
    [SerializeField, Range(0, 1)] private float lightAlpha = .06f;
    [Tooltip("Fraction the light's alpha follows the flame's flicker.")]
    [SerializeField, Range(0, 1)] private float lightFlicker = .3f;
    [Header("Timing (from scene.json)")]
    [SerializeField, Min(1)] private float framesPerSecond = 12;
    [SerializeField] private float[] breath = Array.Empty<float>();
    [SerializeField] private int[] lid = Array.Empty<int>();
    [SerializeField] private float[] flicker = Array.Empty<float>();
    [Header("Dust")]
    [Tooltip("Reference pixels per source pixel, for the motes' paths.")]
    [SerializeField] private float sourceScale = 1;
    [SerializeField] private Mote[] motes = Array.Empty<Mote>();
    [SerializeField] private float dustSway = 13, dustRise = 104, dustAlpha = .5f;
    private Vector2 upperRest;
    private bool restCaptured;
    private float startTime;
    private int shown = -1;

    public int FrameCount => lid.Length;
    public int CurrentFrame => Mathf.Max(0, shown);
    private float LoopSeconds => lid.Length / framesPerSecond;

    /// <summary>Starts the loop from its first frame each time the shop opens.</summary>
    private void OnEnable() { startTime = Time.unscaledTime; Rest(); }

    /// <summary>Leaves the scene in its rest pose so a hidden shop never keeps a mid-breath, mid-blink or swung pose.</summary>
    private void OnDisable() { Rest(); }

    /// <summary>Advances the loop: the lids when the frame changes; breath, sway, flame, light and dust smoothly every update.</summary>
    private void Update()
    {
        if (lid.Length == 0) return;
        if (LandingScoreRush.ReducedMotionPreferred) { if (shown != 0 || (lamp != null && lamp.localEulerAngles.z != 0)) Rest(); return; }
        float t = (Time.unscaledTime - startTime) % LoopSeconds;
        int frame = Mathf.Min((int)(t * framesPerSecond), lid.Length - 1), next = (frame + 1) % lid.Length;
        float between = t * framesPerSecond - frame;
        if (frame != shown) Lids(frame);
        Breathe(Mathf.Lerp(Value(breath, frame), Value(breath, next), between));
        if (lamp != null) lamp.localRotation = Quaternion.Euler(0, 0, swayDegrees * Mathf.Sin(2 * Mathf.PI * swayCycles * t / LoopSeconds));
        Light(Mathf.Lerp(Value(flicker, frame), Value(flicker, next), between));
        Flame((int)((Time.unscaledTime - startTime) * flameFramesPerSecond));
        Dust(t, true);
    }

    /// <summary>The rest pose: eyes open, breath out, lamp hanging straight, steady flame and light, no dust.</summary>
    private void Rest()
    {
        if (lid.Length > 0) Lids(-1);
        shown = lid.Length > 0 ? 0 : -1;
        Breathe(0);
        if (lamp != null) lamp.localRotation = Quaternion.identity;
        Light(0);
        Flame(0);
        Dust(0, false);
    }

    /// <summary>Shows a frame's lids (open, half or closed); a negative frame opens the eyes.</summary>
    private void Lids(int frame)
    {
        shown = Mathf.Max(0, frame);
        int shut = frame < 0 ? 0 : Value(lid, frame);
        if (lids == null) return;
        lids.sprite = shut == 2 ? lidsClosed : shut == 1 ? lidsHalf : null;
        lids.enabled = lids.sprite != null;
    }

    /// <summary>Raises the upper body by a breath amount from 0 (out) to 1 (in).</summary>
    private void Breathe(float amount)
    {
        if (upperBody == null) return;
        if (!restCaptured) { upperRest = upperBody.anchoredPosition; restCaptured = true; }
        upperBody.anchoredPosition = upperRest + Vector2.up * breathRise * amount;
    }

    /// <summary>Sets the glass glow and the lamp light for a flicker value from -1 (dimmest) to 1 (brightest).</summary>
    private void Light(float value)
    {
        if (glassGlow != null) glassGlow.alpha = Mathf.Clamp01(glassGlowAlpha * (1 + glassGlowFlicker * value));
        if (light != null) light.alpha = Mathf.Clamp01(lightAlpha * (1 + lightFlicker * value));
    }

    /// <summary>Shows the flame frame for a step of its loop (frame 0 is its rest pose).</summary>
    private void Flame(int step)
    {
        if (flame == null || flameFrames.Length == 0) return;
        var sprite = flameFrames[step % flameFrames.Length];
        if (flame.sprite != sprite) flame.sprite = sprite;
    }

    /// <summary>Places the dust motes: each rises and drifts on its own cycle, fading in and out.</summary>
    private void Dust(float t, bool visible)
    {
        for (int i = 0; i < motes.Length; i++)
        {
            var mote = motes[i];
            if (mote.rect == null || mote.image == null) continue;
            float u = Mathf.Repeat(t / Mathf.Max(.01f, LoopSeconds) * mote.cycles + mote.phase, 1);
            float x = mote.origin.x + dustSway * Mathf.Sin(2 * Mathf.PI * u + i), y = mote.origin.y - dustRise * u;
            mote.rect.anchoredPosition = new Vector2(x, -y) * sourceScale;
            var color = mote.image.color; color.a = visible ? Mathf.Pow(Mathf.Sin(Mathf.PI * u), 1.5f) * dustAlpha : 0;
            mote.image.color = color;
        }
    }

    private static T Value<T>(T[] values, int frame) => frame >= 0 && frame < values.Length ? values[frame] : default;
}
