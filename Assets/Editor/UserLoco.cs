using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Puts the user's own vehicle on the rails through the rolling-stock contract.
//
// Assets/Models/user_loco.(fbx|obj|glb) wins when it exists. Otherwise the scanned loco that
// is already in the project is used, so the scene always carries the vehicle the user gave us
// rather than a placeholder. Replacing the vehicle later is a file swap plus, at most, a spec
// tweak: nothing in the game code knows which model it is driving.
public static class UserLoco
{
    static readonly string[] Extensions = { ".fbx", ".obj", ".glb", ".gltf" };
    static readonly string[] Fallbacks = { "Assets/Models/loco_final.obj", "Assets/Models/loco_final.fbx" };
    const string Dir = "Assets/Models/";

    public static string FindModel()
    {
        foreach (var extension in Extensions)
        {
            string candidate = Dir + "user_loco" + extension;
            if (File.Exists(candidate)) return candidate;
        }
        foreach (var fallback in Fallbacks)
        {
            if (File.Exists(fallback)) return fallback;
        }
        return null;
    }

    public static RollingStock.Spec Spec(string modelPath)
    {
        // Length comes from the vehicle class, not from the file: a scan and a modelled asset of
        // the same class must end up the same size on the rails.
        return new RollingStock.Spec
        {
            Name = "User loco",
            LengthMetres = 20.5f,
            WheelRadius = 0.52f,
            AxleSpacing = 2.4f,
            BogieOffset = 3.6f,
            BuildWheelsWhenMissing = true,
            Driven = true,
        };
    }

    public static GameObject Build(Transform parent, Vector3 position, Quaternion rotation)
    {
        string path = FindModel();
        if (path == null)
        {
            Debug.LogError("[LOCO] no vehicle model in " + Dir);
            return null;
        }

        var spec = Spec(path);
        var root = new GameObject(spec.Name);
        root.transform.SetParent(parent, false);

        GameObject model = Load(path);
        if (model == null)
        {
            Debug.LogError("[LOCO] could not load " + path);
            UnityEngine.Object.DestroyImmediate(root);
            return null;
        }
        model.name = Path.GetFileNameWithoutExtension(path);
        model.transform.SetParent(root.transform, false);

        RollingStock.Fit(model, spec.LengthMetres);
        RollingStock.Attach(root, spec);

        root.transform.position = position;
        root.transform.rotation = rotation;
        Debug.Log("[LOCO] vehicle from " + path);
        return root;
    }

    // Rides the line a fixed distance ahead of the cab camera, so the player watches their own
    // vehicle running on the rails rather than a prop standing in a siding.
    public static GameObject BuildRiding(Transform parent)
    {
        var root = Build(parent, Vector3.zero, Quaternion.identity);
        if (root == null) return null;

        var points = new List<Vector3>();
        for (float s = -80f; s < LineExtension.Length; s += 8f) points.Add(LineExtension.PointOnLine(s, 1, 0f));

        var ride = root.AddComponent<LocoRide>();
        ride.waypoints = points.ToArray();
        ride.metresPerSecond = 16f;
        ride.leadMetres = 45f;
        ride.railTop = RollingStock.RailTop;
        Debug.Log("[LOCO] riding the line with " + points.Count + " waypoints, " + ride.leadMetres.ToString("F0") + " m ahead of the cab");
        return root;
    }

    static GameObject Load(string path)
    {
        if (path.EndsWith(".obj"))
        {
            // The OBJ parser is used first because Unity's model importer has not been resolving
            // this asset during the CI scene build. A model that arrives as FBX goes through the
            // importer, which is the normal path.
            var parsed = LocoObjLoader.Build(path, 1f);
            if (parsed != null) return parsed;
        }
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null) return null;
        var instance = (GameObject)UnityEngine.Object.Instantiate(asset);
        instance.name = asset.name;
        return instance;
    }
}
