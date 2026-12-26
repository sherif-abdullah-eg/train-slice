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
    const float RailTop = 0.0f;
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

        // The station model carries its own 600 x 600 m forecourt paving as a separate object.
        // It is switched off by name, never by size: a size test also matches the whole model
        // when the importer merges the objects into one mesh, and that silently removes the
        // station from the frame.
        int disabled = 0;
        foreach (var child in station.GetComponentsInChildren<Renderer>())
        {
            if (child.gameObject.name.ToLowerInvariant().Contains("forecourt"))
            {
                Debug.Log("[ALEX] cutting back the forecourt paving: " + child.name
                          + " (" + child.bounds.size.x.ToString("F0") + " x " + child.bounds.size.z.ToString("F0") + " m)");
                child.gameObject.SetActive(false);
                disabled++;
            }
        }
        Debug.Log("[ALEX] forecourt objects switched off: " + disabled);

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

    // Rails, sleepers and ballast on the platform road, running out of the throat and away.
    static void BuildTrackStub(Transform parent)
    {
        var track = new GameObject("Platform road and the line away");
        track.transform.SetParent(parent, false);

        var ballastMat = MaterialLibrary.Get("Ballast");
        var sleeperMat = MaterialLibrary.Get("SleeperConcrete");
        var railMat = MaterialLibrary.Get("RailSteel");

        const float start = 20f;
        var length = TrackStubEnd - start;

        Box(track.transform, "Ballast bed", new Vector3(0f, -0.25f, start + length * 0.5f),
            new Vector3(3.6f, 0.5f, length), ballastMat);

        int sleepers = Mathf.FloorToInt(length / 0.65f);
        for (int i = 0; i < sleepers; i++)
        {
            float z = start + i * 0.65f;
            Box(track.transform, "Sleeper", new Vector3(0f, -0.02f, z), new Vector3(2.6f, 0.16f, 0.26f), sleeperMat);
        }

        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 0.7175f;   // 1435 mm gauge
            Box(track.transform, "Rail", new Vector3(x, 0.08f, start + length * 0.5f), new Vector3(0.07f, 0.16f, length), railMat);
        }
        Debug.Log("[ALEX] track stub: " + length.ToString("F0") + " m from z=" + start.ToString("F0") + " to z=" + TrackStubEnd.ToString("F0") + ", " + sleepers + " sleepers");
    }

    static void PlaceTrain(Transform parent)
    {
        // The coach first, then the locomotive coupled in front of it, both on the platform road
        // at X = 0 and standing at the concourse end of the shed.
        UserLoco.PlaceVehicle(parent, "Assets/Models/coach/user_coach.fbx", "coach_materials.json", "coach",
            "Egyptian coach", 25.88f, new Vector3(0f, RailTop, 74f), 0f);
        UserLoco.PlaceVehicle(parent, "Assets/Models/ge/user_ge.fbx", "ge_materials.json", "loco",
            "Egyptian diesel", 22.89f, new Vector3(0f, RailTop, 49.9f), 0f);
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
        camGo.transform.position = new Vector3(-46f, 9.5f, 8f);
        camGo.transform.LookAt(new Vector3(0f, 2.5f, 62f));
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
