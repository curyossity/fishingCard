using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Installs the Tackle Apparatus expedition (Navigate map, Landing, Build, phase transition and the Harbor's shop) into the
/// comparison scene's controller and run view, and hides the legacy journal run controls it replaces.
/// </summary>
public static class TackleApparatusSetup
{
    /// <summary>Installs the expedition into the saved comparison scene and saves it.</summary>
    [MenuItem("Fishing Cards/Tackle Apparatus/Install Expedition")]
    public static void InstallCurrentScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != JournalComparisonSceneBuilder.ScenePath || scene.isDirty)
            throw new InvalidOperationException("Open the saved comparison scene outside Play Mode before installation.");
        Install(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the Tackle Apparatus installation.");
        AssetDatabase.SaveAssets();
    }

    /// <summary>Binds the controller and every phase during normal comparison-scene regeneration.</summary>
    public static void Install(Scene scene)
    {
        var controller = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<FishingRunController>(true)).Single();
        var view = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<FishingRunView>(true)).Single();
        var data = new SerializedObject(controller);
        data.FindProperty("tagTimingProfile").objectReferenceValue = null;
        data.FindProperty("rarityTimingProfile").objectReferenceValue = null;
        data.FindProperty("beginWithBoatCard").boolValue = false;
        data.FindProperty("startRunOnAwake").boolValue = false;
        data.ApplyModifiedPropertiesWithoutUndo();
        var viewData = new SerializedObject(view);
        var oldTiming = viewData.FindProperty("encounterTimingView").objectReferenceValue as EncounterTimingView;
        if (oldTiming != null) oldTiming.gameObject.SetActive(false);
        viewData.FindProperty("encounterTimingView").objectReferenceValue = null;
        viewData.ApplyModifiedPropertiesWithoutUndo();
        var hud = view.GetComponentInChildren<FishingRunHudPresentation>(true);
        if (hud != null)
        {
            hud.DescendButton.gameObject.SetActive(false);
            hud.SurfaceButton.gameObject.SetActive(false);
            foreach (string name in new[] { "Actions Heading", "Descend Hint", "Surface Hint" })
            {
                Transform legacyLabel = hud.DescendButton.transform.parent.Find(name);
                if (legacyLabel != null) legacyLabel.gameObject.SetActive(false);
            }
        }
        foreach (LineLoadMeterView meter in view.GetComponentsInChildren<LineLoadMeterView>(true)) meter.gameObject.SetActive(false);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(LandingChallengeSetup.PrefabPath) != null) LandingChallengeSetup.Install(scene);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(RigBuildingSetup.PrefabPath) != null) RigBuildingSetup.Install(scene);
        TacklePhaseTransitionSetup.Install(scene);
        TackleShopSetup.Install(scene);
        DescentMapSetup.Install(scene);
    }
}
