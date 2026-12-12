using System;
using UnityEngine;

/// <summary>
/// The sound of a big strike boiling over: while the timing tank is full (the strike has delivered at least a third of the
/// creature's Resistance, the same span in which <see cref="LandingTankBubbles"/> releases bubbles) a looping bubble stream
/// plays, swelling as the delivered share grows and fading out as the tank drains at the damage slam. It follows the score
/// presentation's clock, owns one looping voice on the Motion bus beneath the score impacts, never consumes gameplay
/// randomness, and stops at once on mute, finish, interruption and phase exit.
/// </summary>
public sealed class LandingBubbleStreamAudio : MonoBehaviour
{
    [SerializeField] private DeepwaterSoundPlayer sound;
    [SerializeField] private AudioSource stream;
    /// <summary>How much quieter the stream is when the tank has just filled than when the strike has delivered all of the Resistance.</summary>
    public const float RangeDb = 6;
    /// <summary>Seconds (score clock) to swell in once the tank is full and to fade out once it starts to drain.</summary>
    public const float FadeIn = .15f, FadeOut = .25f;
    /// <summary>Seconds of volume smoothing, so a frame hitch or a held contact never steps the level audibly.</summary>
    public const float Slew = .04f;
    private LandingScoreSequence sequence;
    private decimal resistance;
    private float fullAt = -1, drainAt;
    public float FullAt => fullAt;
    public float DrainAt => drainAt;
    public bool IsPlaying => stream != null && stream.isPlaying;
    /// <summary>The level the stream is heading for at the last render, relative to the cue's full level (0 to 1).</summary>
    public float Target { get; private set; }

    /// <summary>
    /// The stream's level relative to its full level (0 to 1) at a moment of the score clock: silent until the tank is full,
    /// then RangeDb below full rising with the delivered share to full at all of the Resistance, fading in over FadeIn and out
    /// over FadeOut from the drain. Silent for a strike that never fills the tank.
    /// </summary>
    public static float Level(LandingScoreSequence sequence, decimal resistance, float fullAt, float drainAt, float elapsed)
    {
        if (sequence == null || fullAt < 0 || elapsed < fullAt || elapsed >= drainAt + FadeOut) return 0;
        float share = LandingTankBubbles.Share(sequence.ValueAt(Mathf.Min(elapsed, drainAt)), resistance);
        float intensity = Mathf.InverseLerp((float)LandingStrikeWater.FullShare, 1, share);
        float swell = Mathf.Clamp01((elapsed - fullAt) / FadeIn), fade = 1 - Mathf.Clamp01((elapsed - drainAt) / FadeOut);
        return DeepwaterSoundPlayer.Gain(-RangeDb * (1 - intensity)) * swell * fade;
    }

    /// <summary>Prepares a new strike's stream: the tank's full and drain moments on the score clock. Silent until rendered.</summary>
    public void Begin(LandingScoreSequence strike, decimal creatureResistance, bool reducedMotion)
    {
        Stop();
        sequence = strike; resistance = creatureResistance;
        fullAt = strike == null ? -1 : LandingStrikeWater.FullAt(strike, creatureResistance, reducedMotion);
        drainAt = strike == null ? 0 : LandingStrikeWater.DrainAt(strike);
        if (fullAt >= drainAt) fullAt = -1;
    }

    /// <summary>Follows the score clock: starts the loop when the tank fills, eases its volume toward the current level, and
    /// stops it once the fade-out is over. Plays nothing while sound is off.</summary>
    public void Render(float elapsed, bool soundOn)
    {
        Target = soundOn && GameAudioPreferences.SoundEnabled && isActiveAndEnabled ? Level(sequence, resistance, fullAt, drainAt, elapsed) : 0;
        if (stream == null) return;
        if (Target <= 0 && (elapsed >= drainAt + FadeOut || !soundOn || !GameAudioPreferences.SoundEnabled)) { Stop(); return; }
        float full = sound != null ? sound.CueGain(DeepwaterSoundCue.BubbleStream) : 0;
        if (Target > 0 && !stream.isPlaying)
        {
            if (stream.clip == null && sound != null) stream.clip = sound.Select(DeepwaterSoundCue.BubbleStream);
            if (stream.clip == null) return;
            stream.volume = 0; stream.time = 0; stream.Play();
        }
        float step = Time.unscaledDeltaTime / Slew;
        stream.volume = Mathf.Clamp01(Mathf.MoveTowards(stream.volume, Target * full, Math.Max(step, 0) * full));
    }

    /// <summary>Silences the stream at once (finish, interruption, mute and phase exit).</summary>
    public void Stop()
    {
        Target = 0;
        if (stream != null) { stream.Stop(); stream.volume = 0; }
    }

    /// <summary>Follows mute changes made by any presentation owner.</summary>
    private void OnEnable() => GameAudioPreferences.SoundChanged += OnSoundChanged;
    /// <summary>Leaves no stream sounding when Landing disappears.</summary>
    private void OnDisable() { GameAudioPreferences.SoundChanged -= OnSoundChanged; Stop(); }
    /// <summary>Stops the stream immediately when sound is switched off.</summary>
    private void OnSoundChanged(bool enabled) { if (!enabled) Stop(); }
}
