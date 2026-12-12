using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;

/// <summary>Stages a frozen strike into a readable score, weighted card collisions, musical steps and accumulated progress.</summary>
public sealed class LandingScoreRush : MonoBehaviour
{
    [SerializeField] private DeepwaterSoundPlayer sound;
    [SerializeField] private CanvasGroup readout;
    [SerializeField] private TMP_Text value, operation, caption;
    [SerializeField] private TMP_Text[] coveredLabels;
    [SerializeField] private UnityEngine.UI.Image glow;
    [SerializeField] private LandingScoringPortrait scoringPortrait;
    [SerializeField] private LandingCardCollision collision;
    [SerializeField] private LandingWaterImpact waterImpact;
    [SerializeField] private LandingStrikeWater strikeWater;
    [SerializeField] private LandingTankBubbles bubbles;
    [SerializeField] private LandingBubbleStreamAudio bubbleSound;
    [SerializeField] private LandingImpactCamera impactCamera;
    [SerializeField] private RectTransform machine, totalLabel;
    [SerializeField] private LandingRushGraphic particles;
    [SerializeField] private LandingStrikeFeedback feedback;
    [SerializeField] private LandingStrikeContact strikeContact;
    [SerializeField] private LandingCriticalMarker criticalMarker;
    [SerializeField] private LandingDamageFeedback damage;
    [SerializeField] private LandingDamageNumbers numbers;
    // Serialized aliases retain older prefab/review compatibility; SoundEvents select active takes from the library.
    [SerializeField, HideInInspector] private AudioSource[] voices;
    [SerializeField, HideInInspector] private AudioClip hit, addition, multiplier, payoutSmall, payoutBig, miss;
    [SerializeField, HideInInspector] private AudioClip windup;
    [SerializeField] private UnityEngine.UI.Toggle soundToggle, reducedMotionToggle;
    private const string MotionKey = "Deepwater.Landing.ReducedMotion";
    private LandingStrikeReceipt receipt;
    private LandingScoreSequence sequence;
    private LandingImpactTiming timing;
    private double started, dspStarted;
    private int shownStep = -1;
    private bool running;
    private Vector2 machineRest;
    private Vector3 totalRest;
    private Vector3 operationRest = Vector3.one;
    public readonly struct SoundEvent
    {
        public readonly float Time, Pitch, Gain;
        public readonly AudioClip Clip;
        public readonly DeepwaterSoundCue Cue;
        /// <summary>Freezes one sound's timing and mix for runtime playback and reproducible review exports.</summary>
        public SoundEvent(float time, AudioClip clip, float pitch, float gain, DeepwaterSoundCue cue = DeepwaterSoundCue.Addition) { Time = time; Clip = clip; Pitch = pitch; Gain = gain; Cue = cue; }
    }
    private readonly List<SoundEvent> soundEvents = new List<SoundEvent>();
    private int soundCursor;
    public IReadOnlyList<SoundEvent> SoundEvents => soundEvents.AsReadOnly();
    private static readonly string[] Suffixes = { "M", "B", "T", "Q" };
    public bool IsPlaying => running;
    /// <summary>What the Strike card is ramming with right now (HIT, CRITICAL, STREAK or MISS); null while no strike is presented.</summary>
    public string CurrentStrikeCaption => running && receipt?.Score != null && shownStep >= 0 && shownStep < sequence.Steps.Count
        ? StrikeCaption(receipt.Score, sequence.Steps[shownStep]) : null;
    public LandingScoreSequence Sequence => sequence;
    public LandingImpactTiming Timing => timing;
    /// <summary>When the current strike's motion began (unscaled seconds).</summary>
    public double StartedAt => started;
    /// <summary>Real seconds from the strike to its damage slam (when it resolves on the creature).</summary>
    public float PayoutSeconds => timing == null || sequence == null ? 0 : timing.ToReal(sequence.PayoutAt);
    public decimal DisplayedTotal { get; private set; }
    public decimal DisplayedStrike { get; private set; }
    public bool ReducedMotion => reducedMotionToggle != null && reducedMotionToggle.isOn;
    /// <summary>The saved reduced-motion choice, for presentation owners outside Landing (phase transitions).</summary>
    public static bool ReducedMotionPreferred => PlayerPrefs.GetInt(MotionKey, 0) != 0;

    /// <summary>Loads only user presentation preferences and retains authored transform baselines.</summary>
    private void Awake()
    {
        machineRest = machine.anchoredPosition; totalRest = totalLabel.localScale; operationRest = operation.rectTransform.localScale;
        soundToggle.SetIsOnWithoutNotify(GameAudioPreferences.SoundEnabled);
        reducedMotionToggle.SetIsOnWithoutNotify(PlayerPrefs.GetInt(MotionKey, 0) != 0);
        soundToggle.onValueChanged.AddListener(SetSound); reducedMotionToggle.onValueChanged.AddListener(SetReducedMotion);
    }
    /// <summary>Reflects a sound preference changed in Discover since Landing last appeared.</summary>
    private void OnEnable() { if (soundToggle != null) soundToggle.SetIsOnWithoutNotify(GameAudioPreferences.SoundEnabled); }
    /// <summary>Persists a deliberate sound choice, stopping tails immediately when muted.</summary>
    private void SetSound(bool active) { GameAudioPreferences.SetSoundEnabled(active); if (!active) StopVoices(); }
    /// <summary>Persists reduced motion and immediately restores moved visuals.</summary>
    private void SetReducedMotion(bool active) { PlayerPrefs.SetInt(MotionKey, active ? 1 : 0); PlayerPrefs.Save(); if (active) RestoreMotion(); }
    /// <summary>Stops owned sound and restores every transformed visual when the phase disappears.</summary>
    private void OnDisable() { Finish(); receipt = null; }

    /// <summary>Starts once per receipt; refreshing or inspecting the score cannot replay audio or animation.</summary>
    public void Present(LandingStrikeReceipt strike, IReadOnlyList<TackleRigCardView> rigCards, bool animate)
    {
        if (ReferenceEquals(receipt, strike)) return;
        Finish(); receipt = strike;
        if (strike?.Score == null || !animate) return;
        sound.StopAll();
        scoringPortrait.CaptureEncounter(); collision.Begin(); impactCamera.Begin(collision.ContactDistance); waterImpact.Begin();
        sequence = new LandingScoreSequence(strike.Score); started = Time.realtimeSinceStartupAsDouble; dspStarted = AudioSettings.dspTime;
        timing = new LandingImpactTiming(sequence);
        if (numbers != null) numbers.Begin(sequence);
        if (bubbles != null) bubbles.Begin(sequence, strike.Resistance, ReducedMotion, strike.Score.Points.GetHashCode() ^ strike.Resistance.GetHashCode() ^ strike.PointsBefore.GetHashCode());
        // The bubble stream follows the tank being full, so it plays with reduced motion too (when no bubbles are drawn).
        if (bubbleSound != null) bubbleSound.Begin(sequence, strike.Resistance, ReducedMotion);
        if (strikeContact != null) strikeContact.Clear();
        soundEvents.Clear(); soundCursor = 0;
        bool missed = strike.Score.Accuracy == LandingAccuracy.Miss;
        AddSound(0, missed ? DeepwaterSoundCue.Miss : DeepwaterSoundCue.Strike);
        // A critical is heard the moment it happens: the float plunking into the water as the CRITICAL plate flips up.
        if (strike.Score.Accuracy == LandingAccuracy.Critical) AddSound(0, DeepwaterSoundCue.Critical);
        for (int i = 0; i < sequence.Steps.Count; i++)
        {
            var item = sequence.Steps[i];
            if (i == 0)
            {
                // The Strike card's own ram: the same card body-check family as the rig rams.
                if (!missed) AddContact(item.ImpactAt, DeepwaterSoundCue.Good);
                continue;
            }
            float flight = timing.ToReal(item.ImpactAt) - timing.ToReal(item.LaunchAt);
            float travelPitch = Mathf.Clamp(sound.Library.Find(DeepwaterSoundCue.Travel).Takes[0].length / flight, .5f, 2);
            AddSound(item.LaunchAt, DeepwaterSoundCue.Travel, travelPitch);
            if (item.SourceId == LandingScoreSequence.CriticalSourceId)
            {
                // The critical hit's final ram: the slap with its charged accent ("Perfect" take).
                AddContact(item.ImpactAt, DeepwaterSoundCue.Perfect);
                continue;
            }
            var impactCue = item.Multiply ? DeepwaterSoundCue.Multiplier : DeepwaterSoundCue.Addition;
            AddContact(item.ImpactAt, impactCue, LandingScoreSequence.NotePitch(i - 1), sequence.Intensity * sound.CueIntensityGainDb(impactCue));
        }
        if (strike.Score.Points > 0)
        {
            AddSound(sequence.PayoutAt, sequence.Tier == 2 ? DeepwaterSoundCue.PayoutBig : sequence.Tier == 1 ? DeepwaterSoundCue.PayoutMedium : DeepwaterSoundCue.PayoutSmall);
            // The damage slam: its air swell is the number's drop, and its contact meets the payout (hurt reaction, bar drain).
            AddContact(sequence.PayoutAt, DeepwaterSoundCue.SlamImpact);
            // The Resistance drain (a beat after the slam, see LandingHealthTrail.Delay) is deliberately silent for now.
        }
        soundEvents.Sort((a,b) => a.Time.CompareTo(b.Time));
        shownStep = -1; running = true; DisplayedTotal = strike.PointsBefore;
        readout.gameObject.SetActive(true); readout.alpha = 1;
        foreach (var label in coveredLabels) label.gameObject.SetActive(false);
        Render(0);
    }
    /// <summary>Renders score motion on an unscaled clock; model values are never assigned here.</summary>
    public void Tick()
    {
        if (!running) return;
        float elapsed = (float)(Time.realtimeSinceStartupAsDouble - started);
        Render(timing.ToSequence(elapsed));
        if (elapsed >= timing.Duration) Finish();
    }
    /// <summary>Names what the Strike card is ramming with: the strike itself is always HIT (even when critical), its critical
    /// multiplier CRITICAL and its streak multiplier STREAK; rig creatures' steps keep the strike's HIT, and a Miss reads MISS.</summary>
    public static string StrikeCaption(LandingScore score, LandingScoreSequence.Step step)
    {
        if (score.Accuracy == LandingAccuracy.Miss) return "MISS";
        return step.SourceId == LandingScoreSequence.CriticalSourceId ? "CRITICAL"
            : step.SourceId == LandingScoreSequence.StreakSourceId ? "STREAK" : "HIT";
    }

    /// <summary>Samples canonical score motion and the impact camera while scheduling sound against mapped wall deadlines.</summary>
    private void Render(float elapsed)
    {
        float realElapsed = timing.ToReal(elapsed);
        var handoff = LandingCardHandoff.Sample(sequence, elapsed);
        bool payout = elapsed >= sequence.PayoutAt;
        int visible = handoff.VisibleStep;
        if (visible != shownStep)
        {
            shownStep = visible; var face = sequence.Steps[visible];
            bool critical = face.SourceId == LandingScoreSequence.CriticalSourceId;
            if (LandingScoreSequence.FromStrike(face)) scoringPortrait.RestoreEncounter();
            else scoringPortrait.ShowContributors(receipt.Members.Where(m => face.SourceIds.Contains(m.InstanceId)).ToArray());
            operation.text = visible == 0 ? "" : critical ? "CRIT ×" + FormatMultiplier(face.Amount)
                : face.SourceId == LandingScoreSequence.StreakSourceId ? "STREAK ×" + FormatMultiplier(face.Amount)
                : face.Multiply ? "×" + FormatMultiplier(face.Amount) : "+" + Format(face.Amount);
            operation.color = face.Multiply ? new Color32(167, 220, 194, 255) : new Color32(240, 205, 133, 255);
        }
        float handoffAlpha = LandingCardHandoff.CaptionOpacity(handoff.Progress);
        scoringPortrait.SetHandoffOpacity(handoffAlpha); operation.alpha = handoffAlpha;
        // Small look-ahead uses the audio clock for arrivals; a stalled frame never sprays overdue notes.
        while (soundCursor < soundEvents.Count && soundEvents[soundCursor].Time <= realElapsed + .10f)
        {
            var cue = soundEvents[soundCursor++];
            if (realElapsed - cue.Time < .08f && soundToggle.isOn)
                sound.PlayFrozen(cue.Cue, cue.Clip, cue.Pitch, cue.Gain, dspStarted + cue.Time);
        }
        float payoutAge = elapsed - sequence.PayoutAt;
        // The Resistance bar's red fill follows this eased transfer (see LandingHealthTrail).
        float eased = payout ? LandingHealthTrail.Red(payoutAge, sequence.Intensity) : 0;
        DisplayedTotal = eased >= 1 ? receipt.PointsAfter : receipt.PointsBefore + (receipt.PointsAfter - receipt.PointsBefore) * (decimal)eased;
        DisplayedStrike = payout ? receipt.Score.Points : sequence.ValueAt(elapsed);

        value.text = Format(DisplayedStrike);
        caption.text = payout ? (receipt.Score.Points == 0 ? "MISS" : "LANDING POINTS") : StrikeCaption(receipt.Score, sequence.Steps[visible]);
        if (payout) operation.text = "+" + Format(receipt.Score.Points);
        readout.alpha = payout ? 1 - Mathf.Clamp01((payoutAge - .3f) / .24f) : 1;
        feedback.SetScoreSources(payout || LandingScoreSequence.FromStrike(sequence.Steps[visible]) ? null : sequence.Steps[visible].SourceIds, 0);
        feedback.SetScoringFocus(!payout);
        value.rectTransform.localScale = Vector3.one;
        scoringPortrait.SetPulse(0); operation.rectTransform.localScale = operationRest; totalLabel.localScale = totalRest;
        machine.anchoredPosition = machineRest; glow.color = Color.clear;
        collision.Render(sequence, timing, elapsed, ReducedMotion);
        if (criticalMarker != null) criticalMarker.Render(receipt, realElapsed, ReducedMotion);
        if (damage != null) damage.Render(sequence, receipt, elapsed, ReducedMotion);
        waterImpact.Render(sequence, elapsed, ReducedMotion);
        // After the water layer, so the slam owns its own number's scale.
        if (numbers != null) numbers.Render(sequence, elapsed, ReducedMotion);
        strikeWater.Render(sequence, receipt.Resistance, elapsed, ReducedMotion);
        if (bubbles != null) bubbles.Render(elapsed);
        if (bubbleSound != null) bubbleSound.Render(elapsed, soundToggle.isOn);
        impactCamera.Render(sequence, timing, elapsed, collision.ScreenShakeOffset, ReducedMotion);
    }
    /// <summary>Freezes the authored take and gain so runtime and review exports share one exact audio schedule.</summary>
    private void AddSound(float at, DeepwaterSoundCue cue, float pitch = 1, float decibels = 0)
    {
        soundEvents.Add(new SoundEvent(timing.ToReal(at), sound.Select(cue), sound.CuePitch(cue, pitch), sound.CueGain(cue, decibels), cue));
    }
    /// <summary>Like <see cref="AddSound"/>, but starts the take early so its measured contact (ImpactAt, at its playback pitch) meets the visible impact at <paramref name="at"/>.</summary>
    private void AddContact(float at, DeepwaterSoundCue cue, float pitch = 1, float decibels = 0)
    {
        float played = sound.CuePitch(cue, pitch);
        float start = Mathf.Max(0, timing.ToReal(at) - sound.CueImpactAt(cue) / played);
        soundEvents.Add(new SoundEvent(start, sound.Select(cue), played, sound.CueGain(cue, decibels), cue));
    }
    /// <summary>Restores all authored motion targets while leaving the settled score intact.</summary>
    private void RestoreMotion() { if (impactCamera != null) impactCamera.ResetMotion(); if (waterImpact != null) waterImpact.ResetVisuals(); if (collision != null) collision.ResetMotion(); if (machine != null) machine.anchoredPosition = machineRest; if (totalLabel != null) totalLabel.localScale = totalRest; if (value != null) value.rectTransform.localScale = Vector3.one; if (operation != null) operation.rectTransform.localScale = operationRest; if (scoringPortrait != null) scoringPortrait.SetPulse(0); }
    /// <summary>Cancels pending voices without affecting any other game sound.</summary>
    private void StopVoices() { if (sound != null) sound.StopAll(); if (bubbleSound != null) bubbleSound.Stop(); }
    /// <summary>Leaves no light, transform or sound behind when a score finishes or is interrupted.</summary>
    public void Finish()
    {
        bool wasRunning = running; running = false; if (receipt != null) DisplayedTotal = receipt.PointsAfter;
        if (strikeContact != null) strikeContact.Clear();
        if (criticalMarker != null) criticalMarker.Clear();
        RestoreMotion(); if (wasRunning) StopVoices();
        if (bubbleSound != null) bubbleSound.Stop();
        if (collision != null) collision.Clear();
        if (damage != null) damage.Clear();
        if (numbers != null) numbers.Clear();
        if (waterImpact != null) waterImpact.Clear();
        if (strikeWater != null) strikeWater.Clear();
        if (bubbles != null) bubbles.Clear();
        if (impactCamera != null) impactCamera.Clear();
        if (operation != null) operation.alpha = 1;
        if (scoringPortrait != null) scoringPortrait.EndEncounter();
        if (feedback != null) { feedback.SetScoreSources(null, 0); feedback.SetScoringFocus(false); }
        if (readout != null) readout.gameObject.SetActive(false);
        if (coveredLabels != null) foreach (var label in coveredLabels) if (label != null) label.gameObject.SetActive(true);
        if (particles != null) particles.Render(Vector3.zero, Vector3.zero, 0, 0, 0);
    }
    /// <summary>Rounds displayed point totals upward to a whole point without changing the resolved score.</summary>
    public static string Format(decimal number) => Abbreviate(decimal.Ceiling(number));

    /// <summary>Preserves fractional factors so a multiplier such as 1.2 never displays as 2.</summary>
    public static string FormatMultiplier(decimal number) => Abbreviate(number);

    /// <summary>Keeps large values readable using the existing compact suffixes.</summary>
    private static string Abbreviate(decimal number)
    {
        if (number < 1000000) return number.ToString("0.##", CultureInfo.InvariantCulture);
        decimal divisor = 1000000;
        foreach (string suffix in Suffixes) { if (number / divisor < 1000) return (number / divisor).ToString("0.##", CultureInfo.InvariantCulture) + suffix; divisor *= 1000; }
        return number.ToString("0.##E+0", CultureInfo.InvariantCulture);
    }
}
