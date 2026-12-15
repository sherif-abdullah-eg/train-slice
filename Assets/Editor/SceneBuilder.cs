using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Builds the Cairo-Alexandria vertical slice scene: double track, Ramses-style platform,
// a loco and three coaches, in code, so it needs no hand-made assets.
// Unity -batchmode -nographics -quit -projectPath <p> -executeMethod SceneBuilder.Build
public static class SceneBuilder
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    const float TrackLength = 240f;
    const float Gauge = 1.435f;          // standard gauge, metres
    const float TrackSpacing = 4.0f;     // centre to centre of the two tracks
    const float SleeperSpacing = 0.65f;

    static Shader litShader;

    public static void Build()
    {
        int exitCode = 0;
        try
        {
            litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) litShader = Shader.Find("Standard");

            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupEnvironment();
            BuildGroundAndBallast();
            BuildTrack(-TrackSpacing / 2f, "Down line");
            BuildTrack(+TrackSpacing / 2f, "Up line");
            BuildPlatform(-1);
            BuildPlatform(+1);
            BuildStationBuilding();
            BuildTrain(-TrackSpacing / 2f);
            BuildCamera();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[SCENE] built " + ScenePath + " with double track and Ramses-style platform");
        }
        catch (Exception e)
        {
            Debug.LogError("[SCENE] threw: " + e);
            exitCode = 1;
        }

        EditorApplication.Exit(exitCode);
    }

    static void SetupEnvironment()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.62f, 0.66f, 0.72f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.78f, 0.82f, 0.87f);
        RenderSettings.fogStartDistance = 180f;
        RenderSettings.fogEndDistance = 600f;

        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.45f;
        sun.color = new Color(1f, 0.96f, 0.88f);
        sun.shadows = LightShadows.Soft;
        sunGo.transform.rotation = Quaternion.Euler(48f, -38f, 0f);
    }

    static void BuildGroundAndBallast()
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(400f, 1f, 400f);
        Paint(ground, new Color(0.72f, 0.63f, 0.47f));   // delta dust

        Box("Ballast", new Vector3(0f, 0.15f, 0f), new Vector3(13f, 0.3f, TrackLength),
            new Color(0.38f, 0.36f, 0.34f));
    }

    static void BuildTrack(float centreX, string name)
    {
        var root = new GameObject(name);
        float halfRailOffset = Gauge / 2f;

        for (float z = -TrackLength / 2f; z <= TrackLength / 2f; z += SleeperSpacing)
        {
            Box("Sleeper", new Vector3(centreX, 0.33f, z), new Vector3(2.6f, 0.18f, 0.26f),
                new Color(0.58f, 0.56f, 0.53f), root.transform);
        }

        Box("Rail L", new Vector3(centreX - halfRailOffset, 0.51f, 0f), new Vector3(0.075f, 0.17f, TrackLength),
            new Color(0.42f, 0.42f, 0.45f), root.transform);
        Box("Rail R", new Vector3(centreX + halfRailOffset, 0.51f, 0f), new Vector3(0.075f, 0.17f, TrackLength),
            new Color(0.42f, 0.42f, 0.45f), root.transform);
    }

    static void BuildPlatform(int side)
    {
        float x = side * 5.6f;
        Box("Platform", new Vector3(x, 0.55f, 0f), new Vector3(4.0f, 1.1f, TrackLength),
            new Color(0.70f, 0.68f, 0.64f));
        Box("Platform edge", new Vector3(x - side * 1.85f, 1.11f, 0f), new Vector3(0.14f, 0.02f, TrackLength),
            new Color(0.86f, 0.72f, 0.18f));

        for (float z = -100f; z <= 100f; z += 12f)
            Box("Canopy column", new Vector3(x + side * 1.5f, 2.2f, z), new Vector3(0.22f, 4.4f, 0.22f),
                new Color(0.35f, 0.38f, 0.40f));

        Box("Canopy roof", new Vector3(x + side * 0.6f, 4.45f, 0f), new Vector3(4.6f, 0.16f, TrackLength),
            new Color(0.30f, 0.33f, 0.36f));
    }

    static void BuildStationBuilding()
    {
        Box("Station building", new Vector3(12.5f, 3.2f, -6f), new Vector3(9f, 6.4f, 18f),
            new Color(0.78f, 0.74f, 0.66f));
        Box("Station entrance", new Vector3(8.1f, 1.6f, -6f), new Vector3(0.3f, 3.2f, 6f),
            new Color(0.20f, 0.22f, 0.25f));
        Box("Sign board", new Vector3(5.4f, 3.4f, -18f), new Vector3(0.15f, 0.9f, 5f),
            new Color(0.12f, 0.20f, 0.38f));
    }

    static void BuildTrain(float centreX)
    {
        var root = new GameObject("Train 2584");

        // Locomotive, GE ES30ACi style blockout: red upper, silver lower, dark bogies.
        Box("Loco body", new Vector3(centreX, 2.55f, 6f), new Vector3(3.0f, 3.1f, 19f),
            new Color(0.68f, 0.14f, 0.11f), root.transform);
        Box("Loco skirt", new Vector3(centreX, 0.95f, 6f), new Vector3(3.05f, 1.1f, 19f),
            new Color(0.72f, 0.74f, 0.75f), root.transform);
        Box("Loco nose", new Vector3(centreX, 1.9f, 15.8f), new Vector3(2.7f, 2.2f, 1.6f),
            new Color(0.66f, 0.13f, 0.10f), root.transform);
        Box("Cab glass", new Vector3(centreX, 3.5f, 14.2f), new Vector3(2.6f, 0.9f, 0.12f),
            new Color(0.10f, 0.14f, 0.18f), root.transform);
        Box("Bogie front", new Vector3(centreX, 0.55f, 12f), new Vector3(2.2f, 0.8f, 3.2f),
            new Color(0.15f, 0.15f, 0.16f), root.transform);
        Box("Bogie rear", new Vector3(centreX, 0.55f, 0f), new Vector3(2.2f, 0.8f, 3.2f),
            new Color(0.15f, 0.15f, 0.16f), root.transform);

        // Three stainless coaches with the red stripe.
        for (int i = 0; i < 3; i++)
        {
            float z = -12f - i * 26f;
            Box("Coach", new Vector3(centreX, 2.5f, z), new Vector3(3.0f, 3.4f, 24f),
                new Color(0.74f, 0.76f, 0.77f), root.transform);
            Box("Coach stripe", new Vector3(centreX, 1.35f, z), new Vector3(3.03f, 0.45f, 24f),
                new Color(0.66f, 0.13f, 0.10f), root.transform);
            Box("Coach windows", new Vector3(centreX, 3.0f, z), new Vector3(3.04f, 0.7f, 22f),
                new Color(0.12f, 0.15f, 0.19f), root.transform);
        }
    }

    static void BuildCamera()
    {
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 52f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 900f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.72f, 0.82f, 0.92f);
        camGo.transform.position = new Vector3(-5.2f, 2.2f, -26f);
        camGo.transform.LookAt(new Vector3(-2f, 1.6f, 4f));
    }

    static GameObject Box(string name, Vector3 position, Vector3 scale, Color color, Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = position;
        go.transform.localScale = scale;
        if (parent != null) go.transform.SetParent(parent, true);
        Paint(go, color);
        var collider = go.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
        return go;
    }

    static void Paint(GameObject go, Color color)
    {
        var renderer = go.GetComponent<Renderer>();
        var material = new Material(litShader);
        material.color = color;
        material.name = go.name + " material";
        renderer.sharedMaterial = material;
    }
}
