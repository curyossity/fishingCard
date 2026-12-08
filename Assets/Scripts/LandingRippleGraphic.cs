using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pixel-art water rings drawn as a mesh: each ring is a flat ellipse rasterized onto the timing window's two-reference-pixel
/// grid, two cells thick. A ring is split at its centre line so the far half can sit behind the critical float and the near
/// half in front of it. Purely presentational; the owner supplies every ring's radius and opacity.
/// </summary>
public sealed class LandingRippleGraphic : MaskableGraphic
{
    /// <summary>Which half of every ring this layer draws.</summary>
    public enum Half { Far, Near }
    /// <summary>Reference pixels per art pixel, matching the timing window art.</summary>
    public const float Cell = 2;
    /// <summary>A ring's height as a share of its width: water seen from slightly above.</summary>
    public const float Flatten = .3f;
    [SerializeField] private Half half;
    private readonly List<Vector2> rings = new List<Vector2>();
    private readonly HashSet<Vector2Int> cells = new HashSet<Vector2Int>();

    public Half Layer { get => half; set { half = value; SetVerticesDirty(); } }
    /// <summary>The rings drawn now: x is the horizontal radius in reference pixels, y the opacity.</summary>
    public IReadOnlyList<Vector2> Rings => rings;

    /// <summary>Replaces the drawn rings (radius, opacity); redraws only when they change.</summary>
    public void SetRings(IReadOnlyList<Vector2> next)
    {
        bool same = next != null && next.Count == rings.Count;
        for (int i = 0; same && i < next.Count; i++) same = next[i] == rings[i];
        if (same || next == null && rings.Count == 0) return;
        rings.Clear();
        if (next != null) rings.AddRange(next);
        SetVerticesDirty();
    }

    /// <summary>The grid cells of one ring's chosen half, rasterized two cells thick so it reads at native scale.</summary>
    public static void Rasterize(float radius, Half half, HashSet<Vector2Int> into)
    {
        into.Clear();
        for (int thickness = 0; thickness < 2; thickness++)
        {
            float rx = Mathf.Max(Cell, radius - thickness * Cell), ry = Mathf.Max(Cell, rx * Flatten);
            int steps = Mathf.Max(24, Mathf.CeilToInt(2 * Mathf.PI * rx / Cell * 2));
            for (int i = 0; i < steps; i++)
            {
                float angle = 2 * Mathf.PI * i / steps;
                var cell = new Vector2Int(Mathf.FloorToInt(rx * Mathf.Cos(angle) / Cell), Mathf.FloorToInt(ry * Mathf.Sin(angle) / Cell));
                if (half == Half.Far ? cell.y >= 0 : cell.y < 0) into.Add(cell);
            }
        }
    }

    /// <summary>Emits one quad per cell of every ring, tinted by the ring's opacity.</summary>
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        var centre = rectTransform.rect.center;
        foreach (var ring in rings)
        {
            if (ring.y <= 0 || ring.x <= 0) continue;
            Color32 tint = color; tint.a = (byte)Mathf.RoundToInt(tint.a * Mathf.Clamp01(ring.y));
            Rasterize(ring.x, half, cells);
            foreach (var cell in cells)
            {
                var min = centre + new Vector2(cell.x * Cell, cell.y * Cell);
                int index = vh.currentVertCount;
                vh.AddVert(min, tint, Vector2.zero); vh.AddVert(min + new Vector2(0, Cell), tint, Vector2.zero);
                vh.AddVert(min + new Vector2(Cell, Cell), tint, Vector2.zero); vh.AddVert(min + new Vector2(Cell, 0), tint, Vector2.zero);
                vh.AddTriangle(index, index + 1, index + 2); vh.AddTriangle(index + 2, index + 3, index);
            }
        }
    }
}
