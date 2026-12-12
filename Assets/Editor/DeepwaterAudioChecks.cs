using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Checks authored coverage, actual score schedules and cancellation of future audio without touching player saves.</summary>
public static class DeepwaterAudioChecks
{
    public const string Output = "Docs/Validation/ChargedCabinet/";
    public static string Result { get; private set; } = "Not run";
    private static int checks;
    [Serializable] private sealed class ExportEvent { public float t, pitch, gain; public string kind, file; }
    [Serializable] private sealed class ExportTimeline { public float duration; public string note; public ExportEvent[] events; }

    /// <summary>Checks every cue, take, native import and phase route rather than trusting a few isolated successful samples.</summary>
    public static int ValidateAssets()
    {
        checks = 0; var library = AssetDatabase.LoadAssetAtPath<DeepwaterSoundLibrary>(DeepwaterAudioSetup.LibraryPath);
        Check(library != null, "Missing sound library.");
        Check(library.Definitions.Count == Enum.GetValues(typeof(DeepwaterSoundCue)).Length, "Cue coverage or uniqueness is incomplete.");
        foreach (DeepwaterSoundCue cue in Enum.GetValues(typeof(DeepwaterSoundCue)))
        {
            var definition = library.Find(cue); Check(definition != null && definition.Takes.Length > 0, "Unassigned cue: " + cue);
            Check(library.Definitions.Count(d => d.Cue == cue) == 1, "Duplicate cue: " + cue);
            Check(definition.GainDb <= 0 && definition.GainDb >= -60 && definition.Priority >= 0 && definition.Priority <= 256, "Unbounded cue mix: " + cue);
            Check(definition.PitchGrowth >= 0 && definition.PitchGrowth <= 1 && definition.IntensityGainDb >= 0 && definition.IntensityGainDb <= 3, "Unbounded cue expression: " + cue);
            foreach (var clip in definition.Takes)
            {
                Check(clip != null && clip.channels == 1 && clip.frequency == 48000 && clip.loadState == AudioDataLoadState.Loaded, "Cue not ready for immediate 2D playback: " + cue);
                var pcm = new float[clip.samples]; Check(clip.GetData(pcm, 0), "PCM unavailable: " + cue);
                Check(pcm.Any(v => Math.Abs(v) > .01) && pcm.All(v => Math.Abs(v) <= .65), "Silent or clipped cue: " + cue);
                Check(cue == DeepwaterSoundCue.SlotRoll || cue == DeepwaterSoundCue.BubbleStream ? Math.Abs(pcm[0] - pcm.Last()) < .001 : Math.Abs(pcm[0]) < .001 && Math.Abs(pcm.Last()) < .001, "Non-seamless cue edge: " + cue);
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
                Check(importer.defaultSampleSettings.compressionFormat == AudioCompressionFormat.PCM && importer.defaultSampleSettings.loadType == AudioClipLoadType.DecompressOnLoad && importer.defaultSampleSettings.preloadAudioData, "Lossy or deferred short cue: " + cue);
            }
        }
        foreach (string path in new[] { TackleDiscoverArtSetup.PrefabPath, LandingChallengeSetup.PrefabPath, RigBuildingSetup.PrefabPath, SlotMachineSetup.PreparationPath })
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path); var player = root.GetComponent<DeepwaterSoundPlayer>();
            Check(player != null && player.Library == library, "Phase uses another palette: " + path);
            var data = new SerializedObject(player); var buses = data.FindProperty("buses");
            Check(buses.arraySize == 3 && Enumerable.Range(0, 3).All(i => buses.GetArrayElementAtIndex(i).objectReferenceValue != null), "Incomplete category routing: " + path);
            var voices = data.FindProperty("voices"); Check(voices.arraySize >= 4 && voices.arraySize <= 8, "Unbounded phase voices: " + path);
            foreach (var source in root.GetComponentsInChildren<AudioSource>(true)) Check(source.outputAudioMixerGroup != null && !source.playOnAwake && source.spatialBlend == 0, "Unrouted, automatic or 3D voice: " + path);
        }
        // Phase-transition shutter: its own small pool on the same palette, both shutter cues aligned to visible contacts.
        var transition = AssetDatabase.LoadAssetAtPath<GameObject>(TacklePhaseTransitionSetup.PrefabPath);
        var shutterPlayer = (DeepwaterSoundPlayer)new SerializedObject(transition.GetComponent<TacklePhaseTransition>()).FindProperty("sound").objectReferenceValue;
        Check(shutterPlayer != null && shutterPlayer.Library == library && new SerializedObject(shutterPlayer).FindProperty("voices").arraySize == 2, "Shutter has no bounded voice pool on the shared palette.");
        foreach (var source in transition.GetComponentsInChildren<AudioSource>(true)) Check(!source.playOnAwake && source.spatialBlend == 0, "Unrouted, automatic or 3D shutter voice.");
        Check(Math.Abs(library.Find(DeepwaterSoundCue.ShutterClose).ImpactAt - TacklePhaseTransition.CloseSeconds) < .02f, "Shutter clunk does not meet the landing.");
        foreach (var cue in new[] { DeepwaterSoundCue.ShutterClose, DeepwaterSoundCue.ShutterOpen, DeepwaterSoundCue.HealthDrain })
            Check(library.Find(cue).Bus == DeepwaterSoundBus.Motion && library.Find(cue).Priority > library.Find(DeepwaterSoundCue.SlamImpact).Priority, "Motion cue could steal a score impact: " + cue);
        Check(library.Find(DeepwaterSoundCue.SlamImpact).GainDb <= library.Find(DeepwaterSoundCue.PayoutBig).GainDb + 6, "Slam impact overpowers the large release.");
        // Ram contacts carry a measured, short contact time so the schedule can land them on the visible impact.
        // The critical's plunk is a foreground score accent (its level is audited under the Perfect accent) that never steals the slam.
        Check(library.Find(DeepwaterSoundCue.Critical).Bus == DeepwaterSoundBus.Score
            && library.Find(DeepwaterSoundCue.Critical).Priority > library.Find(DeepwaterSoundCue.SlamImpact).Priority, "The critical sound is off the score bus or could steal the slam.");
        foreach (var cue in new[] { DeepwaterSoundCue.Good, DeepwaterSoundCue.Perfect, DeepwaterSoundCue.Addition, DeepwaterSoundCue.Multiplier })
            Check(library.Find(cue).ImpactAt > 0 && library.Find(cue).ImpactAt < .1f, "Ram contact has no measured contact time: " + cue);
        // The combo bubble stream: a quiet Motion-bus loop beneath every score impact, on its own looping Landing voice.
        var bubbleCue = library.Find(DeepwaterSoundCue.BubbleStream);
        Check(bubbleCue.Bus == DeepwaterSoundBus.Motion && bubbleCue.Priority > library.Find(DeepwaterSoundCue.SlamImpact).Priority
            && bubbleCue.GainDb < library.Find(DeepwaterSoundCue.Addition).GainDb, "The bubble stream could steal or cover a score impact.");
        var landing = AssetDatabase.LoadAssetAtPath<GameObject>(LandingChallengeSetup.PrefabPath);
        var bubbleSound = (LandingBubbleStreamAudio)new SerializedObject(landing.GetComponent<LandingScoreRush>()).FindProperty("bubbleSound").objectReferenceValue;
        var bubbleData = bubbleSound != null ? new SerializedObject(bubbleSound) : null;
        var bubbleSource = bubbleData != null ? (AudioSource)bubbleData.FindProperty("stream").objectReferenceValue : null;
        Check(bubbleSource != null && bubbleSource.loop && !bubbleSource.playOnAwake && bubbleSource.clip == bubbleCue.Takes[0]
            && bubbleSource.outputAudioMixerGroup != null && bubbleSource.outputAudioMixerGroup.name == DeepwaterSoundBus.Motion.ToString()
            && bubbleData.FindProperty("sound").objectReferenceValue == landing.GetComponent<DeepwaterSoundPlayer>(), "The bubble stream has no looping Motion voice on the Landing palette.");
        Check(new SerializedObject(landing.GetComponent<DeepwaterSoundPlayer>()).FindProperty("voices") is var pool
            && Enumerable.Range(0, pool.arraySize).All(i => pool.GetArrayElementAtIndex(i).objectReferenceValue != bubbleSource), "The one-shot pool claimed the bubble stream's voice.");
        Directory.CreateDirectory(Output); File.WriteAllText(Output + "AssetVerification.json", "{\"passed\":true,\"assertions\":" + checks + "}");
        return checks;
    }

    /// <summary>Starts isolated schedule and voice checks in a disposable prefab, with preferences restored afterward.</summary>
    public static void Begin()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode for audio schedule checks.");
        checks = 0; Result = "Running";
        UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>().Controller.StartCoroutine(Run());
    }

    /// <summary>Checks complete receipt schedules, two-clock cancellation, cue priority and lack of mute backlog.</summary>
    private static IEnumerator Run()
    {
        bool preference = GameAudioPreferences.SoundEnabled;
        var root = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LandingChallengeSetup.PrefabPath)); root.SetActive(true);
        try
        {
            GameAudioPreferences.SetSoundEnabled(true);
            var player = root.GetComponent<DeepwaterSoundPlayer>(); var rush = root.GetComponent<LandingScoreRush>();
            ((UnityEngine.UI.Toggle)new SerializedObject(rush).FindProperty("soundToggle").objectReferenceValue).SetIsOnWithoutNotify(true);
            foreach (var item in new[] { (LandingAccuracy.Miss, 0, "RuntimeMiss"), (LandingAccuracy.Hit, 0, "RuntimeOrdinary"), (LandingAccuracy.Critical, 7, "RuntimeStrong"), (LandingAccuracy.Critical, 30, "RuntimeExceptional") })
            {
                var receipt = Receipt(item.Item1, item.Item2); int played = player.PlayedCount; rush.Present(receipt, Array.Empty<TackleRigCardView>(), true);
                Check(player.PlayedCount > played, "Accepted receipt did not request its initial sound.");
                var events = rush.SoundEvents.ToArray(); var sequence = rush.Sequence;
                Check(events.All(e => e.Clip != null && e.Time >= 0 && e.Time < rush.Timing.Duration), "Cue lies outside its bounded receipt.");
                Check(events.First().Time == 0 && events.Count(e => e.Time == 0 && e.Cue == (item.Item1 == LandingAccuracy.Miss ? DeepwaterSoundCue.Miss : DeepwaterSoundCue.Strike)) == 1, "Accepted action lacks immediate contact.");
                // A critical's own sound (the float's plunk) plays once with the strike; no other strike has it.
                Check(events.Count(e => e.Cue == DeepwaterSoundCue.Critical) == (item.Item1 == LandingAccuracy.Critical ? 1 : 0)
                    && events.Where(e => e.Cue == DeepwaterSoundCue.Critical).All(e => e.Time == 0), "The critical sound is missing at a critical strike, repeated, late, or played on another strike.");
                if (item.Item1 == LandingAccuracy.Miss)
                    Check(events.Length == 1 && events[0].Cue == DeepwaterSoundCue.Miss, "Zero-point Miss repeated or celebrated.");
                else
                {
                    Check(events.Count(e => Math.Abs(e.Time - rush.Timing.ToReal(sequence.PayoutAt)) < .00001f) == 1, "Payout missing or repeated.");
                    // The damage slam's contact lands on the payout (the number hitting the creature); the drain follows it.
                    var slams = events.Where(e => e.Cue == DeepwaterSoundCue.SlamImpact).ToArray();
                    Check(slams.Length == 1 && Math.Abs(slams[0].Time + player.CueImpactAt(DeepwaterSoundCue.SlamImpact) - rush.Timing.ToReal(sequence.PayoutAt)) <= .012f, "Slam impact misses or repeats its landing on the payout.");
                    // The Resistance drain is silent until its sound is revised.
                    Check(events.All(e => e.Cue != DeepwaterSoundCue.HealthDrain), "Disabled health-drain sound is still scheduled.");
                    // Ram contacts (the Strike card's own and each rig card's) land on their visible impacts.
                    // The Strike card's base ram is the plain slap; a critical's final x1.5 ram is the slap with its charged accent.
                    Check(events.Count(e => Math.Abs(Contact(e, player) - rush.Timing.ToReal(sequence.Steps[0].ImpactAt)) < .002f && e.Cue == DeepwaterSoundCue.Good) == 1, "The Strike card's ram lacks its impact sound.");
                    Check((item.Item1 == LandingAccuracy.Critical) == sequence.Steps.Any(s => s.SourceId == LandingScoreSequence.CriticalSourceId), "Critical step missing from a critical, or present on a hit.");
                    foreach (var step in sequence.Steps.Skip(1))
                    {
                        var cue = step.SourceId == LandingScoreSequence.CriticalSourceId ? DeepwaterSoundCue.Perfect : step.Multiply ? DeepwaterSoundCue.Multiplier : DeepwaterSoundCue.Addition;
                        Check(events.Count(e => Math.Abs(Contact(e, player) - rush.Timing.ToReal(step.ImpactAt)) < .002f && e.Cue == cue) == 1, "Rig or critical ram misses or duplicates its exact impact.");
                        var travel = events.Single(e => Math.Abs(e.Time - rush.Timing.ToReal(step.LaunchAt)) < .00001f && e.Cue == DeepwaterSoundCue.Travel);
                        Check(Math.Abs(travel.Time + travel.Clip.length / travel.Pitch - rush.Timing.ToReal(step.ImpactAt)) <= .012, "Projectile approach tail does not meet its arrival.");
                    }
                }
                Check(events.All(e => e.Pitch >= .5f && e.Pitch <= 2 && e.Gain <= 1), "Unbounded pitch/gain in score schedule.");
                foreach (var impact in events.Where(e => e.Cue == DeepwaterSoundCue.Addition || e.Cue == DeepwaterSoundCue.Multiplier))
                {
                    int stepIndex = Enumerable.Range(1, sequence.Steps.Count - 1).Single(i => Math.Abs(rush.Timing.ToReal(sequence.Steps[i].ImpactAt) - Contact(impact, player)) < .002f);
                    Check(Math.Abs(impact.Pitch - player.CuePitch(impact.Cue, LandingScoreSequence.NotePitch(stepIndex - 1))) < .00001f, "Score pitch differs from the selected sound-family treatment.");
                }
                // The bubble stream follows the tank: silent before it fills and for strikes that never fill it, rising with the
                // delivered share while full, and gone a fade after the drain.
                var stream = (LandingBubbleStreamAudio)new SerializedObject(rush).FindProperty("bubbleSound").objectReferenceValue;
                float fullAt = stream.FullAt, drainAt = stream.DrainAt;
                Check(fullAt < 0 ? Enumerable.Range(0, 60).All(i => LandingBubbleStreamAudio.Level(sequence, receipt.Resistance, fullAt, drainAt, i * rush.Timing.Duration / 60) == 0)
                    : fullAt == LandingStrikeWater.FullAt(sequence, receipt.Resistance, rush.ReducedMotion) && drainAt == sequence.PayoutAt
                      && LandingBubbleStreamAudio.Level(sequence, receipt.Resistance, fullAt, drainAt, fullAt - .01f) == 0
                      && LandingBubbleStreamAudio.Level(sequence, receipt.Resistance, fullAt, drainAt, drainAt - .001f) > 0
                      && LandingBubbleStreamAudio.Level(sequence, receipt.Resistance, fullAt, drainAt, drainAt + LandingBubbleStreamAudio.FadeOut) == 0,
                    "The bubble stream does not follow the full tank.");
                if (fullAt >= 0)
                {
                    float early = LandingBubbleStreamAudio.Level(sequence, receipt.Resistance, fullAt, drainAt, fullAt + LandingBubbleStreamAudio.FadeIn);
                    float late = LandingBubbleStreamAudio.Level(sequence, receipt.Resistance, fullAt, drainAt, drainAt - .001f);
                    Check(late >= early && late <= 1 && early >= DeepwaterSoundPlayer.Gain(-LandingBubbleStreamAudio.RangeDb) - .0001f, "The bubble stream does not swell with the strike within its range.");
                    stream.Render((fullAt + drainAt) / 2, true);
                    Check(stream.IsPlaying && stream.Target > 0, "The bubble stream did not start while the tank was full.");
                }
                Export(item.Item3, rush);
                var first = events.ToArray(); rush.Present(receipt, Array.Empty<TackleRigCardView>(), true);
                Check(first.SequenceEqual(rush.SoundEvents), "Refreshing rerolled a receipt's sound takes.");
                rush.Finish();
                Check(root.GetComponentsInChildren<AudioSource>(true).All(s => !s.isPlaying), "Finish retained sounding or scheduled score voices.");
                if (fullAt >= 0)
                {
                    // Mute stops a sounding stream at once, and a muted render never restarts it.
                    rush.Present(Receipt(item.Item1, item.Item2), Array.Empty<TackleRigCardView>(), true);
                    stream.Render((fullAt + drainAt) / 2, true); Check(stream.IsPlaying, "The bubble stream did not restart for a new strike.");
                    GameAudioPreferences.SetSoundEnabled(false); Check(!stream.IsPlaying, "Mute left the bubble stream sounding.");
                    stream.Render((fullAt + drainAt) / 2, true); Check(!stream.IsPlaying, "A muted render restarted the bubble stream.");
                    GameAudioPreferences.SetSoundEnabled(true); rush.Finish();
                }
            }
            var sourceData = new SerializedObject(player); var voices = sourceData.FindProperty("voices");
            int drops = player.DroppedCount;
            for (int i = 0; i < voices.arraySize; i++) player.PlayFrozen(DeepwaterSoundCue.PayoutBig, player.Select(DeepwaterSoundCue.PayoutBig), 1, .1f, AudioSettings.dspTime + 4);
            player.Play(DeepwaterSoundCue.Preview);
            Check(player.DroppedCount == drops + 1, "Incidental feedback stole a reserved high-priority payout.");
            GameAudioPreferences.SetSoundEnabled(false);
            Check(root.GetComponentsInChildren<AudioSource>(true).All(s => !s.isPlaying), "Mute failed to cancel future DSP voices.");
            GameAudioPreferences.SetSoundEnabled(true);
            player.PlayFrozen(DeepwaterSoundCue.PayoutBig, player.Select(DeepwaterSoundCue.PayoutBig), 1, .1f, AudioSettings.dspTime + 4);
            GameAudioPreferences.SetSoundEnabled(false);
            Check(root.GetComponentsInChildren<AudioSource>(true).All(s => !s.isPlaying), "Same-frame unmute/remute retained a future payout.");
            yield return null;
            int before = player.PlayedCount; player.Play(DeepwaterSoundCue.Upgrade);
            Check(player.PlayedCount == before, "Muted cue was scheduled.");
            GameAudioPreferences.SetSoundEnabled(true); yield return null;
            Check(root.GetComponentsInChildren<AudioSource>(true).All(s => !s.isPlaying), "Unmute replayed a stale celebration.");
            player.PlayFrozen(DeepwaterSoundCue.Triple, player.Select(DeepwaterSoundCue.Triple), 1, .1f, AudioSettings.dspTime + 4);
            root.SetActive(false);
            Check(root.GetComponentsInChildren<AudioSource>(true).All(s => !s.isPlaying), "Phase exit retained future reward audio.");
            Result = "Passed " + checks + " audio schedule/voice checks";
            File.WriteAllText(Output + "ScheduleVerification.json", "{\"passed\":true,\"assertions\":" + checks + "}");
        }
        finally { GameAudioPreferences.SetSoundEnabled(preference); UnityEngine.Object.Destroy(root); }
    }

    /// <summary>Builds review receipts through actual installed abilities and the real Landing model, without changing game content.</summary>
    private static LandingStrikeReceipt Receipt(LandingAccuracy accuracy, int level)
    {
        var rig = new RigRuntime();
        if (level > 0)
            foreach (string name in new[] { "Sardine", "Glass Minnow", "Mackerel", "Cuttlefish", "Stormjaw Tuna" })
            {
                var card = AssetDatabase.FindAssets("t:CardDefinition", new[] { "Assets/Cards" }).Select(g => AssetDatabase.LoadAssetAtPath<CardDefinition>(AssetDatabase.GUIDToAssetPath(g))).Single(c => c.DisplayName == name);
                for (int i = 0; i < (name == "Sardine" || name == "Cuttlefish" || name == "Stormjaw Tuna" ? level : 1); i++)
                    Check(rig.TryAcquire(rig.Revision, card, rig.Members.Length, out _, out _), "Could not create disposable audio review rig.");
            }
        var rules = rig.SnapshotForLanding(out int extra, out int protect); var model = new LandingChallengeRuntime(); double clock = 0;
        model.Begin(1, 2000000, LandingChallengeChecks.Settings(), rules, new System.Random(12), clock, extra, protect);
        LandingChallengeChecks.Strike(model, accuracy, ref clock);
        return new LandingStrikeReceipt(model, rig.Members);
    }

    /// <summary>Exports the actual frozen event list without normalizing away its contrast or substituting a different sample rate.</summary>
    private static void Export(string name, LandingScoreRush rush)
    {
        Directory.CreateDirectory(Output);
        File.WriteAllBytes(Output + name + ".wav", LandingScoreShowcase.Mix(rush.SoundEvents.ToArray(), rush.Timing.Duration));
        var timeline = new ExportTimeline { duration = rush.Timing.Duration, note = "Frozen runtime cue schedule and rendered mix; not a device loopback recording.",
            events = rush.SoundEvents.Select(e => new ExportEvent { t = e.Time, pitch = e.Pitch, gain = e.Gain, kind = e.Cue.ToString(), file = AssetDatabase.GetAssetPath(e.Clip) }).ToArray() };
        File.WriteAllText(Output + name + ".json", JsonUtility.ToJson(timeline, true));
    }
    /// <summary>Real time at which a scheduled take's measured contact sounds (its start plus ImpactAt at its playback pitch).</summary>
    private static float Contact(LandingScoreRush.SoundEvent e, DeepwaterSoundPlayer player) => e.Time + player.CueImpactAt(e.Cue) / e.Pitch;
    /// <summary>Reports a specific failed contract and retains asynchronous test status.</summary>
    private static void Check(bool valid, string message) { if (!valid) { Result = "FAILED: " + message; throw new InvalidOperationException(message); } checks++; }
}
