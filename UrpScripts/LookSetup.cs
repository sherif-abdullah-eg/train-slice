using System;
using System.IO;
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
    const string GameScenePath = "Assets/Scenes/Alexandria.unity";

    public static void Apply()
    {
        int exitCode = 0;
        try
        {
            // The game scene is Alexandria; Main.unity is only the proof-cube fallback. Opening
            // the wrong one is why this whole step threw and the frame rendered unlit and white.
            string path = System.IO.File.Exists(GameScenePath) ? GameScenePath : ScenePath;
            Debug.Log("[LOOK] opening " + path);
            var scene = EditorSceneManager.OpenScene(path);

            ApplySky();
            ApplyPostProcessing();
            AddInteriorLights();
            AddReflectionProbe();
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
        if (TryApplyHdriSky()) return;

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
        RenderSettings.ambientIntensity = 1.1f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
    }

    // The sky folder is Assets/Textures/sky in the repository and this pass asked for
    // Assets/Textures/Sky. On Linux, which is the build machine, those are two different paths, so
    // the HDRI was skipped without a word and every frame since has been lit by the procedural sky:
    // a flat gradient with nothing in it to reflect, which is why the station reads as grey card.
    static string FindSkyDir()
    {
        if (!Directory.Exists("Assets/Textures")) return null;
        foreach (var candidate in Directory.GetDirectories("Assets/Textures"))
            if (Path.GetFileName(candidate).ToLowerInvariant() == "sky")
                return candidate.Replace('\\', '/');
        return null;
    }

    static bool TryApplyHdriSky()
    {
        string dir = FindSkyDir();
        if (dir == null) return false;

        string[] files = Directory.GetFiles(dir, "*.hdr");
        if (files.Length == 0) return false;

        string path = files[0].Replace('\\', '/');
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.maxTextureSize = 2048;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.SaveAndReimport();
        }

        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        var shader = Shader.Find("Skybox/Panoramic");
        if (tex == null || shader == null)
        {
            Debug.LogWarning("[LOOK] HDRI present but skybox shader missing");
            return false;
        }

        var sky = new Material(shader);
        sky.name = "SkyHDRI";
        sky.SetTexture("_MainTex", tex);
        sky.SetFloat("_Mapping", 1f);          // latitude-longitude panorama
        sky.SetFloat("_ImageType", 0f);        // 360 degrees
        sky.SetFloat("_Exposure", 1.1f);
        sky.SetFloat("_Rotation", 0f);
        ReplaceAsset(sky, SettingsDir + "/SkyHDRI.mat");
        RenderSettings.skybox = sky;

        // Flat ambient is the only ambient mode that survives headless rendering reliably.
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.66f, 0.70f, 0.76f);
        RenderSettings.ambientIntensity = 1f;
        DynamicGI.UpdateEnvironment();
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        DynamicGI.UpdateEnvironment();

        Debug.Log("[LOOK] HDRI sky applied from " + path);
        return true;
    }

    static void ApplyPostProcessing()
    {
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.name = "PostVolume";

        var tonemapping = profile.Add<Tonemapping>(true);
        tonemapping.mode.Override(TonemappingMode.ACES);

        var bloom = profile.Add<Bloom>(true);
        bloom.intensity.Override(0.35f);
        bloom.threshold.Override(1.0f);
        bloom.scatter.Override(0.62f);

        var grading = profile.Add<ColorAdjustments>(true);
        grading.postExposure.Override(1.5f);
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

        // A URP camera does not run post processing unless it is asked to, and without the
        // tonemapper the HDR frame clips to white: that is what made the proof frame blow out.
        int cams = 0;
        foreach (var cam in UnityEngine.Object.FindObjectsOfType<Camera>())
        {
            var data = cam.GetComponent<UniversalAdditionalCameraData>();
            if (data == null) data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            cams++;
            Debug.Log("[LOOK] post processing on " + cam.name + ": tonemapping ACES, SMAA");
        }
        if (cams == 0) Debug.LogWarning("[LOOK] no camera to turn post processing on");
    }

    static void AddReflectionProbe()
    {
        var go = new GameObject("Shed reflection probe");
        go.transform.position = new Vector3(0f, 7f, -20f);
        var probe = go.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime;
        probe.refreshMode = ReflectionProbeRefreshMode.EveryFrame;
        probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
        probe.resolution = 128;
        probe.size = new Vector3(58f, 22f, 240f);
        probe.importance = 2;
        probe.clearFlags = ReflectionProbeClearFlags.Skybox;
    }

    static void AddFill(string name, float intensity, Color colour, Vector3 euler)
    {
        var go = new GameObject(name);
        var light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = intensity;
        light.color = colour;
        light.shadows = LightShadows.None;
        go.transform.rotation = Quaternion.Euler(euler);
    }

    static void AddInteriorLights()
    {
        // Fake bounce light: without baked GI the shed interior needs shadowless fills.
        AddFill("Skylight fill (down)", 4.2f, new Color(0.94f, 0.95f, 0.97f), new Vector3(88f, 12f, 0f));
        AddFill("Fill from open end", 2.8f, new Color(1f, 0.98f, 0.95f), new Vector3(28f, 180f, 0f));
        AddFill("Fill from facade end", 2.2f, new Color(0.95f, 0.96f, 1f), new Vector3(26f, 0f, 0f));
        AddFill("Fill across platforms", 2.6f, new Color(0.95f, 0.95f, 0.95f), new Vector3(20f, 270f, 0f));

        for (float z = -80f; z <= 40f; z += 60f)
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
