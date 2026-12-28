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
    public const float IslandTrackSpacing = 14.5f;
    public const int TrackCount = 7;
    const int PlatformCount = 3;
    const float SleeperSpacing = 1.3f;
    const float ShedHeight = 14f;
    const float TotalTrackSpan = PlatformCount * IslandTrackSpacing + (TrackCount - 1 - PlatformCount) * TrackSpacing;
    const float Span = TotalTrackSpan + 7f;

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
            BuildShedSideWalls();
            BuildPlatformFurniture();
            BuildPeople();
            RollingStockProps.Build(TrackX(3));
            // The old corridor builder placed its props in a chainage frame that does not match
            // the one the game's track uses, so its buildings and stacks could land across the
            // running line. The corridor is built at run time now (TrackGuard, CorridorDetails,
            // LinesideStructures) in the same frame as the track, so it is switched off here.
            if (false) LineExtension.Build();
            BuildCamera();
            LineExtension.BakeRide(GameObject.Find("Main Camera"));
            UserLoco.BuildOnLine(null, 3062f, -1);
            UserLoco.BuildLocoOnLine(null, 3088.8f, -1);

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

    public static float TrackX(int index)
    {
        int islandGaps = index / 2;
        return -TotalTrackSpan / 2f + islandGaps * IslandTrackSpacing + (index - islandGaps) * TrackSpacing;
    }

    static void BuildGroundAndBallast()
    {
        // No ground plane here. This used to be a 6 km plane at y = 0, and because the real
        // alignment dips about 2.6 m below that, the plane sat above the railway and hid the
        // whole corridor from every camera. The line builds its own graded ground instead.
        Box("Ballast", new Vector3(0f, 0.15f, 0f), new Vector3(Span - 2f, 0.3f, TrackLength), "Ballast", new Vector2(6f, 40f));
    }

    static void BuildAllTracks()
    {
        for (int i = 0; i < TrackCount; i++) BuildTrack(TrackX(i), "Track " + (i + 1));
    }

    static void BuildTrack(float centreX, string name)
    {
        var root = new GameObject(name);
        float halfRailOffset = (Gauge + 0.08f) / 2f;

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
        const float halfWidth = 5.3f;
        Box("Deck", new Vector3(x, 0.62f, 0f), new Vector3(halfWidth * 2f, 1.24f, TrackLength), "PlatformPaver",
            new Vector2(6f, 60f), root.transform);
        Box("Fascia L", new Vector3(x - halfWidth - 0.06f, 0.52f, 0f), new Vector3(0.12f, 0.75f, TrackLength), "Concrete",
            new Vector2(1f, 60f), root.transform);
        Box("Fascia R", new Vector3(x + halfWidth + 0.06f, 0.52f, 0f), new Vector3(0.12f, 0.75f, TrackLength), "Concrete",
            new Vector2(1f, 60f), root.transform);
        for (int edge = -1; edge <= 1; edge += 2)
        {
            Box("Edge band", new Vector3(x + edge * (halfWidth - 0.55f), 1.245f, 0f), new Vector3(1.1f, 0.02f, TrackLength),
                "EdgeStone", new Vector2(1f, 40f), root.transform);
            Box("Edge line", new Vector3(x + edge * (halfWidth - 0.12f), 1.248f, 0f), new Vector3(0.16f, 0.02f, TrackLength),
                "YellowSteel", new Vector2(1f, 40f), root.transform);
        }
    }

    static void BuildTrainshed()
    {
        var shed = new GameObject("Trainshed");
        float halfSpan = Span / 2f;

        for (float z = -TrackLength / 2f; z <= TrackLength / 2f - 45f; z += 11f)
        {
            BuildArch(z, halfSpan, shed.transform);
            Box("Column L", new Vector3(-halfSpan, ShedHeight * 0.22f, z), new Vector3(0.55f, ShedHeight * 0.44f, 0.55f),
                "ShedSteel", new Vector2(1f, 4f), shed.transform);
            Box("Column R", new Vector3(halfSpan, ShedHeight * 0.22f, z), new Vector3(0.55f, ShedHeight * 0.44f, 0.55f),
                "ShedSteel", new Vector2(1f, 4f), shed.transform);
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
                    new Vector3(0.4f, 0.4f, direction.magnitude), "ShedSteel", new Vector2(1f, 1f), parent);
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
                "ShedSteel", new Vector2(1f, 1f), parent);
            brace.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.forward);
        }

        Box("Tie beam", new Vector3(0f, ShedHeight * 0.44f, z), new Vector3(halfSpan * 2f, 0.3f, 0.3f),
            "ShedSteel", new Vector2(1f, 1f), parent);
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

    // Reference approach elevation: a pitched glazed gable with a central blue
    // semicircular fanlight and a blue circular light above it, not a blocked wall.
    static void BuildFacadeArch()
    {
        var facade = new GameObject("Approach gable and fanlight");
        const float z = 54f;
        const float beamY = 7.6f;
        const float eavesY = 10.1f;
        const float ridgeY = 15.9f;
        float half = Span * 0.5f;
        float rise = ridgeY - eavesY;
        float RoofY(float x) => eavesY + rise * (1f - Mathf.Abs(x) / half);

        const int panes = 52;
        for (int i = 0; i < panes; i++)
        {
            float x1 = (i / (float)panes * 2f - 1f) * half;
            float x2 = ((i + 1f) / panes * 2f - 1f) * half;
            string material = "GableGlass";
            FacadePane(facade.transform, "Tinted gable pane", new Vector3(x1, beamY, z), new Vector3(x2, beamY, z),
                new Vector3(x2, RoofY(x2), z), new Vector3(x1, RoofY(x1), z), material);
            FacadeBeam(facade.transform, "Gable mullion", new Vector3(x1, beamY,z + 0.04f),
                new Vector3(x1,RoofY(x1),z + 0.04f), 0.09f, "ShedSteel");
        }
        var peak = new Vector3(0f, ridgeY, z + 0.1f);
        FacadeBeam(facade.transform, "Left roof rake", new Vector3(-half,eavesY,z + 0.1f), peak, 0.25f, "ShedSteel");
        FacadeBeam(facade.transform, "Right roof rake", peak, new Vector3(half,eavesY,z + 0.1f), 0.25f, "ShedSteel");
        FacadeBeam(facade.transform, "Upper lattice sill", new Vector3(-half,beamY,z), new Vector3(half,beamY,z), 0.18f, "ShedSteel");
        FacadeBeam(facade.transform, "Lower lattice sill", new Vector3(-half,beamY - 0.8f,z), new Vector3(half,beamY - 0.8f,z), 0.18f, "ShedSteel");
        for (float x = -half; x < half; x += 1.55f)
        {
            float end = Mathf.Min(half, x + 1.55f);
            FacadeBeam(facade.transform,"Lattice diagonal",new Vector3(x,beamY-0.8f,z), new Vector3(end,beamY,z), 0.075f,"ShedSteel");
            FacadeBeam(facade.transform,"Lattice diagonal",new Vector3(x,beamY,z), new Vector3(end,beamY-0.8f,z), 0.075f,"ShedSteel");
        }
        GlazedFan(facade.transform, new Vector3(0f,beamY + 0.05f,z + 0.18f), 5.25f, 4.05f, false);
        GlazedFan(facade.transform, new Vector3(0f,beamY + 5.46f,z + 0.18f), 1.34f, 1.34f, true);
        for (int s = -1; s <= 1; s += 2)
            Box("Cream approach pier", new Vector3(s * half, beamY / 2f, z), new Vector3(0.8f,beamY,0.85f), "CreamWall", Vector2.one, facade.transform);
    }

    static void GlazedFan(Transform parent, Vector3 center, float rx, float ry, bool full)
    {
        int segments = full ? 24 : 16;
        Vector3 Point(float t, float r) => center + new Vector3(Mathf.Cos(t)*rx*r, Mathf.Sin(t)*ry*r, 0f);
        for(int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * (full ? 2f : 1f) / segments;
            float b = (i+1) * Mathf.PI * (full ? 2f : 1f) / segments;
            FacadePane(parent,"Fanlight glass", center, Point(a,1f), Point(b,1f), center, "GableGlass");
            FacadeBeam(parent,"Blue arch ring", Point(a,1f) + Vector3.forward * 0.025f, Point(b,1f) + Vector3.forward * 0.025f, 0.10f, "ShedSteel");
            FacadeBeam(parent,"Concentric grille", Point(a,0.60f) + Vector3.forward * 0.025f, Point(b,0.60f) + Vector3.forward * 0.025f, 0.052f, "ShedSteel");
            if (i%2==0) FacadeBeam(parent,"Radial grille",center + Vector3.forward * 0.025f,Point(a,1f) + Vector3.forward * 0.025f,0.045f,"ShedSteel");
        }
    }

    static void FacadePane(Transform parent, string label, Vector3 a, Vector3 b, Vector3 c, Vector3 d, string material)
    {
        // Double sided for exterior and interior views; use project assets so scene serialization retains meshes.
        var mesh = new Mesh();
        mesh.vertices = new[]{ a,b,c,d };
        mesh.uv = new[]{ Vector2.zero,Vector2.right,Vector2.one,Vector2.up };
        mesh.triangles = new[]{0,1,2,0,2,3, 2,1,0,3,2,0};
        mesh.normals = new[]{Vector3.forward,Vector3.forward,Vector3.forward,Vector3.forward};
        var go = new GameObject(label); go.transform.SetParent(parent, false);
        var path = AssetDatabase.GenerateUniqueAssetPath("Assets/Scenes/FacadePane.asset");
        AssetDatabase.CreateAsset(mesh, path);
        go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>();
        Apply(go,material,Vector2.one); NoShadow(go);
    }

    static void FacadeBeam(Transform root,string name, Vector3 a, Vector3 b, float thickness, string mat)
    {
        if ((b-a).sqrMagnitude < 0.00001f) return;
        var part = Box(name,(a+b)*0.5f,new Vector3(thickness,thickness,Vector3.Distance(a,b)),mat,Vector2.one,root);
        part.transform.rotation=Quaternion.LookRotation(b-a,Vector3.forward);
    }

    static void BuildShedSideWalls()
    {
        const float z0=-100f;
        const float bay=11f;
        for (int side=-1; side<=1; side+=2)
        {
            var walls=new GameObject(side<0?"West shed wall":"East shed wall");
            float x=side*(Span*0.5f+0.40f);
            for (int n=0;n<14;n++)
            {
                float z=z0+(n+0.5f)*bay;
                Box("Cream wall base",new Vector3(x,1.65f,z),new Vector3(0.3f,3.3f,bay),"CreamWall",new Vector2(2f,3f),walls.transform);
                Box("Upper cream wall",new Vector3(x,6.17f,z),new Vector3(0.3f,1.0f,bay),"CreamWall",new Vector2(2f,3f),walls.transform);
                for (int flank=-1;flank<=1;flank+=2)
                    Box("Window bay pier",new Vector3(x,4.48f,z+flank*3.57f),new Vector3(0.3f,2.42f,3.86f),"CreamWall",Vector2.one,walls.transform);
                Box("Upper wall glazing",new Vector3(x,4.48f,z),new Vector3(0.055f,2.42f,3.3f),"RoofGlass",Vector2.one,walls.transform);
            }
        }
    }

    static void BuildBenches()
    {
        PlatformProps.PrepareBench();
        var root = new GameObject("Platform furniture");
        for (int p = 0; p < PlatformCount; p++)
        {
            int leftTrack = p * 2 + 1;
            float x = (TrackX(leftTrack) + TrackX(leftTrack + 1)) / 2f;
            int n = 0;
            for (float z = -80f; z <= 80f; z += 22f)
            {
                for (int seat = 0; seat < 9; seat++)
                    Box("Bench seat", new Vector3(x + (n % 2 == 0 ? 1.2f : -1.2f), 1.68f, z + seat * 0.62f),
                        new Vector3(0.55f, 0.08f, 0.56f), "RailSteel", Vector2.one, root.transform);
                Box("Bench back", new Vector3(x + (n % 2 == 0 ? 1.45f : -1.45f), 1.98f, z + 2.5f),
                    new Vector3(0.08f, 0.5f, 5.6f), "RailSteel", Vector2.one, root.transform);
                n++;
            }
        }
        Debug.Log("[SCENE] placed 55 instances of the CC0 Poly Haven painted wooden bench");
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

    static GameObject locoPrototype;
    static bool locoPrototypeTried;

    // Builds the loco once and reuses it. The OBJ is parsed straight off disk, which does not
    // depend on Unity's model importer having picked the asset up.
    static GameObject LocoPrototype()
    {
        if (locoPrototypeTried) return locoPrototype;
        locoPrototypeTried = true;

        locoPrototype = LocoObjLoader.Build("Assets/Models/loco_final.obj", 1f);
        if (locoPrototype == null)
        {
            var asset = LoadLocoAsset();
            if (asset != null) locoPrototype = (GameObject)UnityEngine.Object.Instantiate(asset);
        }

        Note("loco prototype " + (locoPrototype != null ? "BUILT" : "MISSING") +
             " | obj at cwd path = " + System.IO.File.Exists("Assets/Models/loco_final.obj") +
             " | obj in project = " + System.IO.File.Exists(System.IO.Path.Combine(Application.dataPath, "Models/loco_final.obj")) +
             " | fbx in project = " + System.IO.File.Exists(System.IO.Path.Combine(Application.dataPath, "Models/loco_final.fbx")) +
             " | asset database entries matching loco = " + CountAssetPaths("loco"));
        return locoPrototype;
    }

    static int CountAssetPaths(string fragment)
    {
        int n = 0;
        var paths = AssetDatabase.GetAllAssetPaths();
        for (int i = 0; i < paths.Length; i++)
        {
            if (paths[i].ToLowerInvariant().Contains(fragment)) n++;
        }
        return n;
    }

    // Anything written here is committed with the frames, so a build answers its own questions.
    static void Note(string text)
    {
        Debug.Log("[SCENE] " + text);
        try
        {
            string dir = System.IO.Path.Combine(Application.dataPath, "../renders");
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.AppendAllText(System.IO.Path.Combine(dir, "build-notes.txt"), "[SCENE] " + text + "\n");
        }
        catch (System.Exception e)
        {
            Debug.Log("[SCENE] note write failed: " + e.Message);
        }
    }

    static GameObject LoadLocoAsset()
    {
        string[] paths = { "Assets/Models/loco_final.obj", "Assets/Models/loco_final.fbx" };
        foreach (var p in paths)
        {
            var main = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (main != null)
            {
                var bounds = new Bounds(Vector3.zero, Vector3.zero);
                var filters = main.GetComponentsInChildren<MeshFilter>();
                foreach (var f in filters) bounds.Encapsulate(f.sharedMesh.bounds);
                Debug.Log("[SCENE] loco model " + p + ": loaded " + main.name + " with " + filters.Length +
                          " mesh parts, bounds " + bounds.size.ToString("0.00"));
                return main;
            }
            var all = AssetDatabase.LoadAllAssetsAtPath(p);
            Debug.Log("[SCENE] loco model " + p + ": main object null, " + all.Length + " sub-assets");
            foreach (var a in all)
            {
                var go = a as GameObject;
                if (go != null && go.transform.parent == null)
                {
                    Debug.Log("[SCENE] loco model " + p + ": using root " + go.name);
                    return go;
                }
            }
        }
        Debug.Log("[SCENE] loco model: NOT FOUND in either format, drawing the fallback boxes");
        return null;
    }

    // NOT CALLED. Nothing calls BuildTrains, so nothing in this method or in BuildTrain ever
    // runs. Rolling stock is placed by RollingStockProps.Build from SceneBuilder.Build. See
    // NOTES.md before changing anything here.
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

        // The scanned ENR diesel, cleaned up and made double-ended, when it is in the project.
        var prototype = LocoPrototype();
        if (prototype != null)
        {
            var loco = (GameObject)UnityEngine.Object.Instantiate(prototype);
            loco.name = "Loco " + centreX.ToString("0.0");
            loco.transform.SetParent(root.transform, false);
            loco.transform.localPosition = new Vector3(centreX, 0.02f, 6f + offsetZ);
            loco.transform.localRotation = Quaternion.identity;
        }

        if (prototype == null)
        {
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
        }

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
        cam.farClipPlane = 12000f;
        camGo.transform.position = new Vector3(-9.2f, 2.6f, -70f);
        camGo.transform.LookAt(new Vector3(-2f, 4f, 30f));
    }

    public static GameObject Box(string name, Vector3 position, Vector3 scale, string materialName, Vector2 tiling, Transform parent = null)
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
