using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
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
        ApplyMaterials(model, "Assets/Models/coach", "coach_materials.json", "coach");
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

    // The converted coach, standing on the running line at a given chainage, so a corridor
    // still can show a real vehicle in the real scene rather than a backdrop render.
    public static GameObject BuildOnLine(Transform parent, float s, int side)
    {
        const string path = "Assets/Models/coach/user_coach.fbx";
        if (!File.Exists(path))
        {
            Debug.LogWarning("[LOCO] no coach at " + path);
            return null;
        }
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null)
        {
            Debug.LogError("[LOCO] the coach did not import: " + path);
            return null;
        }

        var spec = new RollingStock.Spec
        {
            Name = "Egyptian coach",
            LengthMetres = 25.88f,
            WheelRadius = 0.50f,
            BuildWheelsWhenMissing = false,   // the converted asset carries its own bogeys
            Driven = false,
        };

        var root = new GameObject(spec.Name);
        root.transform.SetParent(parent, false);
        var model = (GameObject)UnityEngine.Object.Instantiate(asset);
        model.name = "coach body";
        model.transform.SetParent(root.transform, false);

        RollingStock.Fit(model, spec.LengthMetres);
        RollingStock.Attach(root, spec);

        Vector3 behind = LineExtension.PointOnLine(s - 4f, side, 0f);
        Vector3 ahead = LineExtension.PointOnLine(s + 4f, side, 0f);
        root.transform.position = LineExtension.PointOnLine(s, side, 0f) + Vector3.up * RollingStock.RailTop;
        root.transform.rotation = Quaternion.LookRotation((ahead - behind).normalized, Vector3.up);
        Debug.Log("[LOCO] coach standing at " + s.ToString("F0") + " m on side " + side);
        return root;
    }

    // The importer is not trusted with materials: it took the shape last time and left the car
    // white. Textures ship as separate files with a manifest, and every slot is wired here, so a
    // vehicle that arrives without them fails loudly instead of rendering white.
    // A material name as Unity imported it and as the Trainz config spells it are the same
    // name with different separators: '*4mstandard.pm*5fdda633*rails*m.onetex' arrives as
    // '_4mstandard.pm_5fdda633_rails_m.onetex'. Compare them with the separators flattened.
    // A named surface for a slot that has no texture, so nothing ships white. The names come
    // from the model itself: glass and windows go dark, running gear goes near black, a person's
    // clothes get a cloth colour, and anything unnamed gets a neutral grey rather than white.
    static Material PlainSurface(string name, string label, Shader shader)
    {
        string n = (name ?? "").ToLowerInvariant();
        Color tint = new Color(0.42f, 0.43f, 0.45f);
        float smoothness = 0.3f;
        if (n.Contains("glass") || n.Contains("window") || n.Contains("windscreen")) { tint = new Color(0.06f, 0.09f, 0.13f); smoothness = 0.85f; }
        else if (n.Contains("wheel") || n.Contains("bogie") || n.Contains("chassis") || n.Contains("underframe")) { tint = new Color(0.09f, 0.09f, 0.10f); smoothness = 0.25f; }
        else if (n.Contains("roof")) { tint = new Color(0.30f, 0.31f, 0.33f); smoothness = 0.2f; }
        else if (n.Contains("overall") || n.Contains("shirt") || n.Contains("trouser")) { tint = new Color(0.19f, 0.21f, 0.28f); smoothness = 0.2f; }
        else if (n.Contains("skin")) { tint = new Color(0.72f, 0.55f, 0.44f); smoothness = 0.3f; }
        else if (n.Contains("front") || n.Contains("back")) { tint = new Color(0.33f, 0.34f, 0.36f); smoothness = 0.3f; }
        else if (n.Contains("color_009") || n.Contains("color_008")) { tint = new Color(0.22f, 0.28f, 0.38f); smoothness = 0.4f; }

        var material = new Material(shader) { name = label + " plain " + (string.IsNullOrEmpty(name) ? "unnamed" : name) };
        material.SetColor("_BaseColor", tint);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", 0.05f);
        Debug.Log("[LOCO] " + label + " slot with no texture painted plain: " + (string.IsNullOrEmpty(name) ? "unnamed" : name) + " -> " + tint);
        return material;
    }

    static string NormalizeName(string name)
    {
        if (string.IsNullOrEmpty(name)) return "";
        var flat = name.Replace('*', '_').Replace(' ', '_').ToLowerInvariant();
        return flat.TrimStart('_');
    }

    public static void ApplyMaterials(GameObject model, string dir, string manifestFile, string label)
    {
        string manifestPath = dir + "/" + manifestFile;
        if (!File.Exists(manifestPath))
        {
            Debug.LogError("[LOCO] " + label + " material manifest missing at " + manifestPath);
            return;
        }

        var map = new Dictionary<string, string>();
        foreach (Match match in Regex.Matches(File.ReadAllText(manifestPath), "\"([^\"]+)\"\\s*:\\s*\"([^\"]+)\""))
            map[NormalizeName(match.Groups[1].Value)] = match.Groups[2].Value;

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) { Debug.LogError("[LOCO] no URP Lit shader for " + label); return; }

        var built = new Dictionary<string, Material>();
        var missing = new List<string>();
        var unbound = new List<int>();
        int slots = 0, textured = 0;
        foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                var source = materials[i];
                if (source == null) continue;
                slots++;
                if (!map.TryGetValue(NormalizeName(source.name), out string file)) { missing.Add(source.name); unbound.Add(i); continue; }
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/textures/" + file);
                if (texture == null) continue;
                if (!built.TryGetValue(source.name, out Material material))
                {
                    material = new Material(shader);
                    material.name = label + " " + source.name;
                    material.SetTexture("_BaseMap", texture);
                    // Running gear reads as white under a bright sun on a phone: the wheels,
                    // tyres and bogie frames get knocked back to a dark steel instead.
                    string slotName = source.name.ToLowerInvariant();
                    bool runningGear = slotName.Contains("kolpara") || slotName.Contains("blik") || slotName.Contains("podvagon");
                    material.SetColor("_BaseColor", runningGear ? new Color(0.45f, 0.45f, 0.47f) : Color.white);
                    material.SetFloat("_Smoothness", 0.32f);
                    built[source.name] = material;
                }
                materials[i] = material;
                textured++;
            }

            // A slot with no texture in the manifest used to keep whatever the importer gave it,
            // which is plain white: that is the white he sees across most of the model. Every
            // unbound slot gets a plain plausible surface instead, chosen from its own name.
            for (int i = 0; i < unbound.Count; i++)
            {
                int slot = unbound[i];
                if (slot < materials.Length)
                {
                    var source = materials[slot];
                    materials[slot] = PlainSurface(source != null ? source.name : "", label, shader);
                }
            }
            unbound.Clear();
            renderer.sharedMaterials = materials;
        }

        Debug.Log("[LOCO] " + label + " materials: " + textured + " of " + slots + " slots textured, " + built.Count + " materials built");
        if (missing.Count > 0)
            Debug.Log("[LOCO] slots with no texture in the manifest (" + missing.Count + "): " + string.Join(", ", missing.ToArray()));
        if (textured == 0) Debug.LogError("[LOCO] " + label + " has no textures assigned; the frame would show a white box");
    }

    // The complete locomotive: body and its own bogies in one asset. Its config declares the
    // bogey kuid but the mesh carries no a.bog attachment points, so the bogies sit 7.0 m either
    // side of centre, where a 22.9 m Co-Co carries them.
    public static GameObject BuildLocoOnLine(Transform parent, float s, int side)
    {
        const string dir = "Assets/Models/ge";
        const string path = dir + "/user_ge.fbx";
        if (!File.Exists(path)) { Debug.LogWarning("[LOCO] no locomotive at " + path); return null; }
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null) { Debug.LogError("[LOCO] the locomotive did not import: " + path); return null; }

        var spec = new RollingStock.Spec
        {
            Name = "Egyptian diesel",
            LengthMetres = 22.89f,
            WheelRadius = 0.482f,
            BuildWheelsWhenMissing = false,
            Driven = true,
        };

        var root = new GameObject(spec.Name);
        root.transform.SetParent(parent, false);
        var model = (GameObject)UnityEngine.Object.Instantiate(asset);
        model.name = "loco body";
        model.transform.SetParent(root.transform, false);

        RollingStock.Fit(model, spec.LengthMetres);
        ApplyMaterials(model, dir, "ge_materials.json", "loco");
        RollingStock.Attach(root, spec);

        Vector3 behind = LineExtension.PointOnLine(s - 4f, side, 0f);
        Vector3 ahead = LineExtension.PointOnLine(s + 4f, side, 0f);
        root.transform.position = LineExtension.PointOnLine(s, side, 0f) + Vector3.up * RollingStock.RailTop;
        root.transform.rotation = Quaternion.LookRotation((ahead - behind).normalized, Vector3.up);
        Debug.Log("[LOCO] locomotive standing at " + s.ToString("F0") + " m on side " + side);
        return root;
    }

    // Places a vehicle at a world position, for a scene that is not on the corridor alignment.
    public static GameObject PlaceVehicle(Transform parent, string path, string manifest, string label,
        string name, float lengthMetres, Vector3 position, float yawDegrees)
    {
        if (!File.Exists(path)) { Debug.LogWarning("[LOCO] no model at " + path); return null; }
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null) { Debug.LogError("[LOCO] did not import: " + path); return null; }

        var spec = new RollingStock.Spec
        {
            Name = name,
            LengthMetres = lengthMetres,
            WheelRadius = 0.482f,
            BuildWheelsWhenMissing = false,
            Driven = true,
        };
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        var model = (GameObject)UnityEngine.Object.Instantiate(asset);
        model.name = name + " body";
        model.transform.SetParent(root.transform, false);
        RollingStock.Fit(model, spec.LengthMetres);
        ApplyMaterials(model, Path.GetDirectoryName(path), manifest, label);
        RollingStock.Attach(root, spec);
        root.transform.position = position;
        root.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
        Debug.Log("[LOCO] " + name + " placed at " + position.ToString("F1"));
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
