using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// The farm's light, applied after the station's look pass.
//
// LookSetup runs before the capture and sets the sky, the ambient and the interior fills for the
// trainshed. That pass is for the train, and it would replace the farm's dawn with the station's
// daylight. This runs after it and puts the farm's own light back: a real HDRI sunrise, a low warm
// sun, dust in the air, and ambient light that leaves the shaded side shaded.
public static class FarmLook
{
    const string ScenePath = "Assets/Scenes/Farm.unity";

    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);

        var sky = FarmAssets.Sky();
        if (sky != null)
        {
            RenderSettings.skybox = sky;
            Debug.Log("[FARMLOOK] HDRI dawn sky set");
        }
        else Debug.LogWarning("[FARMLOOK] no HDRI sky; leaving whatever is there");

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.46f, 0.55f, 0.70f);
        RenderSettings.ambientEquatorColor = new Color(0.64f, 0.53f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.34f, 0.29f, 0.24f);
        RenderSettings.ambientIntensity = 1.05f;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = new Color(0.84f, 0.78f, 0.68f);
        RenderSettings.fogDensity = 0.0012f;

        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = 0.55f;

        int suns = 0;
        foreach (var light in Object.FindObjectsOfType<Light>())
        {
            if (light.type != LightType.Directional) continue;
            light.transform.rotation = Quaternion.Euler(24f, 258f, 0f);
            light.color = new Color(1f, 0.80f, 0.58f);
            light.intensity = 2.15f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.92f;
            RenderSettings.sun = light;
            suns++;
        }
        // Tone mapping, from the farm's own profile. The station's profile carries a +1.5 post
        // exposure and a vignette; applied here it turned every light surface white. This one is
        // ACES and a little bloom, with the exposure left where the light put it.
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(FarmPost.Path);
        if (profile == null)
        {
            FarmPost.Create();
            profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(FarmPost.Path);
        }
        if (profile != null)
        {
            var volumeGo = new GameObject("farm post");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.profile = profile;
            Debug.Log("[FARMLOOK] post volume applied: " + profile.name + " on " + volumeGo.name);
        }
        else Debug.LogWarning("[FARMLOOK] no farm post profile; the frame will clip its highlights");

        Debug.Log("[FARMLOOK] sun " + suns + ", ambient " + RenderSettings.ambientIntensity.ToString("F2")
                  + ", fog " + RenderSettings.fogDensity.ToString("F4")
                  + ", sky " + (RenderSettings.skybox != null ? RenderSettings.skybox.name : "none"));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
    }
}
