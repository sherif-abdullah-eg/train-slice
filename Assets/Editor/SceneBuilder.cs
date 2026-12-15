using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Builds the Ramses vertical slice in code: eleven tracks, five island platforms,
// the yellow lattice trainshed with a glazed roof, the cream end wall and the facade arch.
// Unity -batchmode -nographics -quit -projectPath <p> -executeMethod SceneBuilder.Build
public static class SceneBuilder
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    const float TrackLength = 200f;
    const float Gauge = 1.435f;
    const float TrackSpacing = 4.6f;
    const int TrackCount = 11;
    const int PlatformCount = 5;
    const float SleeperSpacing = 1.3f;
    const float ShedHeight = 14f;
    const float Span = (TrackCount - 1) * TrackSpacing + 7f;

    public static void Build()
    {
        int exitCode = 0;
        try
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupSun();
            BuildGroundAndBallast();
            BuildAllTracks();
            BuildAllPlatforms();
            BuildTrainshed();
            BuildEndWalls();
            BuildFacadeArch();
            BuildBenches();
            BuildCatenary();
            BuildPlatformFurniture();
            BuildPeople();
            BuildTrains();
            BuildCamera();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[SCENE] built " + ScenePath + ": " + TrackCount + " tracks, " + PlatformCount + " platforms, shed height " + ShedHeight);
        }
        catch (Exception e)
        {
            Debug.LogError("[SCENE] threw: " + e);
            exitCode = 1;
        }

        EditorApplication.Exit(exitCode);
    }

    static void SetupSun()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.72f, 0.78f, 0.85f);
        RenderSettings.fogStartDistance = 220f;
        RenderSettings.fogEndDistance = 900f;

        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 3.4f;
        sun.color = new Color(1f, 0.95f, 0.86f);
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.85f;
        sunGo.transform.rotation = Quaternion.Euler(30f, 100f, 0f);
        RenderSettings.sun = sun;
    }

    static float TrackX(int index)
    {
        float total = (TrackCount - 1) * TrackSpacing;
        return -total / 2f + index * TrackSpacing;
    }

    static void BuildGroundAndBallast()
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(600f, 1f, 600f);
        Apply(ground, "Ground", new Vector2(200f, 200f));

        Box("Ballast", new Vector3(0f, 0.15f, 0f), new Vector3(Span - 2f, 0.3f, TrackLength), "Ballast", new Vector2(6f, 40f));
    }

    static void BuildAllTracks()
    {
        for (int i = 0; i < TrackCount; i++) BuildTrack(TrackX(i), "Track " + (i + 1));
    }

    static void BuildTrack(float centreX, string name)
    {
        var root = new GameObject(name);
        float halfRailOffset = Gauge / 2f;

        for (float z = -TrackLength / 2f; z <= TrackLength / 2f; z += SleeperSpacing)
            Box("Sleeper", new Vector3(centreX, 0.33f, z), new Vector3(2.6f, 0.18f, 0.26f), "Concrete",
                new Vector2(1f, 1f), root.transform);

        Box("Rail L", new Vector3(centreX - halfRailOffset, 0.51f, 0f), new Vector3(0.08f, 0.17f, TrackLength),
            "RailSteel", new Vector2(1f, 60f), root.transform);
        Box("Rail R", new Vector3(centreX + halfRailOffset, 0.51f, 0f), new Vector3(0.08f, 0.17f, TrackLength),
            "RailSteel", new Vector2(1f, 60f), root.transform);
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
        Box("Deck", new Vector3(x, 0.62f, 0f), new Vector3(3.6f, 1.24f, TrackLength), "Concrete",
            new Vector2(2f, 60f), root.transform);
        Box("Fascia L", new Vector3(x - 1.78f, 0.52f, 0f), new Vector3(0.12f, 0.75f, TrackLength), "Concrete",
            new Vector2(1f, 60f), root.transform);
        Box("Fascia R", new Vector3(x + 1.78f, 0.52f, 0f), new Vector3(0.12f, 0.75f, TrackLength), "Concrete",
            new Vector2(1f, 60f), root.transform);
        Box("Edge L", new Vector3(x - 1.72f, 1.245f, 0f), new Vector3(0.14f, 0.02f, TrackLength), "YellowSteel",
            new Vector2(1f, 40f), root.transform);
        Box("Edge R", new Vector3(x + 1.72f, 1.245f, 0f), new Vector3(0.14f, 0.02f, TrackLength), "YellowSteel",
            new Vector2(1f, 40f), root.transform);
    }

    static void BuildTrainshed()
    {
        var shed = new GameObject("Trainshed");
        float halfSpan = Span / 2f;

        for (float z = -TrackLength / 2f; z <= TrackLength / 2f - 45f; z += 11f)
        {
            BuildArch(z, halfSpan, shed.transform);
            Box("Column L", new Vector3(-halfSpan, ShedHeight * 0.22f, z), new Vector3(0.55f, ShedHeight * 0.44f, 0.55f),
                "YellowSteel", new Vector2(1f, 4f), shed.transform);
            Box("Column R", new Vector3(halfSpan, ShedHeight * 0.22f, z), new Vector3(0.55f, ShedHeight * 0.44f, 0.55f),
                "YellowSteel", new Vector2(1f, 4f), shed.transform);
        }

        // Glazed panels follow the same arch profile as the yellow trusses.
        const float start = -TrackLength / 2f;
        const int bays = 14;
        const float bayLength = 11f;
        AddRoofGlazing(shed.transform, halfSpan, start, bays, bayLength);
    }

    static Vector3 RoofPoint(int index, int segments, float halfSpan, float z)
    {
        float t = Mathf.PI * index / segments;
        return new Vector3(-Mathf.Cos(t) * halfSpan, ShedHeight * (0.44f + Mathf.Sin(t) * 0.54f) + 0.26f, z);
    }

    static void AddRoofGlazing(Transform parent, float halfSpan, float start, int bays, float bayLength)
    {
        const int segments = 16;
        float length = bays * bayLength;
        float centerZ = start + length / 2f;
        for (int i = 0; i <= segments; i++)
        {
            var point = RoofPoint(i, segments, halfSpan, centerZ);
            Box("Glazing purlin", point, new Vector3(0.11f, 0.12f, length), "RailSteel", Vector2.one, parent);
            if (i == segments) break;
            var next = RoofPoint(i + 1, segments, halfSpan, centerZ);
            var delta = next - point;
            var angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            for (int b = 0; b < bays * 2; b++)
            {
                var center = (point + next) / 2f;
                center.z = start + (b + 0.5f) * bayLength / 2f;
                var glass = Box("Roof glazing pane", center, new Vector3(delta.magnitude - 0.07f, 0.035f, bayLength / 2f - 0.08f),
                    "RoofGlass", Vector2.one, parent);
                glass.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                NoShadow(glass);
                if (b % 2 == 1)
                {
                    center.z -= bayLength / 4f;
                    var crossbar = Box("Glazing crossbar", center, new Vector3(delta.magnitude, 0.10f, 0.10f),
                        "RailSteel", Vector2.one, parent);
                    crossbar.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                }
            }
        }
    }

    static void BuildArch(float z, float halfSpan, Transform parent)
    {
        int segments = 16;
        Vector3 previous = Vector3.zero;
        for (int s = 0; s <= segments; s++)
        {
            float t = Mathf.PI * s / segments;
            var point = new Vector3(-Mathf.Cos(t) * halfSpan,
                                    ShedHeight * 0.44f + Mathf.Sin(t) * ShedHeight * 0.54f, z);
            if (s > 0)
            {
                Vector3 direction = point - previous;
                var segment = Box("Truss", (point + previous) / 2f,
                    new Vector3(0.4f, 0.4f, direction.magnitude), "YellowSteel", new Vector2(1f, 1f), parent);
                segment.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            }
            previous = point;
        }

        // Cross bracing between the arch and the tie beam, for the lattice read.
        for (int s = 1; s < segments; s += 2)
        {
            float t = Mathf.PI * s / segments;
            var top = new Vector3(-Mathf.Cos(t) * halfSpan, ShedHeight * 0.44f + Mathf.Sin(t) * ShedHeight * 0.54f, z);
            var tie = new Vector3(top.x, ShedHeight * 0.44f, z);
            Vector3 direction = top - tie;
            if (direction.magnitude < 0.4f) continue;
            var brace = Box("Brace", (top + tie) / 2f, new Vector3(0.22f, 0.22f, direction.magnitude),
                "YellowSteel", new Vector2(1f, 1f), parent);
            brace.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.forward);
        }

        Box("Tie beam", new Vector3(0f, ShedHeight * 0.44f, z), new Vector3(halfSpan * 2f, 0.3f, 0.3f),
            "YellowSteel", new Vector2(1f, 1f), parent);
    }

    static void BuildEndWalls()
    {
        float halfSpan = Span / 2f;
        Box("End wall", new Vector3(0f, ShedHeight * 0.34f, -TrackLength / 2f - 2f),
            new Vector3(Span, ShedHeight * 0.68f, 1.2f), "CreamWall", new Vector2(8f, 4f));

        for (int w = -3; w <= 3; w++)
        {
            Box("Arched window", new Vector3(w * 6.5f, ShedHeight * 0.52f, -TrackLength / 2f - 1.35f),
                new Vector3(3.4f, 4.4f, 0.2f), "DarkGlass", new Vector2(1f, 1f));
            Box("Window arch", new Vector3(w * 6.5f, ShedHeight * 0.52f + 2.6f, -TrackLength / 2f - 1.35f),
                new Vector3(3.0f, 1.2f, 0.2f), "DarkGlass", new Vector2(1f, 1f));
        }
    }

    static void BuildFacadeArch()
    {
        var root = new GameObject("Facade arch");
        float z = -TrackLength / 2f - 3.2f;
        float halfSpan = Span / 2f;
        float springHeight = ShedHeight * 0.44f;
        float rise = ShedHeight * 0.52f;

        for (int i = -12; i <= 12; i++)
        {
            float x = i * (Span / 26f);
            float t = Mathf.Clamp01(Mathf.Abs(x) / halfSpan);
            float height = springHeight + Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)) * rise;
            Box("Facade mullion", new Vector3(x, height / 2f, z), new Vector3(0.18f, height, 0.3f),
                "YellowSteel", new Vector2(1f, 8f), root.transform);
            Box("Facade glass", new Vector3(x + Span / 52f, height / 2f, z + 0.06f),
                new Vector3(Span / 26f, height, 0.1f), "RoofGlass", new Vector2(2f, 8f), root.transform);
        }

        int segments = 22;
        Vector3 previous = Vector3.zero;
        for (int s = 0; s <= segments; s++)
        {
            float t = Mathf.PI * s / segments;
            var point = new Vector3(-Mathf.Cos(t) * halfSpan, springHeight + Mathf.Sin(t) * rise, z);
            if (s > 0)
            {
                Vector3 direction = point - previous;
                var ring = Box("Arch ring", (point + previous) / 2f, new Vector3(0.34f, 0.34f, direction.magnitude),
                    "YellowSteel", new Vector2(1f, 1f), root.transform);
                ring.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.forward);
            }
            previous = point;
        }

        for (float y = 4f; y <= springHeight; y += 4f)
            Box("Transom", new Vector3(0f, y, z), new Vector3(Span, 0.16f, 0.26f), "YellowSteel",
                new Vector2(10f, 1f), root.transform);

        Box("Facade pier L", new Vector3(-halfSpan - 1.6f, springHeight * 0.5f, z), new Vector3(3.2f, springHeight, 1.4f),
            "CreamWall", new Vector2(2f, 6f), root.transform);
        Box("Facade pier R", new Vector3(halfSpan + 1.6f, springHeight * 0.5f, z), new Vector3(3.2f, springHeight, 1.4f),
            "CreamWall", new Vector2(2f, 6f), root.transform);
        Box("Facade lintel", new Vector3(0f, springHeight + rise + 1.1f, z), new Vector3(Span + 6f, 2.2f, 1.4f),
            "CreamWall", new Vector2(8f, 1f), root.transform);
    }

    static void BuildBenches()
    {
        var root = new GameObject("Platform furniture");
        for (int p = 0; p < PlatformCount; p++)
        {
            int leftTrack = p * 2 + 1;
            float x = (TrackX(leftTrack) + TrackX(leftTrack + 1)) / 2f;
            for (float z = -85f; z <= 85f; z += 17f)
            {
                Box("Bench seat", new Vector3(x, 1.75f, z), new Vector3(2.2f, 0.12f, 0.6f), "Timber", new Vector2(1f, 1f), root.transform);
                Box("Bench back", new Vector3(x, 2.08f, z - 0.28f), new Vector3(2.2f, 0.5f, 0.1f), "Timber", new Vector2(1f, 1f), root.transform);
                Box("Bench leg L", new Vector3(x - 0.9f, 1.49f, z), new Vector3(0.1f, 0.5f, 0.5f), "Timber", new Vector2(1f, 1f), root.transform);
                Box("Bench leg R", new Vector3(x + 0.9f, 1.49f, z), new Vector3(0.1f, 0.5f, 0.5f), "Timber", new Vector2(1f, 1f), root.transform);
            }
        }
    }

    static void BuildCatenary()
    {
        var root = new GameObject("Catenary");
        for (int i = 0; i < TrackCount; i++)
        {
            float x = TrackX(i);
            Box("Contact wire", new Vector3(x, 6.2f, 0f), new Vector3(0.06f, 0.06f, TrackLength), "RailSteel",
                new Vector2(1f, 60f), root.transform);
            Box("Catenary wire", new Vector3(x, 6.9f, 0f), new Vector3(0.05f, 0.05f, TrackLength), "RailSteel",
                new Vector2(1f, 60f), root.transform);

            for (float z = -90f; z <= 90f; z += 45f)
            {
                Box("Mast", new Vector3(x + 2.85f, 3.6f, z), new Vector3(0.24f, 7.2f, 0.24f), "YellowSteel",
                    new Vector2(1f, 8f), root.transform);
                Box("Cantilever", new Vector3(x + 1.45f, 6.55f, z), new Vector3(2.9f, 0.14f, 0.14f), "YellowSteel",
                    new Vector2(4f, 1f), root.transform);
                Box("Registration arm", new Vector3(x + 0.55f, 6.05f, z), new Vector3(1.6f, 0.1f, 0.1f), "YellowSteel",
                    new Vector2(2f, 1f), root.transform);
            }
        }
    }

    static void BuildPlatformFurniture()
    {
        var root = new GameObject("Platform detail");
        for (int p = 0; p < PlatformCount; p++)
        {
            int leftTrack = p * 2 + 1;
            float x = (TrackX(leftTrack) + TrackX(leftTrack + 1)) / 2f;

            for (float z = -90f; z <= 90f; z += 30f)
            {
                Box("Lamp post", new Vector3(x + 1.1f, 2.4f, z), new Vector3(0.12f, 4.8f, 0.12f), "RailSteel",
                    new Vector2(1f, 6f), root.transform);
                Box("Lamp head", new Vector3(x + 1.1f, 4.85f, z), new Vector3(0.62f, 0.16f, 0.34f), "LampGlow",
                    new Vector2(1f, 1f), root.transform);
            }

            for (float z = -75f; z <= 75f; z += 50f)
            {
                Box("Departure board", new Vector3(x - 0.9f, 3.1f, z), new Vector3(0.14f, 1.0f, 3.0f), "DarkGlass",
                    new Vector2(1f, 1f), root.transform);
                Box("Board bracket", new Vector3(x - 0.9f, 3.75f, z), new Vector3(0.1f, 0.4f, 0.1f), "RailSteel",
                    new Vector2(1f, 1f), root.transform);
            }

            for (float z = -85f; z <= 85f; z += 34f)
            {
                Box("Litter bin", new Vector3(x + 1.35f, 1.55f, z), new Vector3(0.45f, 0.62f, 0.45f), "RailSteel",
                    new Vector2(1f, 1f), root.transform);
            }
        }
    }

    static void BuildPeople()
    {
        var root = new GameObject("People");
        string[] coats = { "CoatNavy", "CoatGrey", "CoatWhite", "CoatOlive" };
        int seed = 7;
        for (int p = 0; p < PlatformCount; p++)
        {
            int leftTrack = p * 2 + 1;
            float x = (TrackX(leftTrack) + TrackX(leftTrack + 1)) / 2f;
            for (int i = 0; i < 7; i++)
            {
                seed = seed * 1103515245 + 12345;
                float jitter = ((seed >> 16) % 100) / 100f;
                float z = -80f + i * 24f + jitter * 6f;
                float dx = (((seed >> 8) % 100) / 100f - 0.5f) * 1.6f;
                string coat = coats[Mathf.Abs(seed / 7) % coats.Length];
                var person = new GameObject("Traveller");
                person.transform.SetParent(root.transform, true);
                Box("Legs", new Vector3(x + dx, 1.55f, z), new Vector3(0.34f, 0.9f, 0.26f), "Trousers", new Vector2(1f, 1f), person.transform);
                Box("Torso", new Vector3(x + dx, 2.2f, z), new Vector3(0.44f, 0.72f, 0.28f), coat, new Vector2(1f, 1f), person.transform);
                var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                head.name = "Head";
                head.transform.SetParent(person.transform, true);
                head.transform.position = new Vector3(x + dx, 2.68f, z);
                head.transform.localScale = new Vector3(0.21f, 0.24f, 0.21f);
                Apply(head, "Skin", Vector2.one);
            }
        }
    }

    static void BuildTrains()
    {
        BuildTrain(TrackX(0), 0f);
        BuildTrain(TrackX(2), -30f);
        BuildTrain(TrackX(4), -60f);
        BuildTrain(TrackX(8), 40f);
    }

    static void BuildTrain(float centreX, float offsetZ)
    {
        var root = new GameObject("Train at " + centreX.ToString("0.0"));

        Box("Loco body", new Vector3(centreX, 2.55f, 6f + offsetZ), new Vector3(3.0f, 3.1f, 19f), "TrainRed", new Vector2(1f, 6f), root.transform);
        Box("Loco skirt", new Vector3(centreX, 0.95f, 6f + offsetZ), new Vector3(3.05f, 1.1f, 19f), "TrainSilver", new Vector2(1f, 6f), root.transform);
        Box("Loco nose", new Vector3(centreX, 1.9f, 15.8f + offsetZ), new Vector3(2.7f, 2.2f, 1.6f), "TrainRed", new Vector2(1f, 1f), root.transform);
        Box("Cab glass", new Vector3(centreX, 3.5f, 14.2f + offsetZ), new Vector3(2.6f, 0.9f, 0.12f), "DarkGlass", new Vector2(1f, 1f), root.transform);
        Box("Bogie front", new Vector3(centreX, 0.55f, 12f + offsetZ), new Vector3(2.2f, 0.8f, 3.2f), "RailSteel", new Vector2(1f, 1f), root.transform);
        Box("Bogie rear", new Vector3(centreX, 0.55f, 0f + offsetZ), new Vector3(2.2f, 0.8f, 3.2f), "RailSteel", new Vector2(1f, 1f), root.transform);

        Box("Nose slope", new Vector3(centreX, 2.95f, 15.1f + offsetZ), new Vector3(2.86f, 1.5f, 1.1f), "TrainRed", new Vector2(1f, 1f), root.transform);
        Box("Pilot", new Vector3(centreX, 0.62f, 16.5f + offsetZ), new Vector3(3.0f, 0.55f, 0.45f), "Hazard", new Vector2(4f, 1f), root.transform);
        Box("Side window band", new Vector3(centreX, 3.35f, 8f + offsetZ), new Vector3(3.04f, 0.6f, 6.5f), "DarkGlass", new Vector2(1f, 3f), root.transform);
        Box("Roof fan 1", new Vector3(centreX, 4.22f, 3f + offsetZ), new Vector3(1.3f, 0.25f, 1.3f), "RailSteel", new Vector2(1f, 1f), root.transform);
        Box("Roof fan 2", new Vector3(centreX, 4.22f, 9f + offsetZ), new Vector3(1.3f, 0.25f, 1.3f), "RailSteel", new Vector2(1f, 1f), root.transform);
        Box("Handrail L", new Vector3(centreX - 1.53f, 2.6f, 12f + offsetZ), new Vector3(0.05f, 0.05f, 8f), "YellowSteel", new Vector2(1f, 4f), root.transform);
        Box("Handrail R", new Vector3(centreX + 1.53f, 2.6f, 12f + offsetZ), new Vector3(0.05f, 0.05f, 8f), "YellowSteel", new Vector2(1f, 4f), root.transform);
        Box("Headlight L", new Vector3(centreX - 0.72f, 3.95f, 16.15f + offsetZ), new Vector3(0.3f, 0.3f, 0.12f), "LampGlow", new Vector2(1f, 1f), root.transform);
        Box("Headlight R", new Vector3(centreX + 0.72f, 3.95f, 16.15f + offsetZ), new Vector3(0.3f, 0.3f, 0.12f), "LampGlow", new Vector2(1f, 1f), root.transform);

        for (int i = 0; i < 3; i++)
        {
            float z = -12f - i * 26f + offsetZ;
            Box("Coach", new Vector3(centreX, 2.5f, z), new Vector3(3.0f, 3.4f, 24f), "TrainSilver", new Vector2(1f, 8f), root.transform);
            Box("Coach stripe", new Vector3(centreX, 1.35f, z), new Vector3(3.03f, 0.45f, 24f), "TrainRed", new Vector2(1f, 8f), root.transform);
            Box("Coach windows", new Vector3(centreX, 3.0f, z), new Vector3(3.04f, 0.7f, 22f), "DarkGlass", new Vector2(1f, 8f), root.transform);
        }
    }

    static void BuildCamera()
    {
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 45f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 1200f;
        camGo.transform.position = new Vector3(-9.2f, 2.6f, -70f);
        camGo.transform.LookAt(new Vector3(-2f, 4f, 30f));
    }

    static GameObject Box(string name, Vector3 position, Vector3 scale, string materialName, Vector2 tiling, Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = position;
        go.transform.localScale = scale;
        if (parent != null) go.transform.SetParent(parent, true);
        Apply(go, materialName, tiling);
        var collider = go.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
        return go;
    }

    static void Apply(GameObject go, string materialName, Vector2 tiling)
    {
        var material = MaterialLibrary.Get(materialName);
        var renderer = go.GetComponent<Renderer>();
        if (material == null || renderer == null)
        {
            Debug.LogWarning("[SCENE] missing material " + materialName + " on " + go.name);
            return;
        }

        // Materials are shared; tiling is baked per material, so clones keep one draw setup.
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
    }

    static void NoShadow(GameObject go)
    {
        var renderer = go.GetComponent<Renderer>();
        if (renderer != null) renderer.shadowCastingMode = ShadowCastingMode.Off;
    }
}
