using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Draws the Landing zone as a shaft of light falling into the water window: cool and faint at its edges, warming and
/// brightening continuously toward its center (mirroring how a strike's accuracy base grows), strongest near the surface and
/// fading with depth. Colors are interpolated between vertices, so there are no visible bands. Thin light edges mark where the
/// zone ends, because outside it a strike misses. The critical core is deliberately not drawn.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class LandingZoneGraphic : MaskableGraphic
{
    [SerializeField] private Color edgeColor = new Color32(104, 196, 186, 40), centerColor = new Color32(255, 228, 150, 178);
    [Tooltip("Shapes how quickly the light gathers toward the center (1 = linear like the score).")]
    [SerializeField, Range(.5f, 3)] private float falloff = 1.4f;
    [Tooltip("Share of the light remaining at the bottom of the window.")]
    [SerializeField, Range(0, 1)] private float depthFade = .42f;
    [SerializeField, Min(0)] private float edgeWidth = 2;
    [SerializeField] private Color edgeLine = new Color32(168, 228, 212, 150);
    /// <summary>Columns each half is split into; colors are interpolated between them, so this only smooths the curve.</summary>
    public const int Columns = 32;

    /// <summary>Light at a normalized distance from the zone's edge (0) to its center (1): continuous and rising toward the center.</summary>
    public Color ColorAt(float centered)
    {
        float t = Mathf.Pow(Mathf.Clamp01(centered), falloff);
        return Color.Lerp(edgeColor, centerColor, t);
    }
    public float DepthFade => depthFade;

    /// <summary>Emits one vertically shaded quad per column on each side and the two edge lines, all within the zone's rectangle.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        if (r.width <= 0 || r.height <= 0) return;
        float half = r.width * .5f, center = r.center.x;
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < Columns; i++)
            {
                float outer = 1 - i / (float)Columns, inner = 1 - (i + 1) / (float)Columns;
                float a = center + side * half * outer, b = center + side * half * inner;
                Color ca = ColorAt(1 - outer) * color, cb = ColorAt(1 - inner) * color;
                Shaft(mesh, Mathf.Min(a, b), Mathf.Max(a, b), r.yMin, r.yMax, a < b ? ca : cb, a < b ? cb : ca);
            }
        if (edgeWidth <= 0 || r.width < edgeWidth * 2) return;
        foreach (float x in new[] { r.xMin, r.xMax - edgeWidth })
            Shaft(mesh, x, x + edgeWidth, r.yMin, r.yMax, edgeLine * color, edgeLine * color);
    }

    /// <summary>Adds a column whose left and right colors blend horizontally and fade toward the bottom.</summary>
    private void Shaft(VertexHelper mesh, float left, float right, float bottom, float top, Color leftColor, Color rightColor)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(new Vector3(left, bottom), Faded(leftColor), Vector2.zero); mesh.AddVert(new Vector3(left, top), leftColor, Vector2.zero);
        mesh.AddVert(new Vector3(right, top), rightColor, Vector2.zero); mesh.AddVert(new Vector3(right, bottom), Faded(rightColor), Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2); mesh.AddTriangle(first, first + 2, first + 3);
    }

    private Color Faded(Color c) => new Color(c.r, c.g, c.b, c.a * depthFade);

    /// <summary>Redraws when the zone's width changes (zone assistance).</summary>
    protected override void OnRectTransformDimensionsChange() { base.OnRectTransformDimensionsChange(); SetVerticesDirty(); }
}
