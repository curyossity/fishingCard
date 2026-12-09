using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Checks the background music: its import, routing and binding on the Harbor flow, and (live) that one uninterrupted loop plays
/// through the shop, Black Market, map, Landing and Build, pauses with the sound toggle and resumes where it stopped.
/// </summary>
public static class DeepwaterMusicChecks
{
    public const string Output = "Docs/Validation/BackgroundMusic/";
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    public static string Result { get; private set; } = "Not run";
    private static int checks;

    /// <summary>Checks the authored prefab binding, voice settings, mixer route and import settings.</summary>
    [MenuItem("Fishing Cards/Validation/Background Music (Assets)")]
    public static int ValidateAssets()
    {
        checks = 0;
        var track = AssetDatabase.LoadAssetAtPath<AudioClip>(DeepwaterMusicSetup.TrackPath);
        Check(track != null && track.channels == 2 && track.length > 30, "The music track is missing, mono or truncated.");
        var importer = (AudioImporter)AssetImporter.GetAtPath(DeepwaterMusicSetup.TrackPath);
        var settings = importer.defaultSampleSettings;
        Check(settings.compressionFormat == AudioCompressionFormat.Vorbis && settings.loadType == AudioClipLoadType.CompressedInMemory && !importer.forceToMono,
            "The music is not imported as stereo Vorbis held in memory.");
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(JournalHarborBuilder.PrefabPath);
        var players = root.GetComponentsInChildren<DeepwaterMusicPlayer>(true);
        Check(players.Length == 1 && players[0].gameObject == root, "The Harbor flow's root must carry exactly one music player.");
        var player = players[0]; var source = player.Source;
        Check(player.Track == track && source != null && source.transform.IsChildOf(root.transform), "The music player is not bound to the track and its own voice.");
        Check(source.loop && !source.playOnAwake && source.spatialBlend == 0 && source.priority == 0, "The music voice is not a looping, manually started 2D voice.");
        Check(source.outputAudioMixerGroup != null && source.outputAudioMixerGroup.name == DeepwaterMusicSetup.GroupName
            && AssetDatabase.GetAssetPath(source.outputAudioMixerGroup) == LandingScoreRushSetup.MixerPath, "The music is not routed to the game mixer's Music group.");
        Check(player.VolumeDb <= -10 && player.VolumeDb >= -24, "The music level would no longer sit under the cues.");
        Check(root.GetComponentsInChildren<AudioSource>(true).Count(s => s.outputAudioMixerGroup == source.outputAudioMixerGroup) == 1, "Another voice plays on the Music group.");
        Directory.CreateDirectory(Output); File.WriteAllText(Output + "AssetVerification.json", "{\"passed\":true,\"assertions\":" + checks + "}");
        return checks;
    }

    // ------------------------------------------------------------------------------------------------------------- live
    /// <summary>Runs a real expedition with saves protected and samples the music on every frame of every screen.</summary>
    [MenuItem("Fishing Cards/Validation/Background Music (Live)")]
    public static void Begin()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter a fresh comparison Play session.");
        Result = "Running"; checks = 0;
        var owner = UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>().Controller;
        Directory.CreateDirectory(Output); File.WriteAllText(Output + "LiveVerification.json", "{\"passed\":false,\"running\":true}");
        string key = owner.SetDebugSaveResetPending(true);
        bool hadSave = PlayerPrefs.HasKey(key); string save = hadSave ? PlayerPrefs.GetString(key) : null;
        bool sound = GameAudioPreferences.SoundEnabled;
        Application.runInBackground = true;
        owner.StartCoroutine(Restoring(Guarded(Run()), () =>
        {
            GameAudioPreferences.SetSoundEnabled(sound);
            if (hadSave) PlayerPrefs.SetString(key, save); else PlayerPrefs.DeleteKey(key); PlayerPrefs.Save();
        }));
    }

    private static IEnumerator Run()
    {
        var harbor = UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>(); var owner = harbor.Controller;
        var music = harbor.GetComponent<DeepwaterMusicPlayer>();
        Check(music != null, "The Harbor flow has no music player.");
        GameAudioPreferences.SetSoundEnabled(true); yield return null;
        int starts = music.StartCount; var seen = new HashSet<string>();

        // Shop (the Harbor's first screen).
        Check(harbor.Shop != null && harbor.Shop.IsOpen, "The session did not open on the shop.");
        yield return Sample(music, harbor, owner, seen, .5f);

        // Black Market (Set Out from the shop), then Set Sail onto the map.
        harbor.TryStartNewRun(); yield return null;
        if (harbor.BlackMarket != null && harbor.BlackMarket.IsOpen) yield return Sample(music, harbor, owner, seen, .5f);
        BlackMarketChecks.SetSailThroughMarket(); yield return null;
        yield return Ready(owner);
        yield return Sample(music, harbor, owner, seen, .5f);

        // Landing: choose a node, land the creature with a weakened Resistance.
        var node = owner.DescentMap.Reachable().First(n => n.Guarantee.Kind != DescentEncounterKind.Apex);
        Check(owner.TryChooseDescentNode(owner.DescentMap.Revision, node.Index), "Could not start an encounter.");
        yield return Sample(music, harbor, owner, seen, .3f);
        owner.CompleteLandingReveal(); yield return null;
        typeof(LandingChallengeRuntime).GetProperty("Resistance").SetValue(owner.Landing, 1m);
        yield return Sample(music, harbor, owner, seen, .5f);
        yield return Strike(owner);
        double deadline = Time.realtimeSinceStartupAsDouble + 20;
        while ((owner.LandingFeedbackPending || owner.LandingOutcomePending) && Time.realtimeSinceStartupAsDouble < deadline)
        {
            yield return Sample(music, harbor, owner, seen, 0);
            if (!owner.LandingFeedbackPending && owner.LandingOutcomePending) owner.CompleteLandingOutcome();
        }

        // Build (placing the catch into the rig).
        deadline = Time.realtimeSinceStartupAsDouble + 10;
        while (!owner.AwaitingRigPlacement && FindActive<RigBuildPresentation>() == null && Time.realtimeSinceStartupAsDouble < deadline)
            yield return Sample(music, harbor, owner, seen, 0);
        yield return Sample(music, harbor, owner, seen, .5f);
        if (owner.AwaitingRigPlacement) Check(owner.TryCommitRigPlacement(owner.BuildOccurrence, owner.Rig.Revision, 0), "Could not place the catch.");
        yield return Sample(music, harbor, owner, seen, .3f);

        foreach (string screen in new[] { "Shop", "BlackMarket", "Map", "Landing", "Build" })
            Check(seen.Contains(screen) || screen == "BlackMarket" && harbor.BlackMarket == null, "The music was never sampled on the " + screen + " screen (seen: " + string.Join(", ", seen) + ").");
        Check(music.StartCount == starts, "The track restarted from the top during a screen change.");

        // The sound toggle pauses at once and resumes from the same place.
        float at = music.Source.time;
        GameAudioPreferences.SetSoundEnabled(false);
        Check(!music.Playing, "Turning sound off left the music playing.");
        yield return new WaitForSecondsRealtime(.3f);
        Check(!music.Playing && Math.Abs(music.Source.time - at) < .1f, "Muted music kept advancing.");
        GameAudioPreferences.SetSoundEnabled(true); yield return null;
        Check(music.Playing && music.StartCount == starts && music.Source.time >= at - .05f, "Turning sound on restarted the track instead of resuming it.");
        yield return new WaitForSecondsRealtime(.7f);
        Check(Math.Abs(music.Source.volume - DeepwaterSoundPlayer.Gain(music.VolumeDb)) < .001f, "The resumed music did not return to its authored level.");
        Check(Time.timeScale == 1, "The music changed Unity's time scale.");

        Result = "PASSED " + checks + " checks";
        File.WriteAllText(Output + "LiveVerification.json", "{\"passed\":true,\"checks\":" + checks + ",\"screens\":\"" + string.Join(",", seen.OrderBy(s => s)) + "\",\"timeUtc\":\"" + DateTime.UtcNow.ToString("o") + "\"}");
        Debug.Log("Background music live check " + Result);
    }

    /// <summary>For the given real time (at least one frame), asserts on every frame that the one music voice is playing, and notes the screen shown.</summary>
    private static IEnumerator Sample(DeepwaterMusicPlayer music, JournalHarborFlow harbor, FishingRunController owner, HashSet<string> seen, float seconds)
    {
        double until = Time.realtimeSinceStartupAsDouble + seconds;
        do
        {
            Check(music.Playing && music.Source.clip == music.Track, "The music stopped (" + ShownScreen(harbor, owner) + ").");
            Check(UnityEngine.Object.FindObjectsByType<DeepwaterMusicPlayer>().Length == 1, "A second music player appeared.");
            string screen = ShownScreen(harbor, owner); if (screen != null) seen.Add(screen);
            yield return null;
        } while (Time.realtimeSinceStartupAsDouble < until);
    }

    /// <summary>Names the screen in front, from the views that are actually showing.</summary>
    private static string ShownScreen(JournalHarborFlow harbor, FishingRunController owner)
    {
        if (harbor.BlackMarket != null && harbor.BlackMarket.IsOpen) return "BlackMarket";
        if (harbor.HubVisible && harbor.Shop != null && harbor.Shop.IsOpen) return "Shop";
        if (FindActive<RigBuildPresentation>() != null) return "Build";
        if (FindActive<TackleLandingPresentation>() != null && owner.Landing != null) return "Landing";
        if (FindActive<DescentMapView>() != null) return "Map";
        return null;
    }

    private static T FindActive<T>() where T : Behaviour => UnityEngine.Object.FindObjectsByType<T>().FirstOrDefault(b => b.isActiveAndEnabled);

    /// <summary>Strikes once with the fish in the critical core, as a skilled player would.</summary>
    private static IEnumerator Strike(FishingRunController owner)
    {
        var model = owner.Landing; long revision = model.Revision; double deadline = Time.realtimeSinceStartupAsDouble + 30;
        while (model.Revision == revision && Time.realtimeSinceStartupAsDouble < deadline)
        {
            if (!owner.LandingFeedbackPending) model.AdvanceTo(Time.realtimeSinceStartupAsDouble);
            if (model.CanStrike && Math.Abs(model.FishPosition - model.ZonePosition) < model.CriticalWidth * .3) owner.TryStrikeLanding(model.Occurrence, model.Revision);
            yield return null;
        }
        Check(model.Revision != revision, "The strike fixture never found the zone.");
    }

    private static IEnumerator Ready(FishingRunController owner)
    {
        var ready = typeof(FishingRunController).GetProperty("CoreActionInputReady", Private);
        double deadline = Time.realtimeSinceStartupAsDouble + 15;
        while (!(bool)ready.GetValue(owner) && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
        Check((bool)ready.GetValue(owner), "The controller never became ready for input.");
    }

    private static IEnumerator Restoring(IEnumerator body, Action restore) { try { while (body.MoveNext()) yield return body.Current; } finally { restore(); } }

    private static IEnumerator Guarded(IEnumerator body)
    {
        var stack = new Stack<IEnumerator>(); stack.Push(body);
        while (stack.Count > 0)
        {
            object current;
            try { if (!stack.Peek().MoveNext()) { stack.Pop(); continue; } current = stack.Peek().Current; }
            catch (Exception error)
            {
                var inner = error is TargetInvocationException && error.InnerException != null ? error.InnerException : error;
                Result = "FAILED: " + inner.Message; File.WriteAllText(Output + "LiveVerification.json", "{\"passed\":false}");
                Debug.LogError("Background music check failed: " + inner); yield break;
            }
            if (current is IEnumerator nested) stack.Push(nested); else yield return current;
        }
    }

    private static void Check(bool valid, string message) { if (!valid) throw new InvalidOperationException(message); checks++; }
}
