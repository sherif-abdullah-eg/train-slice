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
    const float TrackLength = 200f;
    const float Gauge = 1.435f;          // standard gauge, metres
    const float TrackSpacing = 4.6f;     // centre to centre of adjacent tracks
    const int TrackCount = 11;           // Ramses: eleven tracks
    const int PlatformCount = 5;         // Ramses: five platforms
    const float SleeperSpacing = 1.3f;
    const float ShedHeight = 13f;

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
            BuildAllTracks();
            BuildAllPlatforms();
            BuildTrainshed();
            BuildEndWalls();
            BuildFacadeArch();
            BuildBenches();
            BuildTrains();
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

    static float TrackX(int index)
    {
        float total = (TrackCount - 1) * TrackSpacing;
        return -total / 2f + index * TrackSpacing;
    }

    static void BuildAllTracks()
    {
        for (int i = 0; i < TrackCount; i++) BuildTrack(TrackX(i), "Track " + (i + 1));
    }

    static void BuildAllPlatforms()
    {
        for (int p = 0; p < PlatformCount; p++)
        {
            int leftTrack = p * 2 + 1;
            float x = (TrackX(leftTrack) + TrackX(leftTrack + 1)) / 2f;
            BuildIslandPlatform(x, "Platform " + (p + 1));
        }
    }

    static void BuildIslandPlatform(float x, string name)
    {
        var root = new GameObject(name);
        Box("Deck", new Vector3(x, 0.55f, 0f), new Vector3(3.4f, 1.1f, TrackLength),
            new Color(0.72f, 0.69f, 0.64f), root.transform);
        Box("Edge L", new Vector3(x - 1.6f, 1.11f, 0f), new Vector3(0.14f, 0.02f, TrackLength),
            new Color(0.88f, 0.74f, 0.16f), root.transform);
        Box("Edge R", new Vector3(x + 1.6f, 1.11f, 0f), new Vector3(0.14f, 0.02f, TrackLength),
            new Color(0.88f, 0.74f, 0.16f), root.transform);
    }

    static void BuildTrainshed()
    {
        var shed = new GameObject("Trainshed");
        Color steel = new Color(0.85f, 0.72f, 0.16f);
        Color roofGlass = new Color(0.86f, 0.91f, 0.95f);

        float span = (TrackCount - 1) * TrackSpacing + 6f;
        float halfSpan = span / 2f;

        for (float z = -TrackLength / 2f; z <= TrackLength / 2f; z += 12f)
        {
            int segments = 14;
            for (int s = 0; s < segments; s++)
            {
                float t0 = Mathf.PI * s / segments;
                float t1 = Mathf.PI * (s + 1) / segments;
                Vector3 a = new Vector3(-Mathf.Cos(t0) * halfSpan, ShedHeight * 0.45f + Mathf.Sin(t0) * ShedHeight * 0.55f, z);
                Vector3 b = new Vector3(-Mathf.Cos(t1) * halfSpan, ShedHeight * 0.45f + Mathf.Sin(t1) * ShedHeight * 0.55f, z);
                Vector3 mid = (a + b) / 2f;
                float length = Vector3.Distance(a, b);
                var seg = Box("Truss", mid, new Vector3(0.45f, 0.45f, length), steel, shed.transform);
                seg.transform.LookAt(new Vector3(b.x, b.y, z));
                seg.transform.Rotate(0f, 90f, 0f);
            }

            Box("Column L", new Vector3(-halfSpan, ShedHeight * 0.225f, z), new Vector3(0.6f, ShedHeight * 0.45f, 0.6f), steel, shed.transform);
            Box("Column R", new Vector3(halfSpan, ShedHeight * 0.225f, z), new Vector3(0.6f, ShedHeight * 0.45f, 0.6f), steel, shed.transform);
        }

        Box("Roof L", new Vector3(-halfSpan / 2f, ShedHeight * 0.93f, 0f), new Vector3(halfSpan, 0.12f, TrackLength), roofGlass, shed.transform);
        Box("Roof R", new Vector3(halfSpan / 2f, ShedHeight * 0.93f, 0f), new Vector3(halfSpan, 0.12f, TrackLength), roofGlass, shed.transform);
        Box("Roof ridge", new Vector3(0f, ShedHeight, 0f), new Vector3(1.6f, 0.3f, TrackLength), roofGlass, shed.transform);

        for (float z = -TrackLength / 2f; z <= TrackLength / 2f; z += 12f)
        {
            Box("Purlin L", new Vector3(-halfSpan * 0.5f, ShedHeight * 0.90f, z), new Vector3(halfSpan, 0.18f, 0.18f), steel, shed.transform);
            Box("Purlin R", new Vector3(halfSpan * 0.5f, ShedHeight * 0.90f, z), new Vector3(halfSpan, 0.18f, 0.18f), steel, shed.transform);
        }
    }

    static void BuildEndWalls()
    {
        Color cream = new Color(0.87f, 0.82f, 0.70f);
        Color glass = new Color(0.30f, 0.42f, 0.52f);
        float span = (TrackCount - 1) * TrackSpacing + 6f;

        Box("End wall", new Vector3(0f, ShedHeight * 0.35f, -TrackLength / 2f - 2f),
            new Vector3(span, ShedHeight * 0.7f, 1.2f), cream);

        for (int w = -3; w <= 3; w++)
        {
            Box("Arched window", new Vector3(w * 6f, ShedHeight * 0.55f, -TrackLength / 2f - 1.35f),
                new Vector3(3.4f, 4.4f, 0.2f), glass);
            Box("Window arch", new Vector3(w * 6f, ShedHeight * 0.55f + 2.6f, -TrackLength / 2f - 1.35f),
                new Vector3(3.0f, 1.2f, 0.2f), glass);
        }
    }

    static void BuildFacadeArch()
    {
        var root = new GameObject("Facade arch");
        float z = -TrackLength / 2f - 3f;
        Color blue = new Color(0.13f, 0.35f, 0.68f);
        Color yellow = new Color(0.91f, 0.78f, 0.18f);

        for (int i = -11; i <= 11; i++)
        {
            Color c = (Mathf.Abs(i) % 2 == 0) ? blue : yellow;
            Box("Facade stripe", new Vector3(i * 2.4f, 9f, z), new Vector3(2.4f, 18f, 0.5f), c, root.transform);
        }

        for (int i = -7; i <= 7; i++)
        {
            float t = Mathf.Abs(i) / 8f;
            float y = 18f + Mathf.Cos(t * Mathf.PI / 2f) * 5.5f;
            Color c = (Mathf.Abs(i) % 2 == 0) ? yellow : blue;
            Box("Facade arch", new Vector3(i * 2.4f, y, z), new Vector3(2.4f, 1.6f, 0.5f), c, root.transform);
        }

        Box("Arch centre window", new Vector3(0f, 12f, z + 0.4f), new Vector3(9f, 8f, 0.3f),
            new Color(0.22f, 0.44f, 0.66f), root.transform);
    }

    static void BuildBenches()
    {
        var root = new GameObject("Platform furniture");
        Color wood = new Color(0.45f, 0.28f, 0.14f);
        for (int p = 0; p < PlatformCount; p++)
        {
            int leftTrack = p * 2 + 1;
            float x = (TrackX(leftTrack) + TrackX(leftTrack + 1)) / 2f;
            for (float z = -80f; z <= 80f; z += 20f)
            {
                Box("Bench seat", new Vector3(x, 1.62f, z), new Vector3(2.2f, 0.12f, 0.6f), wood, root.transform);
                Box("Bench back", new Vector3(x, 1.95f, z - 0.28f), new Vector3(2.2f, 0.5f, 0.1f), wood, root.transform);
                Box("Bench leg", new Vector3(x - 0.9f, 1.36f, z), new Vector3(0.1f, 0.5f, 0.5f), wood, root.transform);
                Box("Bench leg", new Vector3(x + 0.9f, 1.36f, z), new Vector3(0.1f, 0.5f, 0.5f), wood, root.transform);
            }
        }
    }

    static void BuildTrains()
    {
        BuildTrain(TrackX(0));
        BuildTrain(TrackX(2));
        BuildTrain(TrackX(4));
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
