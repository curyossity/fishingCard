using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Installs the background music loop on the Harbor flow's root (the one object active from the shop through the whole expedition),
/// routed to its own Music group under the game's mixer. Idempotent: it updates the prefab in place, keeps its GUID and reuses an
/// existing player and voice, and the Harbor prefab's regeneration calls <see cref="Configure"/> so the music survives a rebuild.
/// </summary>
public static class DeepwaterMusicSetup
{
    public const string Root = "Assets/Audio/Music/";
    public const string TrackPath = Root + "TroubadeckQuaintQuestions.ogg";
    public const string Source = "Docs/Audio/music/source/Troubadeck 28 Quaint Questions.ogg";
    public const string GroupName = "Music";
    public const string VoiceName = "Background music voice";
    /// <summary>The track masters at -18.3 LUFS; -14 dB puts it near -32 LUFS, about 7 LU under a Landing strike's phrase.</summary>
    public const float VolumeDb = -14;

    /// <summary>Copies and imports the track if needed, then binds the music player on the Harbor prefab.</summary>
    [MenuItem("Fishing Cards/Audio/Install Background Music")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Install music outside Play mode.");
        var root = PrefabUtility.LoadPrefabContents(JournalHarborBuilder.PrefabPath);
        try { Configure(root); PrefabUtility.SaveAsPrefabAsset(root, JournalHarborBuilder.PrefabPath); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
    }

    /// <summary>Adds or updates the music player and its single looping 2D voice on the given Harbor root.</summary>
    public static void Configure(GameObject root)
    {
        if (root.GetComponent<JournalHarborFlow>() == null) throw new InvalidOperationException("Music belongs on the Harbor flow's root.");
        var track = ImportTrack();
        var player = root.GetComponent<DeepwaterMusicPlayer>(); if (player == null) player = root.AddComponent<DeepwaterMusicPlayer>();
        var voice = root.transform.Find(VoiceName);
        if (voice == null) { voice = new GameObject(VoiceName).transform; voice.SetParent(root.transform, false); }
        var source = voice.GetComponent<AudioSource>(); if (source == null) source = voice.gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false; source.loop = true; source.spatialBlend = 0; source.clip = track; source.volume = 0;
        // Music never competes with the cue voices for a hardware voice.
        source.priority = 0; source.bypassReverbZones = true; source.ignoreListenerPause = false;
        source.outputAudioMixerGroup = DeepwaterAudioSetup.Group(GroupName);
        var data = new SerializedObject(player);
        data.FindProperty("source").objectReferenceValue = source;
        data.FindProperty("track").objectReferenceValue = track;
        data.FindProperty("volumeDb").floatValue = VolumeDb;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Imports the loop as compressed Vorbis held in memory (seamless looping without streaming hiccups), stereo kept.</summary>
    private static AudioClip ImportTrack()
    {
        if (!File.Exists(TrackPath))
        {
            if (!File.Exists(Source)) throw new FileNotFoundException("Background music source is missing.", Source);
            Directory.CreateDirectory(Root); File.Copy(Source, TrackPath);
        }
        AssetDatabase.ImportAsset(TrackPath, ImportAssetOptions.ForceSynchronousImport);
        var importer = (AudioImporter)AssetImporter.GetAtPath(TrackPath);
        var settings = importer.defaultSampleSettings;
        settings.compressionFormat = AudioCompressionFormat.Vorbis; settings.quality = .7f;
        settings.loadType = AudioClipLoadType.CompressedInMemory; settings.preloadAudioData = true;
        settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        importer.defaultSampleSettings = settings; importer.forceToMono = false; importer.loadInBackground = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<AudioClip>(TrackPath);
    }
}
