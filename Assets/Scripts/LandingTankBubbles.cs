using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Anticipation for a big strike: while the timing tank is full (the strike has delivered at least a third of the
/// creature's Resistance), bubbles escape from the water and rise to the top of the screen. The bigger the share of the
/// creature's Resistance the strike has delivered so far, the more bubbles stream out, and the larger and faster they are.
/// Bubbles are planned once per receipt from a seed derived from the receipt (never gameplay randomness), positioned
/// analytically on the score presentation's clock, drawn as one mesh, and cleared on skip, completion and phase exit.
/// Reduced motion plans none.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class LandingTankBubbles : MaskableGraphic
{
    /// <summary>The tank's opening; bubbles leave through its top edge.</summary>
    [SerializeField] private RectTransform tank;
    [Tooltip("Bubble art: equal square cells side by side, smallest first.")]
    [SerializeField] private Texture bubbleTexture;
    [SerializeField, Min(1)] private int cells = 3;
    [Tooltip("Bubbles per second when the tank has just filled (a third of the Resistance) and when the strike has delivered all of it.")]
    [SerializeField, Min(0)] private float minimumRate = 10, maximumRate = 70;
    [Tooltip("Seconds a bubble takes from the water surface to the top of the screen at the lowest intensity.")]
    [SerializeField, Min(.1f)] private float riseSeconds = 1.15f;
    public const int MaximumBubbles = 160;
    public const float SwayFrequency = 7;

    /// <summary>One planned bubble: when it leaves the water, where across the tank, which art cell, and how it rises.</summary>
    public readonly struct Bubble
    {
        public readonly float Spawn, Across, Life, Sway, Phase, Share;
        public readonly int Cell;
        public Bubble(float spawn, float across, float life, float sway, float phase, int cell, float share)
        { Spawn = spawn; Across = across; Life = life; Sway = sway; Phase = phase; Cell = cell; Share = share; }
    }

    private readonly List<Bubble> plan = new List<Bubble>();
    private float clock;
    public IReadOnlyList<Bubble> Planned => plan;
    public int Visible { get; private set; }
    public Texture BubbleTexture => bubbleTexture;
    public RectTransform Tank => tank;
    public override Texture mainTexture => bubbleTexture != null ? bubbleTexture : base.mainTexture;

    /// <summary>Share of the creature's Resistance the strike has delivered: 0 to 1, saturating on overkill without overflow.</summary>
    public static float Share(decimal value, decimal resistance)
    {
        if (value <= 0 || resistance <= 0) return 0;
        return value >= resistance ? 1 : (float)(value / resistance);
    }

    /// <summary>Bubbles per second for a delivered share: none below the full-tank threshold, then rising to the maximum at all of the Resistance.</summary>
    public static float Rate(float share, float minimum, float maximum)
    {
        float full = (float)LandingStrikeWater.FullShare;
        if (share < full - 1e-6f) return 0;
        return Mathf.Lerp(minimum, maximum, Mathf.InverseLerp(full, 1, share));
    }

    /// <summary>
    /// Plans every bubble of one strike: emitted only while the tank is full (from the moment it fills until it starts to
    /// drain), at the rate the running delivered share calls for. Deterministic for the same sequence, Resistance and seed.
    /// </summary>
    public static void Plan(LandingScoreSequence sequence, decimal resistance, bool reduced, int seed, float minimum, float maximum, float rise, List<Bubble> into)
    {
        into.Clear();
        if (reduced || sequence == null) return;
        float start = LandingStrikeWater.FullAt(sequence, resistance, false), stop = LandingStrikeWater.DrainAt(sequence);
        if (start < 0 || start >= stop) return;
        var random = new System.Random(seed);
        for (float t = start; t < stop && into.Count < MaximumBubbles;)
        {
            float share = Share(sequence.ValueAt(t), resistance), rate = Rate(share, minimum, maximum);
            if (rate <= 0) { t += .02f; continue; }
            float intensity = Mathf.InverseLerp((float)LandingStrikeWater.FullShare, 1, share);
            // Bigger strikes send larger, quicker bubbles.
            int cell = Mathf.Clamp((int)(random.NextDouble() * (1.4 + intensity * 1.6)), 0, 2);
            float life = rise * Mathf.Lerp(1, .78f, intensity) * (float)(.85 + .3 * random.NextDouble());
            into.Add(new Bubble(t, (float)random.NextDouble(), life, (float)(2 + 4 * random.NextDouble()), (float)(random.NextDouble() * Math.PI * 2), cell, share));
            t += (float)(1 / rate * (.6 + .8 * random.NextDouble()));
        }
    }

    /// <summary>Plans a new strike's bubbles; seeded from the receipt so a replay draws the same stream.</summary>
    public void Begin(LandingScoreSequence sequence, decimal resistance, bool reduced, int seed)
    {
        Plan(sequence, resistance, reduced, seed, minimumRate, maximumRate, riseSeconds, plan);
        clock = 0; Visible = 0; SetVerticesDirty();
    }

    /// <summary>Samples the score presentation's clock; changes nothing but this layer's mesh.</summary>
    public void Render(float elapsed) { clock = elapsed; SetVerticesDirty(); }

    /// <summary>Removes every bubble (skip, completion, replacement and phase exit).</summary>
    public void Clear() { plan.Clear(); clock = 0; Visible = 0; SetVerticesDirty(); }

    /// <summary>Height through the rise (0 at the surface, 1 at the top of the screen): bubbles accelerate as they climb.</summary>
    public static float Climb(float t) => t * (.65f + .35f * t);

    /// <summary>Opacity through the rise: a quick appearance at the surface and a fade near the top of the screen.</summary>
    public static float Opacity(float t) => t < 0 || t > 1 ? 0 : Mathf.Min(1, t / .06f, (1 - t) / .2f);

    /// <summary>Draws each live bubble as a quad from its art cell, from the tank's top edge to the top of this layer.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear(); Visible = 0;
        if (plan.Count == 0 || tank == null) return;
        var corners = new Vector3[4]; tank.GetWorldCorners(corners);
        Vector2 bottomLeft = rectTransform.InverseTransformPoint(corners[0]), topRight = rectTransform.InverseTransformPoint(corners[2]);
        float size = bubbleTexture != null ? bubbleTexture.height : 16, top = rectTransform.rect.yMax + size;
        float cellWidth = 1f / Mathf.Max(1, cells);
        foreach (var bubble in plan)
        {
            float age = clock - bubble.Spawn, t = age / bubble.Life;
            if (t < 0 || t > 1) continue;
            float alpha = Opacity(t);
            float x = Mathf.Lerp(bottomLeft.x + size, topRight.x - size, bubble.Across) + bubble.Sway * Mathf.Sin(bubble.Phase + age * SwayFrequency);
            float y = Mathf.Lerp(topRight.y - size * .5f, top, Climb(t));
            // Whole reference pixels keep the pixel art crisp.
            x = Mathf.Round(x); y = Mathf.Round(y);
            var tint = color; tint.a *= alpha;
            float u0 = bubble.Cell * cellWidth, u1 = u0 + cellWidth, h = size * .5f;
            int first = mesh.currentVertCount;
            mesh.AddVert(new Vector3(x - h, y - h), tint, new Vector2(u0, 0)); mesh.AddVert(new Vector3(x - h, y + h), tint, new Vector2(u0, 1));
            mesh.AddVert(new Vector3(x + h, y + h), tint, new Vector2(u1, 1)); mesh.AddVert(new Vector3(x + h, y - h), tint, new Vector2(u1, 0));
            mesh.AddTriangle(first, first + 1, first + 2); mesh.AddTriangle(first, first + 2, first + 3);
            Visible++;
        }
    }

    /// <summary>Leaves nothing behind when disabled independently of the score presentation.</summary>
    protected override void OnDisable() { Clear(); base.OnDisable(); }
}
