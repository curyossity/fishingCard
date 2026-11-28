using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The critical-hit marker: when a strike lands in the zone's hidden critical core, a gold starburst and a CRITICAL label pop at
/// the exact point the needle struck, then fade. It samples the score presentation's clock, owns only its own transforms and
/// opacity, and clears on skip, interruption and phase exit. Reduced motion keeps the marker but drops the pop.
/// </summary>
public sealed class LandingCriticalMarker : MonoBehaviour
{
    /// <summary>Pop, settle, hold and fade (seconds from the strike).</summary>
    public const float PopSeconds = .08f, SettleSeconds = .2f, FadeAt = .75f, FadeSeconds = .25f;
    public const float PopScale = 1.3f, StartScale = .4f;
    [SerializeField] private RectTransform track;
    [SerializeField] private RectTransform root;
    [SerializeField] private Image burst;
    [SerializeField] private TMP_Text label;
    [SerializeField] private CanvasGroup group;

    /// <summary>Marker scale at an age after the strike: grows past full size, then settles; constant under reduced motion.</summary>
    public static float Scale(float age, bool reduced)
    {
        if (reduced) return 1;
        if (age < 0) return StartScale;
        if (age < PopSeconds) return Mathf.Lerp(StartScale, PopScale, 1 - (1 - age / PopSeconds) * (1 - age / PopSeconds));
        return Mathf.Lerp(PopScale, 1, Mathf.SmoothStep(0, 1, Mathf.Clamp01((age - PopSeconds) / (SettleSeconds - PopSeconds))));
    }

    /// <summary>Marker opacity: full from the strike until it fades out.</summary>
    public static float Opacity(float age) => age < 0 ? 0 : 1 - Mathf.Clamp01((age - FadeAt) / FadeSeconds);

    /// <summary>Shows the marker for a critical strike at its frozen needle position; hides it for any other strike.</summary>
    public void Render(LandingStrikeReceipt receipt, float age, bool reduced)
    {
        if (root == null || track == null) return;
        bool show = receipt?.Score != null && receipt.Score.Accuracy == LandingAccuracy.Critical && Opacity(age) > 0;
        root.gameObject.SetActive(show);
        if (!show) return;
        // The marker sits on the track's parent (so the track's mask cannot clip it) at the needle's track position.
        Rect bounds = track.rect;
        Vector3 local = track.localPosition + new Vector3(Mathf.Lerp(bounds.xMin, bounds.xMax, Mathf.Clamp01((float)receipt.FishPosition)), bounds.center.y);
        root.localPosition = local;
        root.localScale = Vector3.one * Scale(age, reduced);
        if (group != null) group.alpha = Opacity(age);
    }

    /// <summary>Hides the marker and restores its rest scale.</summary>
    public void Clear()
    {
        if (root == null) return;
        Rest();
        root.gameObject.SetActive(false);
    }

    /// <summary>Restores rest scale and transparency without changing activation (safe while being disabled).</summary>
    private void Rest() { root.localScale = Vector3.one; if (group != null) group.alpha = 0; }

    private void OnDisable() { if (root != null) Rest(); }
}
