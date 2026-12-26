using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// The first real frame of the game: Alexandria Masr, the station the user modelled himself,
// with the locomotive and coach standing at the platform nearest the concourse.
//
// It is deliberately its own place and not a piece of the Cairo corridor. The corridor we have
// is Ramses to Shubra, which is now the far end of the line, so there is nothing at Alexandria
// to join the station to yet. The station gets a flat site and a stretch of its own track that
// runs out of the throat into the distance, because a terminus reads as a terminus by its track
// leaving, not by a stub with a train parked on it.
public static class AlexandriaScene
{
    const string ScenePath = "Assets/Scenes/Alexandria.unity";
    const string StationObj = "Assets/Models/alexandria/alexandria_misr_station.obj";

    // From the station's own README and geometry: rail top at y = 0, platform surface 0.95 m,
    // five roads at X = 0, +/-17.1 and +/-31.1, throat ends at z = 190.
    // The roads in this model are not on the axis. From the station's own README:
    //   road 1 -38.60, road 2 -23.35, road 3 -10.85, road 4 -6.25,
    //   road 5 +6.25, road 6 +10.85, road 7 +23.35.
    // Road 5 runs between the second island platform (x -4.50 .. 4.50) and the
    // third (x 12.60 .. 21.60), so a train there stands at the second platform.
    const float RoadX = 6.25f;
    const float LocoZ = 0f;                     // the consist origin is the locomotive centre
    const float CoachZ = 24.985f;               // 11.445 + 12.94 + 0.6 m of coupler
    const float GaugeHalf = 0.7175f;

    // The station's ground is one flat surface at y = 0 and the model has no trackbed, so the
    // track is built on top of the paving: a ballast shoulder, sleepers at 0.65 m centres, and
    // the rail head standing 0.60 m proud of the paving. The train then sits on the rail head,
    // not on the ground.
    const float BallastTop = 0.28f;
    const float SleeperTop = 0.43f;
    const float RailTop = 0.602f;          // rail is 0.172 m deep, seated on the sleeper
    const float RailHeight = 0.172f;
    const float SleeperSpacing = 0.65f;
    const float SleeperLength = 2.6f;
    const float SleepersTo = 220f;         // sleepers this far; ballast and rails run on to 620
    const float PlatformTop = 0.95f;
    const float ThroatEnd = 190f;
    const float TrackStubEnd = 620f;

    public static void Build()
    {
        int exitCode = 0;
        try
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.79f, 0.85f);
            RenderSettings.fogStartDistance = 300f;
            RenderSettings.fogEndDistance = 1400f;

            var sun = new GameObject("Sun");
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.color = new Color(1f, 0.96f, 0.88f);
            light.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(42f, 140f, 0f);

            var root = new GameObject("Alexandria Masr");

            BuildGround(root.transform);
            BuildStation(root.transform);
            BuildTrackStub(root.transform);
            PlaceTrain(root.transform);
            BuildCamera();

            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[ALEX] built " + ScenePath);
        }
        catch (Exception e)
        {
            Debug.LogError("[ALEX] threw: " + e);
            exitCode = 1;
        }
        EditorApplication.Exit(exitCode);
    }

    // The station carries its own 600 x 600 m forecourt paving. It is cut back to the site in
    // the Blender pass, so what is left here is the strip the station stands on plus the ground
    // the track runs out over.
    static void BuildGround(Transform parent)
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Station site ground";
        ground.transform.SetParent(parent, false);
        ground.transform.localScale = new Vector3(90f, 1f, 90f);   // a 900 x 900 m plane, 10 m per unit
        ground.transform.position = new Vector3(0f, -0.6f, 250f);
        var material = MaterialLibrary.Get("Ground");
        var renderer = ground.GetComponent<Renderer>();
        if (material != null && renderer != null) renderer.sharedMaterial = material;
        var collider = ground.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
    }

    static void BuildStation(Transform parent)
    {
        if (!File.Exists(StationObj))
        {
            Debug.LogError("[ALEX] station OBJ missing at " + StationObj);
            return;
        }
        AssetDatabase.Refresh();
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(StationObj);
        if (asset == null)
        {
            Debug.LogError("[ALEX] the station did not import: " + StationObj);
            return;
        }
        Debug.Log("[ALEX] station asset loaded: " + asset.name);
        var station = (GameObject)UnityEngine.Object.Instantiate(asset);
        station.name = "Alexandria Masr station";
        station.transform.SetParent(parent, false);
        station.transform.localPosition = Vector3.zero;
        station.transform.localRotation = Quaternion.identity;

        AlexandriaMaterials.Apply(station);

        // The station's own forecourt paving is kept, not cut back: it is the only ground the
        // station has, it is flat at y = 0.00 as the model intends, and cutting it to the
        // footprint needs a mesh edit in Blender. Our own ground plane sits 0.6 m below it as a
        // backdrop past the edge of the paving. Nothing is switched off by size, ever: a size
        // test on this model matches the whole station when the importer merges the groups.
        var all = station.GetComponentsInChildren<Renderer>(true);
        int renderers = all.Length;
        foreach (var r in all)
        {
            Debug.Log("[ALEX]   " + r.gameObject.name + (r.gameObject.activeSelf ? "" : " (off)")
                      + ": " + r.bounds.size.x.ToString("F0") + " x " + r.bounds.size.y.ToString("F0")
                      + " x " + r.bounds.size.z.ToString("F0") + " m, " + r.sharedMaterials.Length + " slots");
        }
        var bounds = new Bounds();
        bool first = true;
        foreach (var r in station.GetComponentsInChildren<Renderer>())
        {
            if (first) { bounds = r.bounds; first = false; } else bounds.Encapsulate(r.bounds);
        }
        Debug.Log("[ALEX] station: " + renderers + " renderers, bounds " + bounds.min.ToString("F1") + " .. " + bounds.max.ToString("F1"));
    }

    // Ballast, sleepers and rails on road 5, built on top of the station's paving and running
    // out of the throat into the distance.
    static void BuildTrackStub(Transform parent)
    {
        var track = new GameObject("Road 5 and the line away");
        track.transform.SetParent(parent, false);

        var ballastMat = MaterialLibrary.Get("Ballast");
        var sleeperMat = MaterialLibrary.Get("SleeperConcrete");
        var railMat = MaterialLibrary.Get("RailSteel");

        const float start = 0f;
        var length = TrackStubEnd - start;
        var mid = start + length * 0.5f;

        // A stepped shoulder rather than a vertical wall: a wide base course and a narrower
        // crown, which is what a ballast shoulder looks like from the platform.
        Box(track.transform, "Ballast base", new Vector3(RoadX, 0.07f, mid), new Vector3(4.6f, 0.14f, length), ballastMat);
        Box(track.transform, "Ballast crown", new Vector3(RoadX, 0.21f, mid), new Vector3(3.3f, 0.14f, length), ballastMat);

        int sleepers = Mathf.FloorToInt((SleepersTo - start) / SleeperSpacing);
        for (int i = 0; i < sleepers; i++)
        {
            float z = start + i * SleeperSpacing;
            Box(track.transform, "Sleeper", new Vector3(RoadX, (BallastTop + SleeperTop) * 0.5f, z),
                new Vector3(SleeperLength, SleeperTop - BallastTop, 0.26f), sleeperMat);
        }

        for (int side = -1; side <= 1; side += 2)
        {
            float x = RoadX + side * GaugeHalf;
            Box(track.transform, "Rail", new Vector3(x, RailTop - RailHeight * 0.5f, mid),
                new Vector3(0.07f, RailHeight, length), railMat);
        }

        Debug.Log("[ALEX] track on road 5 at x=" + RoadX.ToString("F2") + ": ballast top " + BallastTop.ToString("F2")
                  + " m, sleepers " + sleepers + " at " + SleeperSpacing.ToString("F2") + " m centres to z="
                  + SleepersTo.ToString("F0") + ", rail head " + RailTop.ToString("F2")
                  + " m above the paving, running to z=" + TrackStubEnd.ToString("F0"));
        Debug.Log("[ALEX] platform surface is " + PlatformTop.ToString("F2") + " m above the paving, so "
                  + (PlatformTop - RailTop).ToString("F2") + " m above the rail head");
    }

    static void PlaceTrain(Transform parent)
    {
        // The locomotive and the coach hang off one Consist root, at fixed offsets, so the run
        // mode can move the train as one thing and the coupling cannot stretch: the coach is
        // 24.99 m behind the locomotive centre, which is half the loco, half the coach and 0.6 m
        // of coupler between them.
        var consist = new GameObject("Consist");
        consist.transform.SetParent(parent, false);
        consist.transform.position = new Vector3(RoadX, RailTop, 70f);   // wheel treads on the rail head

        var coach = UserLoco.PlaceVehicle(consist.transform, "Assets/Models/coach/user_coach.fbx", "coach_materials.json", "coach",
            "Egyptian coach", 25.88f, new Vector3(RoadX, RailTop, CoachZ), 0f);
        if (coach != null) coach.transform.localPosition = new Vector3(0f, 0f, CoachZ);

        var loco = UserLoco.PlaceVehicle(consist.transform, "Assets/Models/ge/user_ge.fbx", "ge_materials.json", "loco",
            "Egyptian diesel", 22.89f, new Vector3(RoadX, RailTop, LocoZ), 0f);
        if (loco != null) loco.transform.localPosition = new Vector3(0f, 0f, LocoZ);

        Debug.Log("[ALEX] consist: loco at z=" + LocoZ.ToString("F1") + ", coach at z=" + CoachZ.ToString("F1")
                  + ", coupling gap " + (CoachZ - LocoZ - 22.89f / 2f - 25.88f / 2f).ToString("F2") + " m");
    }

    static void BuildCamera()
    {
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 42f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 8000f;

        // Off the platform end and up, looking back at the train with the concourse and the
        // shed behind it: the train first, the station reading behind it.
        camGo.transform.position = new Vector3(-1.5f, 2.9f, 26f);
        camGo.transform.LookAt(new Vector3(RoadX, 2.3f, 95f));
    }

    static void Box(Transform parent, string name, Vector3 centre, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = centre;
        go.transform.localScale = size;
        var collider = go.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
        var renderer = go.GetComponent<Renderer>();
        if (renderer != null && material != null) renderer.sharedMaterial = material;
    }
}
