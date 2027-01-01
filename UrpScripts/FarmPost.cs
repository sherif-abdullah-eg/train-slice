using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The farm's own post stack, attached to the scene as a pipeline stage.
//
// This file lives in UrpScripts and not in Assets, and that is not a style choice: everything under
// Assets is compiled before URP is installed, so a single URP type in Assets fails the "add URP"
// stage. The files here are copied into the project after URP exists, which is the only place a
// post-processing type can be used.
//
// The station's profile is not reusable for the farm: it carries a post exposure of +1.5 and a
// vignette, which suits the inside of a trainshed and washes out an open field at dawn. This one
// keeps the part that matters when there is a sun in the frame - ACES tone mapping, so a bright
// surface rolls off instead of clipping - and leaves the exposure to the light.
public static class FarmPost
{
    const string ScenePath = "Assets/Scenes/Farm.unity";
    const string ProfilePath = "Assets/Settings/FarmPost.asset";

    public static void Attach()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);

        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "FarmPost";

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);

            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.12f);
            bloom.threshold.Override(1.05f);
            bloom.scatter.Override(0.60f);

            var grading = profile.Add<ColorAdjustments>(true);
            grading.contrast.Override(6f);
            grading.saturation.Override(5f);

            AssetDatabase.CreateAsset(profile, ProfilePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[FARMPOST] wrote " + ProfilePath);
        }

        // a rebuild replaces the volume rather than stacking a second one on the scene
        foreach (var old in Object.FindObjectsOfType<Volume>())
            if (old != null) Object.DestroyImmediate(old.gameObject);

        var go = new GameObject("farm post");
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        volume.profile = profile;
        Debug.Log("[FARMPOST] ACES tone mapping attached, bloom 0.12, no exposure override");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
    }
}
