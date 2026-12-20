using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Lets an item hanging on a nail in the tackle shop swing like a real object: a pointer passing over it brushes it in the
/// direction (and roughly the speed) it moves, and the item rocks about the nail as a damped pendulum before settling. A
/// faint idle sway keeps the stock drifting in the shop's draught. The shop view kicks it when the item is bought or
/// equipped, and pops it (a quick swell and spring back, scaled from the nail so the eye stays on it) when it is selected. Purely presentational: it rotates only its own swing transform, runs on the unscaled clock, draws on
/// no gameplay randomness and never touches gameplay state. With reduced motion preferred, or when disabled, the item hangs
/// still.
/// </summary>
public sealed class HangingItemSwing : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Tooltip("The item's swing transform, pivoted on the nail.")]
    [SerializeField] private RectTransform swing;
    [Tooltip("Natural swing frequency, in swings per second, of an item hanging the reference reach below its nail.")]
    [SerializeField, Min(.1f)] private float frequency = 1.25f;
    [Tooltip("Reference pixels from the nail to the foot of an item that swings at the base frequency (a hook).")]
    [SerializeField, Min(1)] private float referenceReach = 150;
    [Tooltip("Damping ratio: lower swings longer before settling.")]
    [SerializeField, Range(.01f, 1)] private float damping = .1f;
    [Tooltip("The swing never exceeds this angle, in degrees.")]
    [SerializeField, Min(0)] private float maxAngle = 11;
    [Tooltip("Angular speed (degrees per second) a pointer brushing past gives the item.")]
    [SerializeField, Min(0)] private float brushKick = 55;
    [Tooltip("Fraction of the brush kick given again as the pointer leaves.")]
    [SerializeField, Range(0, 1)] private float leaveKick = .35f;
    [Tooltip("The draught's idle sway, in degrees, and its period in seconds.")]
    [SerializeField, Min(0)] private float idleDegrees = .35f, idlePeriod = 5.2f;
    [Tooltip("Where in the draught's cycle this item starts (0 to 1), so neighbours drift out of step.")]
    [SerializeField, Range(0, 1)] private float idlePhase;
    [Tooltip("The selection pop: how much the item swells, and how long the swell and the spring back take, in seconds.")]
    [SerializeField, Min(0)] private float popScale = .1f, popRise = .06f, popSettle = .2f;
    private float angle, velocity, startTime, reach, popStart = -1;
    private Vector2 lastPointer;
    private bool pointerKnown;

    /// <summary>The swing's current angle in degrees (positive swings the item's foot to the right), idle drift included.</summary>
    public float Angle => swing != null ? Mathf.DeltaAngle(0, swing.localEulerAngles.z) : 0;
    /// <summary>The pendulum's own angle in degrees, without the idle drift.</summary>
    public float SwingAngle => angle;

    /// <summary>
    /// Hangs a different item on this nail: its motion starts afresh (nothing carries over from the item that hung here
    /// before), and it swings at a pendulum's pace for how far it hangs below the nail (longer items swing slower).
    /// </summary>
    public void Rehang(float reachBelowNail)
    {
        reach = Mathf.Max(1, reachBelowNail);
        angle = velocity = 0; popStart = -1; Apply(0);
    }

    /// <summary>
    /// Sets how far this item may swing, the draught's sway and the selection pop's swell for the layout it hangs in (items
    /// packed closer together swing less, so they never touch their neighbours or labels).
    /// </summary>
    public void Tune(float maxDegrees, float idleSway, float popSwell)
    {
        maxAngle = Mathf.Max(0, maxDegrees); idleDegrees = Mathf.Max(0, idleSway); popScale = Mathf.Max(0, popSwell);
        if (Mathf.Abs(angle) > maxAngle) { angle = Mathf.Sign(angle) * maxAngle; velocity = 0; }
    }

    /// <summary>The largest swing, draught sway and pop swell this item is tuned to.</summary>
    public float MaxAngle => maxAngle;
    public float IdleDegrees => idleDegrees;
    public float PopScale => popScale;

    /// <summary>Starts the draught from this item's phase each time the shop opens.</summary>
    private void OnEnable() { startTime = Time.unscaledTime; angle = velocity = 0; popStart = -1; pointerKnown = false; Apply(0); }

    /// <summary>Leaves the item hanging straight so a hidden shop never keeps a swung pose.</summary>
    private void OnDisable() { angle = velocity = 0; popStart = -1; Apply(0); }

    /// <summary>True from a pop until it has settled.</summary>
    public bool Popping => popStart >= 0;
    /// <summary>The item's current pop scale (1 at rest).</summary>
    public float Scale => swing != null ? swing.localScale.x : 1;

    /// <summary>Pops the item: a quick swell, then a spring back with a small overshoot. Reduced motion ignores it.</summary>
    public void Pop()
    {
        if (LandingScoreRush.ReducedMotionPreferred || popScale <= 0) return;
        popStart = Time.unscaledTime;
    }

    /// <summary>
    /// Sets the item swinging with an angular speed in degrees per second (positive sends the foot to the right). Pushes add
    /// to the current motion, like a real nudge; reduced motion ignores them.
    /// </summary>
    public void Kick(float degreesPerSecond)
    {
        if (LandingScoreRush.ReducedMotionPreferred) return;
        velocity += degreesPerSecond;
    }

    /// <summary>A pointer brushing in pushes the foot the way it travels; entering from the side pushes away from that side.</summary>
    public void OnPointerEnter(PointerEventData data) { Kick(Brush(data, 1)); }

    /// <summary>A pointer leaving drags the item a little after it.</summary>
    public void OnPointerExit(PointerEventData data) { Kick(Brush(data, leaveKick)); }

    /// <summary>Advances the pendulum (semi-implicit, on the unscaled clock) and adds the draught.</summary>
    private void Update()
    {
        if (swing == null) return;
        if (LandingScoreRush.ReducedMotionPreferred) { if (angle != 0 || velocity != 0 || Angle != 0 || popStart >= 0) { angle = velocity = 0; popStart = -1; Apply(0); } return; }
        float pace = reach > 0 ? Mathf.Sqrt(referenceReach / reach) : 1;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 1 / 20f), w = 2 * Mathf.PI * frequency * pace;
        velocity += (-w * w * angle - 2 * damping * w * velocity) * dt;
        angle += velocity * dt;
        if (Mathf.Abs(angle) > maxAngle) { angle = Mathf.Sign(angle) * maxAngle; velocity *= -.3f; }
        if (Mathf.Abs(angle) < .01f && Mathf.Abs(velocity) < .05f) angle = velocity = 0;
        float idle = idleDegrees * Mathf.Sin(2 * Mathf.PI * ((Time.unscaledTime - startTime) / Mathf.Max(.1f, idlePeriod) + idlePhase));
        Apply(angle + idle);
    }

    /// <summary>The kick for a pointer crossing the item: its horizontal travel since the last frame decides direction and
    /// strength; with no travel known, the side it came from (entering on the left pushes the foot right).</summary>
    private float Brush(PointerEventData data, float share)
    {
        float travel = pointerKnown ? data.position.x - lastPointer.x : 0;
        if (Mathf.Abs(travel) < .5f && swing != null)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(swing, data.position, data.enterEventCamera, out var local);
            travel = local.x <= 0 ? 6 : -6;
        }
        float speed = Mathf.Clamp(Mathf.Abs(travel) / 12f, .5f, 1.6f);
        return Mathf.Sign(travel) * brushKick * speed * share;
    }

    /// <summary>Remembers where the pointer was at the end of the frame, so next frame's brush knows which way it travelled.</summary>
    private void LateUpdate()
    {
        var mouse = UnityEngine.InputSystem.Mouse.current;
        if (mouse == null) return;
        lastPointer = mouse.position.ReadValue(); pointerKnown = true;
    }

    /// <summary>Sets the swing's angle and the pop's scale (an ease-out swell, then an overshooting spring back to 1).</summary>
    private void Apply(float degrees)
    {
        if (swing == null) return;
        swing.localRotation = Quaternion.Euler(0, 0, degrees);
        float scale = 1;
        if (popStart >= 0)
        {
            float t = Time.unscaledTime - popStart;
            if (t < popRise) { float u = t / popRise; scale = 1 + popScale * (1 - (1 - u) * (1 - u)); }
            else if (t < popRise + popSettle)
            {
                // Back ease-in-out from the swell to rest: dips a little below 1 before settling.
                float u = (t - popRise) / popSettle, back = 1.6f;
                float eased = 1 - (1 - u) * (1 - u) * ((back + 1) * (1 - u) - back);
                scale = 1 + popScale * (1 - eased);
            }
            else popStart = -1;
        }
        swing.localScale = new Vector3(scale, scale, 1);
    }
}
