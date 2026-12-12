using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Moves the Landing machine's winch (LandingWinchSetup) with each strike, following the owner's motion study:
/// - Strike: the drum starts turning, the line pulls taut and the sprung guide arm is drawn down a little.
/// - At the damage slam the strike resolves. A hit whips the arm flat at full stretch and lets it spring back; a miss
///   lets the arm go at once and the line falls slack, tightening again slowly; the landing strike hauls the arm flat
///   and holds it there before letting go.
/// - Reduced motion keeps the winch at rest.
/// Presentation only: it reads the strike's result and the score rush's clock, never consumes gameplay randomness or
/// changes time scale, and puts every part back at rest when the motion ends or the phase is hidden.
/// </summary>
public sealed class LandingWinch : MonoBehaviour
{
    public enum Result { Hit, Miss, Landed }

    /// <summary>The winch's moving state: how far the spring has stretched (stage pixels), how far the arm has turned
    /// clockwise (degrees), and how far each line run hangs below straight (stage pixels).</summary>
    public struct Pose
    {
        public float Stretch, Turn, SagDrum, SagBank, SagEyelet;
        public Pose(float stretch, float turn, float drum, float bank, float eyelet) { Stretch = stretch; Turn = turn; SagDrum = drum; SagBank = bank; SagEyelet = eyelet; }
        public static Pose Lerp(Pose a, Pose b, float t) => new Pose(Mathf.LerpUnclamped(a.Stretch, b.Stretch, t), Mathf.LerpUnclamped(a.Turn, b.Turn, t),
            Mathf.LerpUnclamped(a.SagDrum, b.SagDrum, t), Mathf.LerpUnclamped(a.SagBank, b.SagBank, t), Mathf.LerpUnclamped(a.SagEyelet, b.SagEyelet, t));
    }

    // Poses measured from the motion study (its pixels scaled to the stage).
    public static readonly Pose Rest = new Pose(0, 0, 2, 1.5f, 1.5f);
    public static readonly Pose Taut = new Pose(5.7f, 4.2f, 0, 0, 0);
    public static readonly Pose Whip = new Pose(14, 10.8f, 0, 0, 0);
    public static readonly Pose Haul = new Pose(11.8f, 9.3f, 0, 0, 0);
    public static readonly Pose Slack = new Pose(0, 0, 15, 10, 10);
    /// <summary>Seconds: drawing taut, the whip's snap, its spring back (time constant), the hit's line easing back, the
    /// miss's slack falling and recovering (time constant), the landing's hold and release, and how long the drum runs on.</summary>
    public const float TautIn = .13f, Snap = .033f, WhipBack = .19f, HitLineDelay = .2f, HitLineEase = .35f,
        SlackFall = .13f, SlackBack = .3f, HaulHold = .93f, HaulRelease = .13f, DrumRunOn = .7f, HaulDrumRunOn = .27f, Settle = 2.2f;
    private const float SpinFrameSeconds = .045f;

    [SerializeField] private Image drum;
    [SerializeField] private Sprite drumRest;
    [SerializeField] private Sprite[] drumSpin = System.Array.Empty<Sprite>();
    [SerializeField] private RectTransform spring, arm;
    [Tooltip("Drum to lamp bank, lamp bank to guide arm, pulley to eyelet.")]
    [SerializeField] private LandingWinchLine drumLine, bankLine, eyeletLine;
    [Tooltip("The pulley's centre relative to the arm's pivot at rest, in stage pixels with y up.")]
    [SerializeField] private Vector2 pulleyFromPivot = new Vector2(73.5f, 14);
    [Tooltip("Where the bank line meets the arm, relative to the arm's pivot, in stage pixels with y up.")]
    [SerializeField] private Vector2 bankLineFromPivot = new Vector2(-1.5f, -2);

    private Vector2 armRest, drumLineFrom, drumLineTo, bankLineFrom, eyeletTo;
    private float springLength;
    private bool captured, playing, reduced;
    private Result result;
    private double startedAt;
    private float payoutAfter;
    private Pose from;
    private object shown;

    public bool IsPlaying => playing;
    public Pose Current { get; private set; } = Rest;
    public bool DrumTurning { get; private set; }

    /// <summary>Starts the motion for one strike, once: the strike began at <paramref name="started"/> (unscaled seconds) and
    /// its damage slam lands <paramref name="payoutSeconds"/> later. A strike already shown is ignored.</summary>
    public void Begin(object strike, Result outcome, double started, float payoutSeconds, bool reducedMotion)
    {
        if (strike == null || ReferenceEquals(strike, shown)) return;
        Capture(); shown = strike; reduced = reducedMotion;
        if (reduced) { Clear(); return; }
        // A new strike draws taut from wherever the last one left the winch.
        from = Current; result = outcome; startedAt = started; payoutAfter = Mathf.Max(0, payoutSeconds); playing = true;
        Tick();
    }

    /// <summary>Samples the motion on the unscaled clock; settles exactly at rest when it ends.</summary>
    public void Tick()
    {
        if (!playing) return;
        float age = (float)(Time.realtimeSinceStartupAsDouble - startedAt);
        if (age >= payoutAfter + Settle) { Clear(); return; }
        Apply(Sample(result, age, payoutAfter, from, out bool turning), turning, age);
    }

    /// <summary>The winch's pose at <paramref name="age"/> seconds after the strike, for a strike resolving <paramref name="payout"/>
    /// seconds in, drawn taut from <paramref name="start"/>.</summary>
    public static Pose Sample(Result outcome, float age, float payout, Pose start, out bool drumTurning)
    {
        float since = age - payout;
        if (since < 0)
        {
            drumTurning = true;
            return Pose.Lerp(start, Taut, EaseOut(Mathf.Clamp01(age / TautIn)));
        }
        // The pose the slam found the winch in (normally fully taut).
        var held = Pose.Lerp(start, Taut, EaseOut(Mathf.Clamp01(payout / TautIn)));
        switch (outcome)
        {
            case Result.Miss:
            {
                drumTurning = since < DrumRunOn;
                // The arm lets go at once; the line falls slack, then slowly tightens back to its rest hang.
                var arm = Pose.Lerp(held, Rest, Mathf.Clamp01(since / Snap));
                float slack = since < SlackFall ? EaseOut(since / SlackFall) : Mathf.Exp(-(since - SlackFall) / SlackBack);
                var line = since < SlackFall ? Pose.Lerp(held, Slack, slack) : Pose.Lerp(Rest, Slack, slack);
                return new Pose(arm.Stretch, arm.Turn, line.SagDrum, line.SagBank, line.SagEyelet);
            }
            case Result.Landed:
            {
                drumTurning = since < HaulHold + HaulDrumRunOn;
                if (since < Snap) return Pose.Lerp(held, Haul, since / Snap);
                if (since < HaulHold) return Haul;
                return Pose.Lerp(Haul, Rest, EaseIn(Mathf.Clamp01((since - HaulHold) / HaulRelease)));
            }
            default:
            {
                drumTurning = since < DrumRunOn;
                // The arm whips flat, then springs back; the line stays taut a moment, then eases back to its hang.
                var arm = since < Snap ? Pose.Lerp(held, Whip, since / Snap) : Pose.Lerp(Rest, Whip, Mathf.Exp(-(since - Snap) / WhipBack));
                float ease = EaseInOut(Mathf.Clamp01((since - HitLineDelay) / HitLineEase));
                var line = Pose.Lerp(new Pose(0, 0, 0, 0, 0), Rest, ease);
                return new Pose(arm.Stretch, arm.Turn, line.SagDrum, line.SagBank, line.SagEyelet);
            }
        }
    }

    /// <summary>Puts every part back at rest and forgets the strike's motion (not which strike was shown).</summary>
    public void Clear()
    {
        playing = false;
        if (!captured) return;
        Apply(Rest, false, 0);
    }

    /// <summary>Records the rest layout the authored parts were placed in.</summary>
    private void Capture()
    {
        if (captured || arm == null || spring == null) return;
        armRest = arm.anchoredPosition; springLength = spring.rect.width * (1 - spring.pivot.x);
        drumLineFrom = drumLine.From; drumLineTo = drumLine.To; bankLineFrom = bankLine.From; eyeletTo = eyeletLine.To;
        captured = true;
    }

    /// <summary>Writes a pose to the parts: the spring stretches from its anchored end, the arm rides the spring's free end and
    /// turns about its pivot, and each line follows the points it is tied to.</summary>
    private void Apply(Pose pose, bool turning, float age)
    {
        Current = pose; DrumTurning = turning;
        spring.localScale = new Vector3(1 + pose.Stretch / Mathf.Max(1, springLength), 1, 1);
        arm.anchoredPosition = armRest + Vector2.right * pose.Stretch;
        arm.localRotation = Quaternion.Euler(0, 0, -pose.Turn);
        // Lines live in the winch's centred space; the arm's anchored position is from the stage's top-left corner.
        Vector2 pivot = ToWinch(arm.anchoredPosition);
        Vector2 pulley = pivot + (Vector2)(arm.localRotation * pulleyFromPivot);
        drumLine.Set(drumLineFrom, drumLineTo, pose.SagDrum);
        bankLine.Set(bankLineFrom, pivot + bankLineFromPivot, pose.SagBank);
        eyeletLine.Set(pulley, eyeletTo, pose.SagEyelet);
        if (drum != null)
        {
            var sprite = turning && drumSpin.Length > 0 ? drumSpin[(int)(age / SpinFrameSeconds) % drumSpin.Length] : drumRest;
            if (drum.sprite != sprite) drum.sprite = sprite;
        }
    }

    /// <summary>Converts a stage-top-left anchored position into the winch's centred space (the winch fills the stage).</summary>
    private Vector2 ToWinch(Vector2 anchored)
    {
        var rect = ((RectTransform)transform).rect;
        return new Vector2(anchored.x + rect.xMin, anchored.y + rect.yMax);
    }

    private static float EaseOut(float t) => 1 - (1 - t) * (1 - t);
    private static float EaseIn(float t) => t * t;
    private static float EaseInOut(float t) => t * t * (3 - 2 * t);

    private void OnDisable() => Clear();
}
