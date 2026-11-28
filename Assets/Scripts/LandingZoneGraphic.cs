using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Draws the Landing zone as stepped pixel-art bands: dim teal at its edges rising to warm gold at its center, mirroring how
/// a strike's accuracy base grows toward the center. Brighter rims run along the top and bottom and brass brackets mark both
/// edges. The critical core is deliberately not drawn. Band edges snap to whole reference pixels so the zone stays crisp at
/// every assisted width.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class LandingZoneGraphic : MaskableGraphic
{
    [SerializeField, Range(2, 16)] private int bands = 9;
    [SerializeField] private Color edgeColor = new Color32(74, 168, 160, 46), centerColor = new Color32(255, 226, 150, 150);
    [SerializeField, Min(0)] private float rimHeight = 4, rimLift = .27f;
    [SerializeField, Min(0)] private float bracketWidth = 8;
    [SerializeField] private Color bracketOutline = new Color32(20, 12, 8, 255), bracketBody = new Color32(201, 163, 88, 255), bracketLight = new Color32(241, 217, 140, 255);
    /// <summary>Reference-pixel grid the band edges snap to (the track art's native pixels are two reference pixels).</summary>
    public const float PixelGrid = 2;

    /// <summary>Color of a band from 0 (outermost) to bands - 1 (center), stepped rather than smoothly interpolated.</summary>
    public Color BandColor(int band) => Color.Lerp(edgeColor, centerColor, bands <= 1 ? 1 : band / (float)(bands - 1));
    public int Bands => bands;

    /// <summary>Emits one flat quad per band and side, the rims and both brackets, all within the zone's own rectangle.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        if (r.width <= 0 || r.height <= 0) return;
        float half = r.width * .5f, center = r.center.x;
        for (int band = 0; band < bands; band++)
        {
            // Band k spans distances [k, k + 1) / bands from the edge toward the center, snapped to the pixel grid.
            float outer = Snap(half * (1 - band / (float)bands)), inner = band == bands - 1 ? 0 : Snap(half * (1 - (band + 1) / (float)bands));
            if (outer <= inner) continue;
            Color body = BandColor(band) * color;
            Color rim = Lifted(body);
            for (int side = -1; side <= 1; side += 2)
            {
                float a = center + side * inner, b = center + side * outer;
                float left = Mathf.Min(a, b), right = Mathf.Max(a, b);
                Quad(mesh, new Rect(left, r.yMin + rimHeight, right - left, r.height - rimHeight * 2), body);
                Quad(mesh, new Rect(left, r.yMax - rimHeight, right - left, rimHeight), rim);
                Quad(mesh, new Rect(left, r.yMin, right - left, rimHeight), rim);
            }
        }
        if (bracketWidth <= 0 || r.width < bracketWidth * 2) return;
        foreach (float x in new[] { r.xMin, r.xMax - bracketWidth })
        {
            Quad(mesh, new Rect(x, r.yMin, bracketWidth, r.height), bracketOutline * color);
            float unit = bracketWidth / 4;
            Quad(mesh, new Rect(x + unit, r.yMin + unit, unit * 2, r.height - unit * 2), bracketBody * color);
            Quad(mesh, new Rect(x + unit, r.yMin + unit, unit, r.height - unit * 2), bracketLight * color);
        }
    }

    /// <summary>The band's brighter rim: lifted toward white and more opaque.</summary>
    private Color Lifted(Color body) => new Color(Mathf.Lerp(body.r, 1, rimLift), Mathf.Lerp(body.g, 1, rimLift), Mathf.Lerp(body.b, 1, rimLift), Mathf.Min(1, body.a + .27f));

    /// <summary>Rounds a distance to the reference pixel grid.</summary>
    private static float Snap(float value) => Mathf.Round(value / PixelGrid) * PixelGrid;

    /// <summary>Adds a flat-colored axis-aligned rectangle.</summary>
    private static void Quad(VertexHelper mesh, Rect rect, Color tint)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(new Vector3(rect.xMin, rect.yMin), tint, Vector2.zero); mesh.AddVert(new Vector3(rect.xMin, rect.yMax), tint, Vector2.zero);
        mesh.AddVert(new Vector3(rect.xMax, rect.yMax), tint, Vector2.zero); mesh.AddVert(new Vector3(rect.xMax, rect.yMin), tint, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2); mesh.AddTriangle(first, first + 2, first + 3);
    }

    /// <summary>Redraws when the zone's width changes (zone assistance) so the bands re-snap.</summary>
    protected override void OnRectTransformDimensionsChange() { base.OnRectTransformDimensionsChange(); SetVerticesDirty(); }
}
