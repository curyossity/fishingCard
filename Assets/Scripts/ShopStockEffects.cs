using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The tackle shop's purchase and equip flourishes, drawn on a layer above the stock from a fixed pool of images.
/// Purchase: the item unlocks (brightening from its dark locked shade to its own colours) while a gold flash ring and a burst
/// of flipping coins and glints fly up from it and tumble away. Equip: the item's deep red equipped outline fades in while
/// two gold rings pulse out from it and glints rise around it. Purely presentational: it runs on the unscaled clock with
/// its own random source (never gameplay randomness), leaves every image it fades at its final colour and hides every
/// particle when disabled, and does nothing under reduced motion (the item then simply shows its new state).
/// </summary>
public sealed class ShopStockEffects : MonoBehaviour
{
    private struct Particle
    {
        public Image image;
        public Vector2 position, velocity;
        public float age, life, spin, startSize, endSize, gravity, delay, flip;
        public Color color;
        public bool fadeIn;
    }

    /// <summary>An image fading from one colour to the one the shop view gave it.</summary>
    private struct Fade { public Image image; public Color from, to; public float start, seconds; }

    [SerializeField] private Image[] pool = Array.Empty<Image>();
    [SerializeField] private Sprite coin, sparkle, ring;
    [SerializeField] private Color coinTint = Color.white, glint = new Color32(255, 226, 150, 255), equipGlint = new Color32(255, 214, 120, 255);
    [Tooltip("Seconds an item takes to unlock (brighten) after a purchase, and its equipped outline to fade in.")]
    [SerializeField, Min(.01f)] private float unlockSeconds = .45f, outlineSeconds = .35f;
    private readonly List<Particle> live = new List<Particle>();
    private readonly List<Fade> fades = new List<Fade>();
    private readonly System.Random random = new System.Random(20261204);
    private RectTransform layer;

    /// <summary>How many particles are showing.</summary>
    public int ActiveCount => live.Count;
    /// <summary>True while an item is unlocking or an outline fading in.</summary>
    public bool Fading => fades.Count > 0;

    private void Awake() { layer = (RectTransform)transform; }

    /// <summary>Hides every particle and finishes every fade when the shop is hidden.</summary>
    private void OnDisable()
    {
        foreach (var p in live) if (p.image != null) p.image.enabled = false;
        live.Clear();
        foreach (var f in fades) if (f.image != null) f.image.color = f.to;
        fades.Clear();
    }

    /// <summary>The purchase flourish at an item (its centre in world space): it unlocks from its locked shade to the colour
    /// the view now gives it.</summary>
    public void Purchase(Vector3 itemCentre, Image item, Color lockedShade)
    {
        FadeFrom(item, lockedShade, unlockSeconds);
        if (LandingScoreRush.ReducedMotionPreferred) return;
        var at = Local(itemCentre);
        Spawn(ring, at, Vector2.zero, .5f, 30, 230, 0, 0, glint, 0, false);
        for (int i = 0; i < 12; i++)
        {
            float angle = Mathf.Lerp(40, 140, Next()) * Mathf.Deg2Rad, speed = Mathf.Lerp(260, 520, Next());
            Spawn(coin, at + Jitter(14), new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, Mathf.Lerp(.75f, 1.05f, Next()),
                16, 16, Mathf.Lerp(-90, 90, Next()), 980, coinTint, Next() * .06f, false, Mathf.Lerp(9, 16, Next()));
        }
        for (int i = 0; i < 10; i++)
        {
            float angle = Next() * Mathf.PI * 2, speed = Mathf.Lerp(60, 220, Next());
            Spawn(sparkle, at + Jitter(30), new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, Mathf.Lerp(.35f, .6f, Next()),
                Mathf.Lerp(16, 26, Next()), 2, Mathf.Lerp(-120, 120, Next()), 0, glint, Next() * .1f, false);
        }
    }

    /// <summary>The equip flourish at an item (its centre in world space): its equipped outline fades in.</summary>
    public void Equip(Vector3 itemCentre, Image equippedOutline)
    {
        if (equippedOutline != null) { var clear = equippedOutline.color; clear.a = 0; FadeFrom(equippedOutline, clear, outlineSeconds); }
        if (LandingScoreRush.ReducedMotionPreferred) return;
        var at = Local(itemCentre);
        Spawn(ring, at, Vector2.zero, .55f, 40, 260, 0, 0, equipGlint, 0, false);
        Spawn(ring, at, Vector2.zero, .55f, 40, 200, 0, 0, equipGlint, .14f, false);
        for (int i = 0; i < 14; i++)
        {
            var start = at + new Vector2(Mathf.Lerp(-70, 70, Next()), Mathf.Lerp(-80, 40, Next()));
            Spawn(sparkle, start, new Vector2(Mathf.Lerp(-12, 12, Next()), Mathf.Lerp(50, 110, Next())), Mathf.Lerp(.6f, 1f, Next()),
                Mathf.Lerp(12, 22, Next()), 4, Mathf.Lerp(-60, 60, Next()), 0, equipGlint, Next() * .35f, true);
        }
    }

    /// <summary>Fades an image from a colour to the one it has now (it keeps its colour under reduced motion).</summary>
    private void FadeFrom(Image image, Color from, float seconds)
    {
        if (image == null) return;
        int existing = fades.FindIndex(f => f.image == image);
        if (existing >= 0) fades.RemoveAt(existing);
        if (LandingScoreRush.ReducedMotionPreferred) return;
        fades.Add(new Fade { image = image, from = from, to = image.color, start = Time.unscaledTime, seconds = seconds });
        image.color = from;
    }

    /// <summary>Advances the particles and the fades on the unscaled clock.</summary>
    private void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 1 / 20f);
        for (int i = live.Count - 1; i >= 0; i--)
        {
            var p = live[i];
            p.age += dt;
            if (p.age < p.delay) { p.image.enabled = false; live[i] = p; continue; }
            float t = (p.age - p.delay) / p.life;
            if (t >= 1) { p.image.enabled = false; live.RemoveAt(i); continue; }
            p.velocity += Vector2.down * p.gravity * dt;
            p.position += p.velocity * dt;
            var rect = p.image.rectTransform;
            rect.anchoredPosition = p.position;
            float size = Mathf.Lerp(p.startSize, p.endSize, 1 - (1 - t) * (1 - t));
            // A coin flips as it flies: its width follows the cosine of its turn, never quite edge-on.
            rect.sizeDelta = new Vector2(p.flip > 0 ? size * Mathf.Max(.15f, Mathf.Abs(Mathf.Cos(p.flip * (p.age - p.delay)))) : size, size);
            rect.localRotation = Quaternion.Euler(0, 0, p.spin * (p.age - p.delay));
            var color = p.color;
            color.a *= p.fadeIn ? Mathf.Sin(Mathf.PI * t) : 1 - t * t;
            p.image.color = color; p.image.enabled = true;
            live[i] = p;
        }
        for (int i = fades.Count - 1; i >= 0; i--)
        {
            var fade = fades[i];
            if (fade.image == null) { fades.RemoveAt(i); continue; }
            float t = (Time.unscaledTime - fade.start) / fade.seconds;
            if (t >= 1) { fade.image.color = fade.to; fades.RemoveAt(i); continue; }
            fade.image.color = Color.Lerp(fade.from, fade.to, 1 - (1 - t) * (1 - t));
        }
    }

    /// <summary>Starts a particle from the pool; when the pool is busy, the oldest particle is reused.</summary>
    private void Spawn(Sprite sprite, Vector2 at, Vector2 velocity, float life, float startSize, float endSize, float spin, float gravity,
        Color color, float delay, bool fadeIn, float flip = 0)
    {
        if (pool.Length == 0 || sprite == null) return;
        Image image = null;
        foreach (var candidate in pool) if (!live.Exists(p => p.image == candidate)) { image = candidate; break; }
        if (image == null) { image = live[0].image; live.RemoveAt(0); }
        image.sprite = sprite; image.enabled = false;
        live.Add(new Particle { image = image, position = at, velocity = velocity, life = life, startSize = startSize, endSize = endSize,
            spin = spin, gravity = gravity, color = color, delay = delay, fadeIn = fadeIn, flip = flip });
    }

    private Vector2 Local(Vector3 world)
    {
        if (layer == null) layer = (RectTransform)transform;
        return layer.InverseTransformPoint(world);
    }

    private float Next() => (float)random.NextDouble();
    private Vector2 Jitter(float radius) => new Vector2(Mathf.Lerp(-radius, radius, Next()), Mathf.Lerp(-radius, radius, Next()));
}
