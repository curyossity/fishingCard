using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Names presentation events; none of these cues evaluates a gameplay rule or awards a reward.</summary>
public enum DeepwaterSoundCue
{
    // Values are explicit because cue definitions and callers serialize the number.
    Preview = 2, Reveal = 13, Strike = 14, Good = 15, Perfect = 16, Miss = 17, Addition = 18, Multiplier = 19,
    Travel = 20, PayoutSmall = 21, PayoutMedium = 22, PayoutBig = 23, Failure = 24, BuildTravel = 25, Attach = 26, Upgrade = 27,
    ShutterClose = 28, ShutterOpen = 29, Stamp = 30, Landed = 31, SlamImpact = 32, HealthDrain = 33,
    // The float plunking in as the CRITICAL plate flips up.
    Critical = 34,
    // The looping bubble stream while a big strike keeps the timing tank full.
    BubbleStream = 35
}

/// <summary>Separates quiet decisions, moving apparatus and foreground score resolution in the mix.</summary>
public enum DeepwaterSoundBus { Interface, Motion, Score }

/// <summary>Editable cue identity and mix; take order belongs to each player, never to this shared asset.</summary>
[CreateAssetMenu(menuName = "Deepwater/Audio/Sound Library")]
public sealed class DeepwaterSoundLibrary : ScriptableObject
{
    [Serializable]
    public sealed class Definition
    {
        public DeepwaterSoundCue Cue;
        public AudioClip[] Takes = Array.Empty<AudioClip>();
        [Range(-60, 0)] public float GainDb = -12;
        public DeepwaterSoundBus Bus;
        [Range(0, 256)] public int Priority = 100;
        [Min(0)] public float Cooldown;
        [Range(0, 1)] public float PitchGrowth = 1;
        [Range(0, 3)] public float IntensityGainDb = 1.5f;
        /// <summary>Seconds from a take's start to its contact (loudest moment); callers schedule this onto the visible contact.</summary>
        [Min(0)] public float ImpactAt;
    }

    [SerializeField] private Definition[] cues = Array.Empty<Definition>();
    public IReadOnlyList<Definition> Definitions => Array.AsReadOnly(cues);

    /// <summary>Looks up the small authored vocabulary; a missing cue stays silent instead of inventing a fallback.</summary>
    public Definition Find(DeepwaterSoundCue cue)
    {
        foreach (var definition in cues) if (definition.Cue == cue) return definition;
        return null;
    }
}
