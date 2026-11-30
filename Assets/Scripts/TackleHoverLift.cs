using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Raises a card slightly off its surface while the pointer is over it and deepens the shadow beneath it, so a hovered
/// contract reads as picked up. Purely presentational: it moves only its own face layer and fades its own shadow, on the
/// unscaled clock; with reduced motion preferred it snaps instead of easing. Disabling restores the resting pose.
/// </summary>
public sealed class TackleHoverLift : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private RectTransform face;
    [SerializeField] private CanvasGroup shadow;
    [Tooltip("Reference pixels the face rises while hovered.")]
    [SerializeField] private float rise = 8;
    [Tooltip("Seconds to rise or settle.")]
    [SerializeField] private float seconds = .12f;
    [SerializeField, Range(0, 1)] private float shadowAlpha = .8f;
    private Vector2 rest;
    private bool restCaptured, hovered;
    private float amount;

    public bool Hovered => hovered;
    public float Amount => amount;

    /// <summary>Captures the face's resting offset once.</summary>
    private void Awake() { CaptureRest(); }

    /// <summary>Starts rising toward the hovered pose.</summary>
    public void OnPointerEnter(PointerEventData data) { hovered = true; if (LandingScoreRush.ReducedMotionPreferred) Apply(1); }

    /// <summary>Starts settling back onto the surface.</summary>
    public void OnPointerExit(PointerEventData data) { hovered = false; if (LandingScoreRush.ReducedMotionPreferred) Apply(0); }

    /// <summary>Eases toward the target pose; idle once it arrives.</summary>
    private void Update()
    {
        float target = hovered ? 1 : 0;
        if (Mathf.Approximately(amount, target)) return;
        float step = seconds <= 0 || LandingScoreRush.ReducedMotionPreferred ? 1 : Time.unscaledDeltaTime / seconds;
        Apply(Mathf.MoveTowards(amount, target, step));
    }

    /// <summary>Returns to the resting pose when the card is hidden or its screen closes.</summary>
    private void OnDisable() { hovered = false; Apply(0); }

    /// <summary>Places the face and shadow for a hover amount from 0 (resting) to 1 (raised), with an ease-out curve.</summary>
    private void Apply(float value)
    {
        CaptureRest();
        amount = value;
        float eased = 1 - (1 - value) * (1 - value);
        if (face != null) face.anchoredPosition = rest + Vector2.up * rise * eased;
        if (shadow != null) shadow.alpha = shadowAlpha * eased;
    }

    private void CaptureRest()
    {
        if (restCaptured || face == null) return;
        rest = face.anchoredPosition; restCaptured = true;
    }
}
