using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Turns the blockout into something that reads as real: procedural sky and sun, ACES
// tonemapping, bloom, colour grading, interior fill light under the trainshed, and
// post-processing enabled on the main camera. Needs URP, so it lives in UrpScripts.
public static class LookSetup
{
    const string SettingsDir = "Assets/Settings";
    const string ScenePath = "Assets/Scenes/Main.unity";

    public static void Apply()
    {
        int exitCode = 0;
        try
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);

            ApplySky();
            ApplyPostProcessing();
            AddInteriorLights();
            ConfigureCamera();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[LOOK] sky, post-processing, fill light and camera configured");
        }
        catch (Exception e)
        {
            Debug.LogError("[LOOK] threw: " + e);
            exitCode = 1;
        }

        EditorApplication.Exit(exitCode);
    }

    static void ApplySky()
    {
        var shader = Shader.Find("Skybox/Procedural");
        if (shader != null)
        {
            var sky = new Material(shader);
            sky.SetFloat("_SunSize", 0.045f);
            sky.SetFloat("_SunSizeConvergence", 4f);
            sky.SetFloat("_AtmosphereThickness", 0.95f);
            sky.SetColor("_SkyTint", new Color(0.52f, 0.62f, 0.78f));
            sky.SetColor("_GroundColor", new Color(0.45f, 0.40f, 0.34f));
            sky.SetFloat("_Exposure", 1.35f);
            sky.name = "Sky";
            ReplaceAsset(sky, SettingsDir + "/Sky.mat");
            RenderSettings.skybox = sky;
        }
        else
        {
            Debug.LogWarning("[LOOK] procedural skybox shader not found");
        }

        // Trilight ambient is deterministic in batchmode; skybox ambient depends on a GI
        // update that does not reliably run headless, which left the interior black.
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.70f, 0.82f);
        RenderSettings.ambientEquatorColor = new Color(0.52f, 0.52f, 0.50f);
        RenderSettings.ambientGroundColor = new Color(0.34f, 0.31f, 0.26f);
        RenderSettings.ambientIntensity = 1.35f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
    }

    static void ApplyPostProcessing()
    {
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.name = "PostVolume";

        var tonemapping = profile.Add<Tonemapping>(true);
        tonemapping.mode.Override(TonemappingMode.ACES);

        var bloom = profile.Add<Bloom>(true);
        bloom.intensity.Override(0.5f);
        bloom.threshold.Override(1.0f);
        bloom.scatter.Override(0.62f);

        var grading = profile.Add<ColorAdjustments>(true);
        grading.postExposure.Override(0.95f);
        grading.contrast.Override(14f);
        grading.saturation.Override(8f);

        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.22f);
        vignette.smoothness.Override(0.4f);

        ReplaceAsset(profile, SettingsDir + "/PostVolume.asset");

        var volumeGo = new GameObject("Post Volume");
        var volume = volumeGo.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 1f;
        volume.profile = profile;
    }

    static void AddInteriorLights()
    {
        // Diffuse skylight through the glazing: a soft overhead fill with no shadows.
        var fillGo = new GameObject("Skylight fill");
        var fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 1.9f;
        fill.color = new Color(0.86f, 0.91f, 1f);
        fill.shadows = LightShadows.None;
        fillGo.transform.rotation = Quaternion.Euler(88f, 12f, 0f);

        for (float z = -90f; z <= 60f; z += 20f)
        {
            var go = new GameObject("Shed light " + z.ToString("0"));
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 34f;
            light.intensity = 9f;
            light.color = new Color(1f, 0.93f, 0.82f);
            light.shadows = LightShadows.None;
            go.transform.position = new Vector3(0f, 8.5f, z);
        }
    }

    static void ConfigureCamera()
    {
        var camera = Camera.main;
        if (camera == null)
        {
            Debug.LogWarning("[LOOK] no main camera to configure");
            return;
        }

        camera.clearFlags = CameraClearFlags.Skybox;
        var data = camera.GetUniversalAdditionalCameraData();
        if (data != null)
        {
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            data.renderShadows = true;
        }
    }

    static void ReplaceAsset(UnityEngine.Object asset, string path)
    {
        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path) != null)
            AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(asset, path);
    }
}
