using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// Headless Android build for the Cairo-Alexandria vertical slice proof.
// Unity -batchmode -nographics -quit -projectPath <p> -executeMethod BuildAndroid.Build
public static class BuildAndroid
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    // The station scene is the game: if the scene builder has written it, that is what ships.
    // Main.unity is only the proof-cube fallback for a project where nothing else was built.
    const string GameScenePath = "Assets/Scenes/Alexandria.unity";
    const string OutputDir = "build";
    const string ApkPath = "build/TrainSlice.apk";
    const string BundleId = "com.instinct.trainslice";

    public static void Build()
    {
        int exitCode = 0;
        try
        {
            Debug.Log("[BUILD] Unity " + Application.unityVersion + " on " + Application.platform);
            Debug.Log("[BUILD] Android support present: " + BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android));

            EnsureScene();
            ConfigurePlayer();
            ConfigureSigning();
            ApplyIcon();

            Directory.CreateDirectory(OutputDir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { SceneToBuild() },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log("[BUILD] result=" + summary.result
                      + " bytes=" + summary.totalSize
                      + " errors=" + summary.totalErrors
                      + " warnings=" + summary.totalWarnings
                      + " seconds=" + summary.totalTime.TotalSeconds);

            if (summary.result != BuildResult.Succeeded) exitCode = 1;
            else if (!File.Exists(ApkPath))
            {
                Debug.LogError("[BUILD] build reported success but " + ApkPath + " is missing");
                exitCode = 1;
            }
            else
            {
                Debug.Log("[BUILD] APK at " + Path.GetFullPath(ApkPath) + " (" + new FileInfo(ApkPath).Length + " bytes)");
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[BUILD] threw: " + e);
            exitCode = 1;
        }

        EditorApplication.Exit(exitCode);
    }

    static string SceneToBuild()
    {
        if (File.Exists(GameScenePath)) return GameScenePath;
        return ScenePath;
    }

    static void EnsureScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        if (File.Exists(GameScenePath))
        {
            Debug.Log("[BUILD] building the game scene " + GameScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(GameScenePath, true) };
            return;
        }
        if (File.Exists(ScenePath))
        {
            Debug.Log("[BUILD] keeping existing scene " + ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            return;
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cameraGo = new GameObject("Main Camera");
        cameraGo.tag = "MainCamera";
        var camera = cameraGo.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.Skybox;
        cameraGo.transform.position = new Vector3(0f, 2.5f, -6f);
        cameraGo.transform.rotation = Quaternion.Euler(12f, 0f, 0f);

        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(3f, 1f, 3f);

        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "ProofCube";
        cube.transform.position = new Vector3(0f, 0.5f, 0f);
        cube.AddComponent<Spin>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Debug.Log("[BUILD] scene written to " + ScenePath);
    }

    static void ConfigurePlayer()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            Debug.Log("[BUILD] switching active build target to Android");
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        }

        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
        PlayerSettings.productName = "TrainSlice";
        PlayerSettings.companyName = "Instinct";
        // The version he installed last time and that worked was v0.3.0, so this one is above it.
        PlayerSettings.bundleVersion = "0.4.0";
        // Mono is 32-bit only: an ARM64 build needs IL2CPP, so the backend is a switch rather
        // than a constant. TRAIN_BACKEND=il2cpp gives a 64-bit build; anything else keeps the
        // smaller Mono build that runs on a 32-bit userspace.
        bool il2cpp = (System.Environment.GetEnvironmentVariable("TRAIN_BACKEND") ?? "").ToLowerInvariant() == "il2cpp";
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,
            il2cpp ? ScriptingImplementation.IL2CPP : ScriptingImplementation.Mono2x);
        // The controls sit along the bottom and the right edge, the way the mockup draws them,
        // so the game runs in landscape and does not rotate under the player's thumb.
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.Android.renderOutsideSafeArea = false;
        PlayerSettings.Android.targetArchitectures = il2cpp ? AndroidArchitecture.ARM64 : AndroidArchitecture.ARMv7;
        Debug.Log("[BUILD] backend " + (il2cpp ? "IL2CPP, ARM64" : "Mono, ARMv7"));
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
        PlayerSettings.Android.bundleVersionCode = 400;
        EditorUserBuildSettings.buildAppBundle = false;   // an APK he can sideload, not a Play bundle
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.High);
        PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release);
        PlayerSettings.stripEngineCode = true;
        Debug.Log("[BUILD] player configured: " + BundleId + " mono/ARMv7+ARM64, architectures=" + PlayerSettings.Android.targetArchitectures);
    }

    static void ApplyIcon()
    {
        const string IconPath = "Assets/Textures/AppIcon.png";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (tex == null)
        {
            Debug.LogWarning("[BUILD] no app icon at " + IconPath + "; Unity's default icon is used");
            return;
        }
        PlayerSettings.SetIcons(NamedBuildTarget.Android, new[] { tex }, IconKind.Application);
        Debug.Log("[BUILD] app icon set from " + IconPath + " (" + tex.width + "x" + tex.height + ")");
    }

    static void ConfigureSigning()
    {
        string keystore = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PATH");
        string storePass = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS");
        string alias = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_NAME");
        string aliasPass = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_PASS");

        if (string.IsNullOrEmpty(keystore) || !File.Exists(keystore))
        {
            Debug.LogWarning("[BUILD] no keystore supplied, building with the debug signature");
            PlayerSettings.Android.useCustomKeystore = false;
            return;
        }

        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = keystore;
        PlayerSettings.Android.keystorePass = storePass;
        PlayerSettings.Android.keyaliasName = alias;
        PlayerSettings.Android.keyaliasPass = aliasPass;
        Debug.Log("[BUILD] signing with " + Path.GetFileName(keystore) + " alias " + alias);
    }
}
