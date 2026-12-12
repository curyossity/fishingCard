using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Landing presentation that rewards power and builds pressure.
/// - Trophy size: once a landing strike's points reach the creature's Resistance, the beaten creature card's Resistance bar
///   becomes the overkill strip ("the plaque"): the size from the overkill (CatchSize) counting up with the surplus over a
///   segmented meter that fills toward the size cap, and the catch's length. When the Landed beat starts, before the LANDED yank and slam, each attempt lamp still lit
///   fires a glowing spark in its own colours into the plaque, one after another; the lamp stays put and goes dark as it fires
///   (like a spent attempt), and its share of the quick-catch bonus joins the size on arrival, ending on the catch's final size.
///   It stays through the LANDED beat. Because the size multiplies the catch's value, the plaque's bottom line also shows the
///   value the length adds ("50 CM  +2 VALUE", the gain in gold), and each time that gain grows a gold "+N" rises off the plaque.
/// - Streak: after a successful strike, a STREAK N chip counts the successful strikes in a row while the rig has a streak ability (the Stormjaw Tuna); it punches as it grows.
/// - Last cast: on the final attempt the screen's edges pulse red.
/// Purely presentational: it reads the controller and the score rush's displayed total, runs on the unscaled clock, holds still
/// under reduced motion, and hides and restores everything it owns on a new encounter, an ended expedition or disable.
/// </summary>
public sealed class LandingTension : MonoBehaviour
{
    [Header("Overkill")]
    [SerializeField] private CanvasGroup plaque;
    [SerializeField] private RectTransform plaqueFace;
    [SerializeField] private TMP_Text plaqueCaption, plaqueSize, plaqueLength;
    [SerializeField] private Color flameHot = new Color32(255, 214, 102, 255), flameDeep = new Color32(255, 120, 40, 255);
    [Tooltip("The strip's size meter, left to right: lit segments show how far the size has climbed from ×1 toward its cap.")]
    [SerializeField] private Image[] meterSegments = System.Array.Empty<Image>();
    [SerializeField] private Color meterLit = new Color32(255, 196, 82, 255), meterDim = new Color32(70, 58, 38, 255);
    [Header("Attempt lamps into the size")]
    [Tooltip("Pooled sparks, one per lamp in flight, on a layer above the stage (the lamps themselves never move).")]
    [SerializeField] private Image[] projectiles = System.Array.Empty<Image>();
    [Tooltip("Fading copies following each spark: projectiles.Length × trail length, grouped per spark.")]
    [SerializeField] private Image[] trail = System.Array.Empty<Image>();
    [Tooltip("Spark progress between consecutive trail copies (0..1 of the flight).")]
    [SerializeField, Range(.01f, .3f)] private float trailSpacing = .07f;
    [Tooltip("Reference pixels the projectile's path bows upward at its middle.")]
    [SerializeField] private float projectileArc = 90;
    [SerializeField] private DeepwaterSoundPlayer sound;
    [Header("Value from length")]
    [Tooltip("Pooled \"+N\" numbers that rise off the plaque whenever the catch's length adds value.")]
    [SerializeField] private TMP_Text[] valuePops = System.Array.Empty<TMP_Text>();
    [Tooltip("Reference pixels a value number rises, and how long it lives.")]
    [SerializeField] private float popRise = 44, popSeconds = .8f;
    [Tooltip("Shortest gap between value numbers; gains in between join the next one, so a fast count-up stays readable.")]
    [SerializeField] private float popInterval = .16f;
    [SerializeField] private Color valueGold = new Color32(255, 214, 102, 255);
    [Header("Streak")]
    [SerializeField] private CanvasGroup streak;
    [SerializeField] private TMP_Text streakLabel;
    [Header("Last cast")]
    [SerializeField] private Image vignette;
    [SerializeField, Range(0, 1)] private float vignetteLow = .12f, vignetteHigh = .34f;
    [SerializeField] private LandingScoreRush preferences;
    private long occurrence = -1, revision = -1;
    private int streakCount;
    private float plaqueShownAt = -1, streakPunchAt = -1;
    private Vector3 plaqueRest = Vector3.one, streakRest = Vector3.one;
    private bool captured;
    private int arrivedShown;
    private readonly HashSet<int> spentLamps = new HashSet<int>();
    private float[] popStartedAt = System.Array.Empty<float>();
    private Vector2[] popRest = System.Array.Empty<Vector2>();
    private int poppedBonus, nextPop;
    private float lastPopAt = -1;

    /// <summary>True while the final attempt waits for its strike.</summary>
    public bool LastCast { get; private set; }
    /// <summary>Consecutive successful strikes in the current encounter.</summary>
    public int Streak => streakCount;
    /// <summary>The trophy size shown on the overkill plaque, or 1 when it is hidden.</summary>
    public decimal ShownSize { get; private set; } = 1;
    public bool PlaqueShowing => plaque != null && plaque.alpha > 0;
    /// <summary>The value the catch's length adds at the size on the plaque (0 when it is hidden or adds nothing).</summary>
    public int ShownValueBonus { get; private set; }
    /// <summary>How many "+N" value numbers have risen off the plaque in this landing.</summary>
    public int ValuePopsShown { get; private set; }
    /// <summary>True while a value number is rising off the plaque.</summary>
    public bool ValuePopRising { get { foreach (float at in popStartedAt) if (at >= 0) return true; return false; } }
    private bool Reduced => preferences != null && preferences.ReducedMotion;

    /// <summary>True once a lamp (by its index in the attempt row) has fired its projectile into the size.</summary>
    public bool LampSpent(int index) => spentLamps.Contains(index);
    /// <summary>How many lamp projectiles have reached the plaque.</summary>
    public int LampsArrived => arrivedShown;
    /// <summary>True while any lamp projectile is in flight.</summary>
    public bool ProjectileFlying { get; private set; }

    /// <summary>Updates all three layers from the controller, the strike total currently on screen and the attempt lamps.</summary>
    public void Present(FishingRunController controller, decimal displayedPoints, IReadOnlyList<Image> lamps = null)
    {
        Capture();
        var model = controller.Landing;
        if (occurrence != model.Occurrence) { occurrence = model.Occurrence; revision = -1; streakCount = 0; plaqueShownAt = -1; Hide(); }
        if (revision != model.Revision)
        {
            // Each accepted strike advances the revision once; a success extends the streak and anything else ends it.
            if (revision >= 0 && model.LastScore != null)
            {
                bool success = model.LastScore.Accuracy == LandingAccuracy.Critical || model.LastScore.Accuracy == LandingAccuracy.Hit;
                streakCount = success ? streakCount + 1 : 0;
                if (streakCount >= 1) streakPunchAt = Time.unscaledTime;
            }
            revision = model.Revision;
        }
        bool ended = controller.ExpeditionEndVisible;
        RenderOverkill(controller, model, displayedPoints, ended, lamps);
        RenderStreak(ended, model.StreakMatters);
        LastCast = !ended && controller.RunActive && model.State == LandingChallengeState.Active && model.AttemptsRemaining == 1
            && !controller.LandingFeedbackPending && !controller.LandingRevealPending;
        RenderVignette();
    }

    /// <summary>
    /// The fiery plaque: shown once a landing strike's displayed points reach Resistance. Its size is the overkill alone until the
    /// Landed beat starts; then, before the LANDED yank and slam, each remaining attempt lamp flies in (on the outcome's own clock) and adds its share of the quick-catch
    /// bonus, so the plaque ends on exactly the catch's final size. A skipped or finished beat shows the final size at once.
    /// </summary>
    private void RenderOverkill(FishingRunController controller, LandingChallengeRuntime model, decimal displayed, bool ended, IReadOnlyList<Image> lamps)
    {
        bool landed = !ended && model.State == LandingChallengeState.Succeeded && displayed >= model.Resistance;
        int left = landed ? model.AttemptsRemaining : 0;
        decimal overkillSize = CatchSize.Factor(displayed, model.Resistance);
        bool show = landed && (overkillSize > 1 || left > 0);
        if (!show) { if (plaque != null) plaque.alpha = 0; ShownSize = 1; plaqueShownAt = -1; ResetLamps(); ResetValuePops(); return; }
        if (plaqueShownAt < 0) plaqueShownAt = Time.unscaledTime;
        // The lamps fly on the LANDED beat's clock; before it they wait, and once it is over (or skipped) all of them are in.
        var timing = controller.LandingOutcomeTiming;
        bool beat = controller.LandingOutcomePending && controller.LandingOutcome == LandingOutcomeKind.Landed;
        bool before = controller.LandingFeedbackPending || beat && Time.realtimeSinceStartupAsDouble < controller.LandingOutcomeStartedAt;
        float age = beat ? (float)(Time.realtimeSinceStartupAsDouble - controller.LandingOutcomeStartedAt) : float.PositiveInfinity;
        int arrived = before ? 0 : beat ? timing.LampsArrived(age) : left;
        decimal perLamp = left > 0 ? CatchSize.QuickCatchWeight * CatchSize.QuickShare(left, model.InitialAttempts) / left : 0;
        decimal size = System.Math.Min(CatchSize.Maximum, overkillSize + perLamp * arrived);
        if (arrived > arrivedShown)
        {
            // Each arrival ticks a little higher, like the score tally, and punches the plaque.
            if (sound != null && beat) sound.Play(DeepwaterSoundCue.Preview, Mathf.Min(1.6f, 1.1f + arrivedShown * .12f), -2);
            plaqueShownAt = Time.unscaledTime;
        }
        arrivedShown = arrived;
        RenderProjectiles(lamps, left, beat && !before ? age : before ? -1 : float.PositiveInfinity, timing);
        ShownSize = size;
        plaque.alpha = 1;
        plaqueCaption.text = overkillSize > 1 ? "OVERKILL" : "QUICK CATCH";
        plaqueSize.text = CatchSize.Multiplier(size);
        RenderMeter(size);
        int length = CatchSize.LengthCm(controller.CurrentEncounter, size);
        // The size multiplies the copy's value (at its catch depth); the gain is shown in gold beside the length that earned it.
        int bonus = CatchSize.LengthBonus(controller.CurrentEncounter != null ? controller.CurrentEncounter.Value : 0, size, controller.PendingCatchDepthFactor);
        ShownValueBonus = bonus;
        plaqueLength.text = bonus > 0
            ? (length > 0 ? length + " CM" : "TROPHY") + "  <color=#" + ColorUtility.ToHtmlStringRGB(valueGold) + ">+" + bonus + " VALUE</color>"
            : length > 0 ? "TROPHY " + length + " CM" : "TROPHY SIZE";
        RenderValuePops(bonus);
        float punchAge = Time.unscaledTime - plaqueShownAt;
        bool reduced = Reduced;
        // The size flickers between flame tones like an ember; the plaque punches in as it appears and on each lamp arrival.
        float flicker = reduced ? .5f : .5f + .5f * Mathf.Sin(Time.unscaledTime * 17) * Mathf.Sin(Time.unscaledTime * 6.3f + 1);
        plaqueSize.color = Color.Lerp(flameDeep, flameHot, flicker);
        plaqueFace.localScale = plaqueRest * (reduced ? 1 : TackleHaulCount.Punch(punchAge, .3f, .35f));
    }

    /// <summary>Lights the meter's segments in proportion to how far the size has climbed from ×1 toward the size cap.</summary>
    private void RenderMeter(decimal size)
    {
        if (meterSegments.Length == 0) return;
        float share = Mathf.Clamp01((float)((size - 1) / (CatchSize.Maximum - 1)));
        int lit = size > 1 ? Mathf.Max(1, Mathf.CeilToInt(share * meterSegments.Length - .001f)) : 0;
        for (int i = 0; i < meterSegments.Length; i++) if (meterSegments[i] != null) meterSegments[i].color = i < lit ? meterLit : meterDim;
    }

    /// <summary>
    /// The lamp sparks: the rightmost lit lamp fires first. Each spark leaves its lamp (which goes dark, like a spent attempt) and
    /// arcs into the plaque with a short fading trail. Under reduced motion nothing flies; the lamps still go dark on the same beats.
    /// </summary>
    private void RenderProjectiles(IReadOnlyList<Image> lamps, int left, float age, LandingOutcomeTiming timing)
    {
        ProjectileFlying = false;
        bool reduced = Reduced;
        int count = lamps == null ? 0 : Mathf.Min(left, lamps.Count);
        for (int k = 0; k < projectiles.Length; k++)
        {
            var projectile = projectiles[k];
            if (projectile == null) continue;
            int lamp = count - 1 - k;
            if (k >= count || lamp < 0) { projectile.enabled = false; Trail(k, -1, Vector2.zero, Vector2.zero, 0); continue; }
            float launch = timing.LampLaunchAt(k), arrive = timing.LampArriveAt(k);
            if (age >= launch) spentLamps.Add(lamp); else spentLamps.Remove(lamp);
            bool flying = !reduced && age >= launch && age < arrive;
            projectile.enabled = flying;
            if (!flying) { Trail(k, -1, Vector2.zero, Vector2.zero, 0); continue; }
            ProjectileFlying = true;
            var layer = (RectTransform)projectile.rectTransform.parent;
            Vector2 from = layer.InverseTransformPoint(lamps[lamp].rectTransform.TransformPoint(lamps[lamp].rectTransform.rect.center));
            Vector2 to = layer.InverseTransformPoint(plaqueFace.TransformPoint(plaqueFace.rect.center));
            float u = Mathf.Clamp01((age - launch) / (arrive - launch));
            projectile.rectTransform.anchoredPosition = Path(from, to, u);
            float scale = 1 + .3f * Mathf.Sin(Mathf.PI * u);
            projectile.rectTransform.localScale = new Vector3(scale, scale, 1);
            Trail(k, u, from, to, scale);
        }
    }

    /// <summary>A spark's position along its bowed path at flight progress u (eased in and out).</summary>
    private Vector2 Path(Vector2 from, Vector2 to, float u)
    {
        float eased = u * u * (3 - 2 * u);
        return Vector2.Lerp(from, to, eased) + Vector2.up * projectileArc * Mathf.Sin(Mathf.PI * u);
    }

    /// <summary>Places a spark's trail behind it on its own path, each copy smaller and fainter; a negative u hides the trail.</summary>
    private void Trail(int spark, float u, Vector2 from, Vector2 to, float scale)
    {
        int length = projectiles.Length == 0 ? 0 : trail.Length / projectiles.Length;
        for (int j = 0; j < length; j++)
        {
            var ghost = trail[spark * length + j];
            if (ghost == null) continue;
            float at = u - (j + 1) * trailSpacing;
            ghost.enabled = u >= 0 && at > 0;
            if (!ghost.enabled) continue;
            ghost.rectTransform.anchoredPosition = Path(from, to, at);
            float fade = 1 - (j + 1f) / (length + 1);
            ghost.rectTransform.localScale = Vector3.one * (scale * (.45f + .45f * fade));
            var color = ghost.color; color.a = .65f * fade; ghost.color = color;
        }
    }

    /// <summary>
    /// The gold "+N" numbers: whenever the value the length adds has grown (and the last number is at least popInterval old), a
    /// pooled number carrying the new gain rises off the plaque and fades. Under reduced motion none rise; the plaque line still
    /// shows the gain.
    /// </summary>
    private void RenderValuePops(int bonus)
    {
        float now = Time.unscaledTime;
        if (bonus > poppedBonus && (lastPopAt < 0 || now - lastPopAt >= popInterval))
        {
            if (!Reduced && valuePops.Length > 0)
            {
                int slot = nextPop; nextPop = (nextPop + 1) % valuePops.Length;
                var pop = valuePops[slot];
                if (pop != null) { pop.text = "+" + (bonus - poppedBonus); pop.enabled = true; popStartedAt[slot] = now; ValuePopsShown++; }
            }
            poppedBonus = bonus; lastPopAt = now;
        }
        for (int i = 0; i < valuePops.Length; i++)
        {
            var pop = valuePops[i];
            if (pop == null || popStartedAt[i] < 0) continue;
            float u = (now - popStartedAt[i]) / popSeconds;
            if (u >= 1 || Reduced) { RestorePop(i); continue; }
            float eased = 1 - (1 - u) * (1 - u);
            pop.rectTransform.anchoredPosition = popRest[i] + Vector2.up * popRise * eased;
            float scale = TackleHaulCount.Punch(now - popStartedAt[i], .2f, .4f);
            pop.rectTransform.localScale = new Vector3(scale, scale, 1);
            var color = valueGold; color.a = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, 1, u)); pop.color = color;
        }
    }

    /// <summary>Hides one value number and puts it back at its resting place and scale.</summary>
    private void RestorePop(int i)
    {
        var pop = valuePops[i]; popStartedAt[i] = -1;
        if (pop == null) return;
        pop.enabled = false; pop.rectTransform.anchoredPosition = popRest[i]; pop.rectTransform.localScale = Vector3.one;
    }

    /// <summary>Hides every value number and forgets the gain already announced.</summary>
    private void ResetValuePops()
    {
        for (int i = 0; i < popStartedAt.Length; i++) RestorePop(i);
        poppedBonus = 0; nextPop = 0; lastPopAt = -1; ShownValueBonus = 0; ValuePopsShown = 0;
    }

    /// <summary>Forgets spent lamps and hides every projectile.</summary>
    private void ResetLamps()
    {
        spentLamps.Clear(); arrivedShown = 0; ProjectileFlying = false;
        foreach (var projectile in projectiles) if (projectile != null) projectile.enabled = false;
        foreach (var ghost in trail) if (ghost != null) ghost.enabled = false;
    }

    /// <summary>The STREAK N chip: counts successful strikes in a row, visible from one success only while something in the
    /// encounter grows with the streak (the Stormjaw Tuna's Frenzy), punching each time it grows. Otherwise it stays hidden.</summary>
    private void RenderStreak(bool ended, bool matters)
    {
        if (streak == null) return;
        bool show = !ended && matters && streakCount >= 1;
        streak.alpha = show ? 1 : 0;
        if (!show) { streak.transform.localScale = streakRest; return; }
        streakLabel.text = "STREAK " + streakCount;
        float age = streakPunchAt < 0 ? 1 : Time.unscaledTime - streakPunchAt;
        streak.transform.localScale = streakRest * (Reduced ? 1 : TackleHaulCount.Punch(age, .26f, .3f));
    }

    /// <summary>The red edge pulse of the final attempt (steady under reduced motion).</summary>
    private void RenderVignette()
    {
        if (vignette == null) return;
        var color = vignette.color;
        color.a = !LastCast ? 0 : Reduced ? (vignetteLow + vignetteHigh) * .5f
            : Mathf.Lerp(vignetteLow, vignetteHigh, .5f + .5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 1.6f));
        vignette.color = color;
    }

    private void Capture()
    {
        if (captured) return;
        if (plaqueFace != null) plaqueRest = plaqueFace.localScale;
        if (streak != null) streakRest = streak.transform.localScale;
        popStartedAt = new float[valuePops.Length]; popRest = new Vector2[valuePops.Length];
        for (int i = 0; i < valuePops.Length; i++) { popStartedAt[i] = -1; if (valuePops[i] != null) popRest[i] = valuePops[i].rectTransform.anchoredPosition; }
        captured = true;
    }

    /// <summary>Hides every layer and restores its resting scale.</summary>
    private void Hide()
    {
        if (plaque != null) plaque.alpha = 0;
        if (plaqueFace != null && captured) plaqueFace.localScale = plaqueRest;
        if (streak != null) { streak.alpha = 0; if (captured) streak.transform.localScale = streakRest; }
        if (vignette != null) { var color = vignette.color; color.a = 0; vignette.color = color; }
        ShownSize = 1; LastCast = false; ResetLamps(); ResetValuePops();
    }

    /// <summary>Never leaves a plaque, chip or red edge behind when the Landing phase disappears.</summary>
    private void OnDisable() { Hide(); occurrence = revision = -1; streakCount = 0; plaqueShownAt = streakPunchAt = -1; }
}
