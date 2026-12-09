using UnityEngine;

/// <summary>
/// Plays the one background music loop under every screen of the Harbor flow (shop, Black Market, map, Landing, Build). It lives on
/// the Harbor flow's root, which stays active for the whole session, so phase changes never restart or interrupt the track. The
/// shared sound preference pauses it at once and resumes it where it stopped; it never reads gameplay state or randomness.
/// </summary>
public sealed class DeepwaterMusicPlayer : MonoBehaviour
{
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip track;
    [SerializeField, Range(-40, 0)] private float volumeDb = -14;
    [SerializeField, Min(0)] private float fadeInSeconds = 2;
    [SerializeField, Min(0)] private float resumeFadeSeconds = .5f;
    private float fade = 1, fadeRate;

    public AudioSource Source => source;
    public AudioClip Track => track;
    public float VolumeDb => volumeDb;
    /// <summary>How many times the track started from its beginning; resuming after the sound toggle does not count.</summary>
    public int StartCount { get; private set; }
    public bool Playing => source != null && source.isPlaying;

    /// <summary>Starts the loop when the flow appears, unless the player turned sound off.</summary>
    private void OnEnable()
    {
        GameAudioPreferences.SoundChanged += OnSoundChanged;
        if (GameAudioPreferences.SoundEnabled) Begin();
    }

    /// <summary>Leaves no music sounding once the flow is gone.</summary>
    private void OnDisable()
    {
        GameAudioPreferences.SoundChanged -= OnSoundChanged;
        if (source != null) source.Stop();
    }

    /// <summary>Pauses the loop at once with the sound toggle and resumes it from the same place, never from the top.</summary>
    private void OnSoundChanged(bool enabled)
    {
        if (source == null || track == null) return;
        if (!enabled) { source.Pause(); return; }
        if (source.time > 0 || source.timeSamples > 0) { FadeFrom(resumeFadeSeconds); source.UnPause(); }
        else Begin();
    }

    /// <summary>Starts the track from its beginning with a gentle fade so the first screen does not open on a hard downbeat.</summary>
    private void Begin()
    {
        if (source == null || track == null || source.isPlaying) return;
        source.clip = track; source.loop = true; source.timeSamples = 0;
        FadeFrom(fadeInSeconds); source.Play(); StartCount++;
    }

    /// <summary>Raises the volume from silence over real (unscaled) time, independent of any gameplay clock.</summary>
    private void FadeFrom(float seconds)
    {
        fade = seconds > 0 ? 0 : 1; fadeRate = seconds > 0 ? 1 / seconds : 0;
        Apply();
    }

    /// <summary>Advances the fade on unscaled time.</summary>
    private void Update()
    {
        if (fade >= 1 || source == null) return;
        fade = Mathf.Min(1, fade + fadeRate * Time.unscaledDeltaTime);
        Apply();
    }

    /// <summary>Converts the authored level to linear gain only at the AudioSource boundary.</summary>
    private void Apply() { if (source != null) source.volume = DeepwaterSoundPlayer.Gain(volumeDb) * fade; }
}
