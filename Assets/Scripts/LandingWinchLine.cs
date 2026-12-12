using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One run of fishing line on the Landing winch, drawn as a thin strip between two points with a downward sag (a quadratic
/// curve whose middle hangs <see cref="Sag"/> below the straight chord). Presentation only: LandingWinch moves its ends and
/// sets the sag; the line never takes the pointer.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class LandingWinchLine : MaskableGraphic
{
    private const int Segments = 14;
    [SerializeField] private Vector2 from, to;
    [SerializeField, Min(.5f)] private float thickness = 2;
    [SerializeField] private float sag;

    public Vector2 From => from;
    public Vector2 To => to;
    public float Sag => sag;

    /// <summary>Moves the line's ends (in this graphic's local space) and its sag, redrawing only when something changed.</summary>
    public void Set(Vector2 start, Vector2 end, float hang)
    {
        if (start == from && end == to && Mathf.Approximately(hang, sag)) return;
        from = start; to = end; sag = hang; SetVerticesDirty();
    }

    /// <summary>Sets the stroke width once, at authoring.</summary>
    public void SetThickness(float width) { thickness = Mathf.Max(.5f, width); SetVerticesDirty(); }

    /// <summary>A point on the hanging curve, from 0 (start) to 1 (end).</summary>
    public Vector2 Point(float t)
    {
        // The control point sits twice the sag below the chord's middle, so the curve's middle hangs exactly the sag below it.
        Vector2 control = (from + to) * .5f + Vector2.down * (2 * sag);
        float u = 1 - t;
        return u * u * from + 2 * u * t * control + t * t * to;
    }

    /// <summary>Builds the strip as quads along the curve, each offset half the stroke either side of its own direction.</summary>
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if ((to - from).sqrMagnitude < .01f) return;
        var vertex = UIVertex.simpleVert; vertex.color = color;
        for (int i = 0; i <= Segments; i++)
        {
            float t = i / (float)Segments;
            Vector2 point = Point(t), ahead = Point(Mathf.Min(1, t + .01f)), behind = Point(Mathf.Max(0, t - .01f));
            Vector2 direction = (ahead - behind).normalized, normal = new Vector2(-direction.y, direction.x) * (thickness * .5f);
            vertex.position = point - normal; vh.AddVert(vertex);
            vertex.position = point + normal; vh.AddVert(vertex);
            if (i > 0) { int b = i * 2; vh.AddTriangle(b - 2, b - 1, b + 1); vh.AddTriangle(b - 2, b + 1, b); }
        }
    }
}
