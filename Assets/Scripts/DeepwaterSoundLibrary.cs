using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Names presentation events; none of these cues evaluates a gameplay rule or awards a reward.</summary>
public enum DeepwaterSoundCue
{
    TagSelect, TagDeselect, Preview, SlotStart, SlotRoll, SlotTick, SlotStop1, SlotStop2, SlotStop3,
    SlotLock, SlotUnlock, Pair, Triple, Reveal, Strike, Good, Perfect, Miss, Addition, Multiplier,
    Travel, PayoutSmall, PayoutMedium, PayoutBig, Failure, BuildTravel, Attach, Upgrade,
    // Landing revision (28 November 2026). Appended so existing serialized cue indices stay valid.
    ShutterClose, ShutterOpen, Stamp, Landed, SlamImpact, HealthDrain,
    // Critical hit (9 December 2026): the float plunking in as the CRITICAL plate flips up.
    Critical,
    // Combo bubbles (12 December 2026): the looping bubble stream while a big strike keeps the timing tank full.
    BubbleStream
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
