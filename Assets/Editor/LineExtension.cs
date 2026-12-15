using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// The line north out of Ramses toward Shubra El Kheima.
//
// Everything is generated along one distance parameter, s, measured in metres from the
// north end of the Ramses platforms. The alignment is a real railway alignment: a table of
// curvature segments integrated into a path, so the line curves instead of running straight,
// and every lineside feature is placed by its distance along that path. Changing Length, the
// curve table, or the station position moves the whole line without rebuilding anything.
//
// Distance is approximate: Ramses to Shubra El Kheima is about 7 km of railway, to be
// corrected against the reference video when it arrives.
public static class LineExtension
{
    public const float Length = 7000f;        // approximate Ramses to Shubra El Kheima
    public const float Overrun = 220f;        // built past Shubra so the cut is not visible
    public const float StationEndZ = 100f;    // where the Ramses tracks stop today
    public const float RunSpacing = 4.2f;     // double-track spacing once out of the throat
    public const float ThroatLength = 260f;   // distance over which the pair converges
    public const float ShubraStart = 6600f;   // start of the Shubra El Kheima platforms
    public const float ShubraEnd = 6900f;     // end of the Shubra El Kheima platforms
    public const float BallastHalf = 6.6f;
    public const float Gauge = 1.435f;
    const float Step = 5f;

    // Gentle curves, as a real suburban alignment has. Positive radius curves right.
    static readonly float[,] Curves =
    {
        { 320f,  520f,  1800f },
        { 1150f, 320f, -1200f },
        { 2350f, 620f,  2500f },
        { 3700f, 300f, -1500f },
        { 4900f, 600f,  2200f },
        { 6100f, 500f, -1600f },
    };

    static float[] px, pz, ph;
    static int Count => px.Length;

    public static float PairCentreX => (SceneBuilder.TrackX(3) + SceneBuilder.TrackX(4)) * 0.5f;

    static void BuildPath()
    {
        int n = Mathf.CeilToInt((Length + Overrun) / Step) + 2;
        px = new float[n]; pz = new float[n]; ph = new float[n];
        float x = PairCentreX, z = StationEndZ, heading = 0f;
        for (int i = 0; i < n; i++)
        {
            float s = i * Step;
            px[i] = x; pz[i] = z; ph[i] = heading;
            float k = Curvature(s);
            heading += k * Step;
            x += Mathf.Sin(heading) * Step;
            z += Mathf.Cos(heading) * Step;
        }
    }

    static float Curvature(float s)
    {
        for (int i = 0; i < Curves.GetLength(0); i++)
        {
            float start = Curves[i, 0], len = Curves[i, 1], radius = Curves[i, 2];
            if (s >= start && s < start + len) return 1f / radius;
        }
        return 0f;
    }

    static int Index(float s)
    {
        int i = Mathf.Clamp(Mathf.FloorToInt(s / Step), 0, Count - 1);
        return i;
    }

    // The path table is built on first use, so the render pass can ask for a position
    // in a fresh editor process without re-running the scene build.
    static void EnsurePath() { if (px == null) BuildPath(); }

    public static float X(float s) { EnsurePath(); int i = Index(s); return px[i]; }
    public static float Z(float s) { EnsurePath(); int i = Index(s); return pz[i]; }
    public static float Heading(float s) { EnsurePath(); int i = Index(s); return ph[i]; }
    public static float HeadingDeg(float s) => Heading(s) * Mathf.Rad2Deg;

    static float Spacing(float s)
    {
        float t = Mathf.Clamp01(s / ThroatLength);
        t = t * t * (3f - 2f * t);
        return Mathf.Lerp(SceneBuilder.IslandTrackSpacing, RunSpacing, t);
    }

    // side -1 is the western road (southbound, Egyptian trains run on the left),
    // side +1 is the eastern road (northbound toward Shubra).
    public static Vector3 PointOnLine(float s, int side, float height)
    {
        float half = Spacing(s) * 0.5f * side;
        float h = Heading(s);
        return new Vector3(X(s) + Mathf.Cos(h) * half, height, Z(s) - Mathf.Sin(h) * half);
    }

    // Accumulates boxes into one mesh so seven kilometres of sleepers is a handful of
    // draw calls instead of tens of thousands of GameObjects.
    class Mesher
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> tris = new List<int>();

        public void Box(Vector3 centre, float yawDegrees, Vector3 size, Vector2 uvScale)
        {
            var rot = Quaternion.Euler(0f, yawDegrees, 0f);
            for (int axis = 0; axis < 3; axis++)
            {
                int b = (axis + 1) % 3, c = (axis + 2) % 3;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int start = verts.Count;
                    Vector2[] quad = { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
                    foreach (var q in quad)
                    {
                        var p = Vector3.zero;
                        p[axis] = sign * size[axis] * 0.5f;
                        p[b] = (q.x - 0.5f) * size[b];
                        p[c] = (q.y - 0.5f) * size[c];
                        verts.Add(centre + rot * p);
                        uvs.Add(new Vector2(q.x * uvScale.x, q.y * uvScale.y));
                    }
                    if (sign > 0)
                    {
                        tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
                        tris.Add(start); tris.Add(start + 2); tris.Add(start + 3);
                    }
                    else
                    {
                        tris.Add(start); tris.Add(start + 2); tris.Add(start + 1);
                        tris.Add(start); tris.Add(start + 3); tris.Add(start + 2);
                    }
                }
            }
        }

        public GameObject Commit(string name, string material, Vector2 tiling, Transform parent)
        {
            var mesh = new Mesh();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/Scenes/" + name + ".asset");
            AssetDatabase.CreateAsset(mesh, path);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialLibrary.Get(material, tiling);
            return go;
        }
    }

    static readonly float[] Crossings = { 780f, 1980f, 3180f, 4560f, 5720f };

    public static void Build()
    {
        BuildPath();
        var root = new GameObject("Line north to Shubra El Kheima");
        BuildGround(root.transform);
        BuildBallast(root.transform);
        for (int side = -1; side <= 1; side += 2) BuildTrack(root.transform, side);
        BuildCableTrough(root.transform);
        BuildBoundaryWall(root.transform);
        BuildBufferStops(root.transform);
        BuildSignals(root.transform);
        BuildKilometrePosts(root.transform);
        BuildCrossings(root.transform);
        BuildOverbridges(root.transform);
        BuildSoundBarriers(root.transform);
        BuildTracksideIndustry(root.transform);
        BuildLitter(root.transform);
        BuildThroatPointwork(root.transform);
        BuildCanal(root.transform);
        BuildTracksideBuildings(root.transform);
        BuildOuterPlatforms(root.transform);
        BuildShubraStation(root.transform);
        Debug.Log("[SCENE] north extension: " + Length + " m, " + Crossings.Length + " level crossings, Shubra platforms at " + ShubraStart + "-" + ShubraEnd);
    }

    static void BuildGround(Transform parent)
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Extension ground";
        ground.transform.SetParent(parent, false);
        ground.transform.position = new Vector3(0f, -0.03f, (StationEndZ + Length) * 0.5f);
        ground.transform.localScale = new Vector3(1500f, 1f, 1500f);
        var renderer = ground.GetComponent<Renderer>();
        renderer.sharedMaterial = MaterialLibrary.Get("Ground", new Vector2(240f, 240f));
        Object.DestroyImmediate(ground.GetComponent<Collider>());
    }

    static void BuildBallast(Transform parent)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            var m = new Mesher();
            for (float s = 0f; s < Length + Overrun; s += Step)
            {
                float mid = s + Step * 0.5f;
                var p = PointOnLine(mid, side, 0.16f);
                m.Box(p, HeadingDeg(mid), new Vector3(5.6f, 0.32f, Step + 0.6f), new Vector2(2f, 2f));
                var shoulder = PointOnLine(mid, side, 0.06f);
                m.Box(shoulder, HeadingDeg(mid), new Vector3(8.2f, 0.12f, Step + 0.6f), new Vector2(2f, 2f));
            }
            m.Commit("Ballast " + (side < 0 ? "west" : "east"), "Ballast", new Vector2(2f, 20f), parent);
        }
    }

    static void BuildTrack(Transform parent, int side)
    {
        float halfRail = (Gauge + 0.08f) / 2f;
        var sleepers = new Mesher();
        for (float s = 0f; s < Length + Overrun; s += 1.3f)
        {
            var p = PointOnLine(s, side, 0.33f);
            sleepers.Box(p, HeadingDeg(s), new Vector3(2.6f, 0.18f, 0.26f), new Vector2(1f, 1f));
        }
        sleepers.Commit("Sleepers " + (side < 0 ? "west" : "east"), "Concrete", new Vector2(1f, 1f), parent);

        var rails = new Mesher();
        const float railStep = 10f;
        for (float s = 0f; s < Length + Overrun; s += railStep)
        {
            float mid = s + railStep * 0.5f;
            float h = Heading(mid);
            float yaw = h * Mathf.Rad2Deg;
            var right = new Vector3(Mathf.Cos(h), 0f, -Mathf.Sin(h));
            var centre = new Vector3(X(mid), 0.51f, Z(mid)) + right * (Spacing(mid) * 0.5f * side);
            rails.Box(centre - right * halfRail, yaw, new Vector3(0.08f, 0.17f, railStep + 0.3f), new Vector2(1f, 4f));
            rails.Box(centre + right * halfRail, yaw, new Vector3(0.08f, 0.17f, railStep + 0.3f), new Vector2(1f, 4f));
        }
        rails.Commit("Rails " + (side < 0 ? "west" : "east"), "RailSteel", new Vector2(1f, 60f), parent);
    }

    static void BuildCableTrough(Transform parent)
    {
        var m = new Mesher();
        for (float s = 0f; s < Length + Overrun; s += Step)
        {
            var p = PointOnLine(s, 1, 0.18f) + new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s))) * 5.4f;
            m.Box(p, HeadingDeg(s), new Vector3(0.5f, 0.36f, Step + 0.4f), new Vector2(1f, 2f));
        }
        m.Commit("Cable trough", "Concrete", new Vector2(1f, 4f), parent);
    }

    static bool NearCrossing(float s)
    {
        foreach (float c in Crossings) if (Mathf.Abs(s - c) < 12f) return true;
        return false;
    }

    static void BuildBoundaryWall(Transform parent)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            var m = new Mesher();
            for (float s = 0f; s < Length + Overrun; s += 10f)
            {
                if (NearCrossing(s) || InSoundBarrier(s)) continue;
                var p = PointOnLine(s, side, 0.95f) + new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s))) * (9.4f * side);
                m.Box(p, HeadingDeg(s), new Vector3(0.32f, 1.9f, 10.2f), new Vector2(2f, 1f));
                if (Mathf.Abs(s % 40f) < 0.1f)
                    m.Box(p + Vector3.up * 0.12f, HeadingDeg(s), new Vector3(0.5f, 2.1f, 0.5f), Vector2.one);
            }
            m.Commit("Boundary wall " + (side < 0 ? "west" : "east"), "CreamWall", new Vector2(4f, 1f), parent);
        }
    }

    static void BuildBufferStops(Transform parent)
    {
        var root = new GameObject("Buffer stops");
        root.transform.SetParent(parent, false);
        for (int t = 0; t < 11; t++)
        {
            if (t == 3 || t == 4) continue;
            float x = SceneBuilder.TrackX(t);
            SceneBuilder.Box("Buffer stop", new Vector3(x, 0.9f, StationEndZ - 6f), new Vector3(3.2f, 1.1f, 1.4f),
                "Concrete", Vector2.one, root.transform);
            SceneBuilder.Box("Buffer beam", new Vector3(x, 1.5f, StationEndZ - 5.4f), new Vector3(3.0f, 0.5f, 0.35f),
                "Hazard", new Vector2(4f, 1f), root.transform);
        }
    }

    static void BuildSignals(Transform parent)
    {
        var root = new GameObject("Signals");
        root.transform.SetParent(parent, false);
        var red = Lens("Red", new Color(0.95f, 0.12f, 0.10f));
        var amber = Lens("Amber", new Color(1f, 0.62f, 0.08f));
        var green = Lens("Green", new Color(0.18f, 0.92f, 0.38f));
        float[] at = { 70f, 760f, 1560f, 2460f, 3360f, 4360f, 5360f, 6280f };
        for (int i = 0; i < at.Length; i++)
        {
            float s = at[i];
            int side = i % 2 == 0 ? 1 : -1;
            var basePos = PointOnLine(s, side, 0f) + new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s))) * (6.4f * side);
            SceneBuilder.Box("Signal post", basePos + Vector3.up * 2.4f, new Vector3(0.2f, 4.8f, 0.2f), "RailSteel",
                Vector2.one, root.transform);
            var head = basePos + Vector3.up * 4.3f;
            SceneBuilder.Box("Signal head", head, new Vector3(0.5f, 1.5f, 0.3f), "RailSteel", Vector2.one, root.transform);
            float facing = HeadingDeg(s) + 180f;
            var rot = Quaternion.Euler(0f, facing, 0f);
            for (int l = 0; l < 3; l++)
            {
                var lens = GameObject.CreatePrimitive(PrimitiveType.Cube);
                lens.name = "Signal lens";
                lens.transform.SetParent(root.transform, false);
                lens.transform.position = head + new Vector3(0f, 0.48f - l * 0.48f, 0f) + rot * Vector3.forward * 0.17f;
                lens.transform.rotation = rot;
                lens.transform.localScale = new Vector3(0.26f, 0.26f, 0.06f);
                lens.GetComponent<Renderer>().sharedMaterial = l == 2 ? green : (l == 1 ? amber : red);
                Object.DestroyImmediate(lens.GetComponent<Collider>());
            }
            SceneBuilder.Box("Relay cabinet", basePos + Vector3.up * 0.8f + new Vector3(0f, 0f, -1.6f),
                new Vector3(0.9f, 1.6f, 0.6f), "Concrete", Vector2.one, root.transform);
        }
    }

    static void BuildKilometrePosts(Transform parent)
    {
        var m = new Mesher();
        for (float s = 500f; s < Length; s += 500f)
        {
            var p = PointOnLine(s, -1, 0.5f) + new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s))) * -6.9f;
            m.Box(p, HeadingDeg(s), new Vector3(0.24f, 1.0f, 0.08f), Vector2.one);
        }
        m.Commit("Kilometre posts", "CreamWall", Vector2.one, parent);
    }

    static void BuildCrossings(Transform parent)
    {
        var root = new GameObject("Level crossings");
        root.transform.SetParent(parent, false);
        var asphalt = Surface("Asphalt", new Color(0.19f, 0.19f, 0.20f), 0.18f);
        foreach (float s in Crossings)
        {
            float yaw = HeadingDeg(s);
            var rot = Quaternion.Euler(0f, yaw, 0f);
            var centre = new Vector3(X(s), 0.34f, Z(s));
            var road = GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.name = "Crossing road";
            road.transform.SetParent(root.transform, false);
            road.transform.position = centre;
            road.transform.rotation = rot;
            road.transform.localScale = new Vector3(52f, 0.12f, 9f);
            road.GetComponent<Renderer>().sharedMaterial = asphalt;
            Object.DestroyImmediate(road.GetComponent<Collider>());

            for (int side = -1; side <= 1; side += 2)
            {
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    var post = centre + rot * new Vector3(4.6f * side, 0f, 5.4f * dir);
                    SceneBuilder.Box("Crossing post", post + Vector3.up * 1.1f, new Vector3(0.18f, 2.2f, 0.18f),
                        "RailSteel", Vector2.one, root.transform);
                    SceneBuilder.Box("Crossing boom", post + Vector3.up * 2.0f, new Vector3(4.2f, 0.16f, 0.16f),
                        "Hazard", new Vector2(4f, 1f), root.transform);
                }
                SceneBuilder.Box("Crossing lamp", centre + rot * new Vector3(6.0f * side, 0f, 0f) + Vector3.up * 2.6f,
                    new Vector3(0.4f, 0.4f, 0.4f), "LampGlow", Vector2.one, root.transform);
            }
            var hut = centre + rot * new Vector3(9.5f, 0f, 6.5f);
            SceneBuilder.Box("Crossing hut", hut + Vector3.up * 1.4f, new Vector3(2.6f, 2.8f, 2.4f), "CreamWall",
                new Vector2(2f, 1f), root.transform);
            SceneBuilder.Box("Crossing hut roof", hut + Vector3.up * 2.9f, new Vector3(3.0f, 0.2f, 2.8f), "Concrete",
                Vector2.one, root.transform);
        }
    }

    static void BuildCanal(Transform parent)
    {
        var root = new GameObject("Canal");
        root.transform.SetParent(parent, false);
        var water = Surface("CanalWater", new Color(0.16f, 0.29f, 0.28f), 0.82f);
        for (float s = 2150f; s < 3650f; s += Step)
        {
            var p = new Vector3(X(s), -0.55f, Z(s)) + new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s))) * -34f;
            var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name = "Canal water";
            strip.transform.SetParent(root.transform, false);
            strip.transform.position = p;
            strip.transform.rotation = Quaternion.Euler(0f, HeadingDeg(s), 0f);
            strip.transform.localScale = new Vector3(42f, 0.1f, Step + 0.5f);
            strip.GetComponent<Renderer>().sharedMaterial = water;
            Object.DestroyImmediate(strip.GetComponent<Collider>());

            var bank = new Vector3(X(s), 0.35f, Z(s)) + new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s))) * -11.5f;
            SceneBuilder.Box("Canal bank", bank, new Vector3(2.4f, 0.8f, Step + 0.4f), "Concrete", Vector2.one, root.transform);
        }
    }

    static readonly float[,] BarrierRanges = { { 1250f, 2150f }, { 4250f, 4950f } };

    static bool InSoundBarrier(float s)
    {
        for (int i = 0; i < BarrierRanges.GetLength(0); i++)
            if (s >= BarrierRanges[i, 0] && s < BarrierRanges[i, 1]) return true;
        return false;
    }

    // Concrete sound-barrier panels with the tapered cap seen along the real corridor.
    static void BuildSoundBarriers(Transform parent)
    {
        var root = new GameObject("Sound barriers");
        root.transform.SetParent(parent, false);
        var m = new Mesher();
        for (int side = -1; side <= 1; side += 2)
        {
            for (float s = 0f; s < Length; s += 4f)
            {
                if (!InSoundBarrier(s) || NearCrossing(s)) continue;
                var across = new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s)));
                var p = PointOnLine(s, side, 1.45f) + across * (9.4f * side);
                m.Box(p, HeadingDeg(s), new Vector3(0.26f, 2.9f, 3.9f), new Vector2(1f, 1f));
                m.Box(p + Vector3.up * 1.5f, HeadingDeg(s), new Vector3(0.34f, 0.22f, 4.1f), Vector2.one);
            }
        }
        m.Commit("Sound barrier panels", "PanelConcrete", new Vector2(2f, 1f), parent);
    }

    static void BuildOverbridges(Transform parent)
    {
        var root = new GameObject("Road overbridges");
        root.transform.SetParent(parent, false);
        foreach (float s in new float[] { 430f, 3900f })
        {
            var rot = Quaternion.Euler(0f, HeadingDeg(s), 0f);
            var across = new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s)));
            var centre = new Vector3(X(s), 7.0f, Z(s));
            var deck = SceneBuilder.Box("Overbridge deck", centre, new Vector3(30f, 1.1f, 9f), "Concrete",
                new Vector2(6f, 2f), root.transform);
            deck.transform.rotation = rot;
            for (int side = -1; side <= 1; side += 2)
            {
                var parapet = SceneBuilder.Box("Overbridge parapet", centre + Vector3.up * 0.85f + rot * new Vector3(0f, 0f, side * 4.3f),
                    new Vector3(30f, 1.1f, 0.4f), "PanelConcrete", Vector2.one, root.transform);
                parapet.transform.rotation = rot;
                var pier = SceneBuilder.Box("Overbridge pier", centre + across * (11f * side) + Vector3.down * 3.7f,
                    new Vector3(2.2f, 4.6f, 8.4f), "Concrete", Vector2.one, root.transform);
                pier.transform.rotation = rot;
            }
        }
    }

    // A blue-roofed workshop and a green construction fence, as in the leaving-Cairo footage.
    static void BuildTracksideIndustry(Transform parent)
    {
        var root = new GameObject("Trackside industry");
        root.transform.SetParent(parent, false);
        float s = 270f;
        var across = new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s)));
        var basePos = new Vector3(X(s), 0f, Z(s)) + across * -26f;
        SceneBuilder.Box("Industrial shed", basePos + Vector3.up * 6f, new Vector3(22f, 12f, 44f), "CreamWall",
            new Vector2(6f, 3f), root.transform);
        var roof = SceneBuilder.Box("Industrial shed roof", basePos + Vector3.up * 12.4f, new Vector3(24f, 0.5f, 46f),
            "RoofBlue", new Vector2(8f, 8f), root.transform);
        roof.transform.rotation = Quaternion.Euler(0f, HeadingDeg(s), 0f);

        var m = new Mesher();
        for (float f = 150f; f < 330f; f += 3f)
        {
            var acrossF = new Vector3(Mathf.Cos(Heading(f)), 0f, -Mathf.Sin(Heading(f)));
            var p = PointOnLine(f, -1, 1.15f) + acrossF * -11.5f;
            m.Box(p, HeadingDeg(f), new Vector3(0.08f, 2.3f, 2.9f), Vector2.one);
        }
        m.Commit("Construction fence", "FenceGreen", new Vector2(1f, 1f), parent);
    }

    // Continuous urban frontage: brick blocks packed against the corridor on both sides,
    // with window bands on every face and the rooftop clutter the reference shows.
    static void BuildTracksideBuildings(Transform parent)
    {
        var root = new GameObject("Trackside buildings");
        root.transform.SetParent(parent, false);
        var walls = new Mesher();
        var glass = new Mesher();
        var tanks = new Mesher();
        var shutters = new Mesher();
        int seed = 11;
        for (float s0 = 60f; s0 < Length - 80f; s0 += 46f)
        {
            if (NearCrossing(s0)) continue;
            for (int side = -1; side <= 1; side += 2)
            {
                seed = seed * 1103515245 + 12345;
                int count = 1 + Mathf.Abs(seed >> 9) % 2;
                for (int k = 0; k < count; k++)
                {
                    seed = seed * 1103515245 + 12345;
                    float s = s0 + k * 20f + (Mathf.Abs(seed >> 16) % 100) * 0.12f;
                    float off = (14f + (Mathf.Abs(seed >> 8) % 100) * 0.22f) * side;
                    float h = 9f + Mathf.Abs(seed >> 12) % 12;
                    float w = 12f + Mathf.Abs(seed >> 3) % 14;
                    float d = 10f + Mathf.Abs(seed >> 5) % 10;
                    float yaw = HeadingDeg(s) + 90f;
                    var rot = Quaternion.Euler(0f, yaw, 0f);
                    var across = new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s)));
                    var p = new Vector3(X(s), h * 0.5f, Z(s)) + across * off;
                    walls.Box(p, yaw, new Vector3(w, h, d), new Vector2(4f, 5f));
                    for (int floor = 0; floor < 6; floor++)
                    {
                        float y = 2.2f + floor * 2.9f;
                        if (y > h - 1.6f) break;
                        var band = p + Vector3.up * (y - h * 0.5f);
                        glass.Box(band + rot * new Vector3(0f, 0f, d * 0.5f + 0.02f), yaw, new Vector3(w * 0.74f, 1.2f, 0.08f), Vector2.one);
                        glass.Box(band - rot * new Vector3(0f, 0f, d * 0.5f + 0.02f), yaw, new Vector3(w * 0.74f, 1.2f, 0.08f), Vector2.one);
                        glass.Box(band + rot * new Vector3(w * 0.5f + 0.02f, 0f, 0f), yaw, new Vector3(0.08f, 1.2f, d * 0.7f), Vector2.one);
                        glass.Box(band - rot * new Vector3(w * 0.5f + 0.02f, 0f, 0f), yaw, new Vector3(0.08f, 1.2f, d * 0.7f), Vector2.one);
                    }
                    shutters.Box(p + Vector3.down * (h * 0.5f - 1.7f) + rot * new Vector3(0f, 0f, d * 0.5f + 0.07f), yaw,
                        new Vector3(w * 0.78f, 3.4f, 0.1f), Vector2.one);
                    tanks.Box(p + Vector3.up * (h * 0.5f + 0.6f) + rot * new Vector3(w * 0.2f, 0f, d * 0.15f), yaw,
                        new Vector3(1.5f, 1.2f, 1.5f), Vector2.one);
                    tanks.Box(p + Vector3.up * (h * 0.5f + 0.5f) + rot * new Vector3(-w * 0.22f, 0f, -d * 0.12f), yaw,
                        new Vector3(1.1f, 1.0f, 1.8f), Vector2.one);
                }
            }
        }
        walls.Commit("Brick blocks", "BrickWall", new Vector2(4f, 5f), parent);
        glass.Commit("Brick block windows", "DarkGlass", Vector2.one, parent);
        tanks.Commit("Rooftop tanks", "Concrete", Vector2.one, parent);
        shutters.Commit("Shopfront shutters", "RailSteel", Vector2.one, parent);
        Debug.Log("[SCENE] urban frontage built on both sides of the corridor");
    }

    // Litter along the ballast shoulders, as in the footage: the corridor is never clean.
    static void BuildLitter(Transform parent)
    {
        var m = new Mesher();
        int seed = 5;
        for (float s = 40f; s < Length; s += 7f)
        {
            seed = seed * 1103515245 + 12345;
            int n = 1 + Mathf.Abs(seed >> 7) % 3;
            for (int i = 0; i < n; i++)
            {
                seed = seed * 1103515245 + 12345;
                float off = ((Mathf.Abs(seed >> 9) % 100) / 100f - 0.5f) * 17f;
                float along = s + (Mathf.Abs(seed >> 3) % 100) * 0.06f;
                var across = new Vector3(Mathf.Cos(Heading(along)), 0f, -Mathf.Sin(Heading(along)));
                var p = new Vector3(X(along), 0.2f, Z(along)) + across * off;
                float w = 0.16f + (Mathf.Abs(seed >> 5) % 100) * 0.004f;
                m.Box(p, HeadingDeg(along) + Mathf.Abs(seed) % 90, new Vector3(w, 0.06f, w * 1.4f), Vector2.one);
            }
        }
        m.Commit("Lineside litter", "CreamWall", Vector2.one, parent);
    }

    // Dense pointwork in the platform area, as in the footage shot leaving the platforms.
    static void BuildThroatPointwork(Transform parent)
    {
        var root = new GameObject("Ramses throat pointwork");
        root.transform.SetParent(parent, false);
        var m = new Mesher();
        int[] pairs = { 0, 2, 4, 6, 8 };
        foreach (int i in pairs)
        {
            float x1 = SceneBuilder.TrackX(i), x2 = SceneBuilder.TrackX(i + 1);
            for (int dir = 0; dir < 2; dir++)
            {
                float z1 = dir == 0 ? 38f : 62f;
                float z2 = z1 + 26f;
                var a = new Vector3(x1, 0.51f, z1);
                var b = new Vector3(x2, 0.51f, z2);
                var delta = b - a;
                float yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                float len = delta.magnitude;
                var mid = (a + b) * 0.5f;
                var right = new Vector3(Mathf.Cos(yaw * Mathf.Deg2Rad), 0f, -Mathf.Sin(yaw * Mathf.Deg2Rad));
                m.Box(mid - right * 0.7175f, yaw, new Vector3(0.08f, 0.17f, len), new Vector2(1f, 4f));
                m.Box(mid + right * 0.7175f, yaw, new Vector3(0.08f, 0.17f, len), new Vector2(1f, 4f));
                for (float t = 0f; t <= 1f; t += 1.3f / len)
                    m.Box(Vector3.Lerp(a, b, t) + Vector3.down * 0.18f, yaw, new Vector3(2.6f, 0.18f, 0.26f), Vector2.one);
            }
        }
        m.Commit("Throat crossovers", "RailSteel", new Vector2(1f, 60f), parent);
    }

    static void BuildShubraStation(Transform parent)
    {
        var root = new GameObject("Shubra El Kheima");
        root.transform.SetParent(parent, false);
        float mid = (ShubraStart + ShubraEnd) * 0.5f;
        float yaw = HeadingDeg(mid);
        var rot = Quaternion.Euler(0f, yaw, 0f);
        float length = ShubraEnd - ShubraStart;
        var across = new Vector3(Mathf.Cos(Heading(mid)), 0f, -Mathf.Sin(Heading(mid)));

        for (int side = -1; side <= 1; side += 2)
        {
            var centre = PointOnLine(mid, side, 0f) + across * (3.9f * side);
            SceneBuilder.Box("Shubra platform", centre + Vector3.up * 0.55f, new Vector3(3.2f, 1.1f, length), "Concrete",
                new Vector2(2f, 20f), root.transform);
            SceneBuilder.Box("Platform edge line", centre + Vector3.up * 1.11f + across * (-1.45f * side),
                new Vector3(0.16f, 0.03f, length), "YellowSteel", new Vector2(1f, 20f), root.transform);
            SceneBuilder.Box("Platform fascia", centre + Vector3.up * 0.5f + across * (1.62f * side),
                new Vector3(0.14f, 1.0f, length), "Concrete", new Vector2(1f, 20f), root.transform);

            float canopyStart = mid - 100f, canopyEnd = mid + 100f;
            var canopyCentre = PointOnLine(mid, side, 0f) + across * (3.4f * side);
            SceneBuilder.Box("Canopy roof", canopyCentre + Vector3.up * 4.6f, new Vector3(4.8f, 0.18f, canopyEnd - canopyStart),
                "YellowSteel", new Vector2(2f, 20f), root.transform);
            for (float s = canopyStart; s <= canopyEnd; s += 12f)
            {
                var post = PointOnLine(s, side, 0f) + across * (4.9f * side);
                SceneBuilder.Box("Canopy post", post + Vector3.up * 2.3f, new Vector3(0.22f, 4.6f, 0.22f), "RailSteel",
                    Vector2.one, root.transform);
                SceneBuilder.Box("Canopy beam", post + Vector3.up * 4.4f, new Vector3(1.4f, 0.16f, 0.16f), "RailSteel",
                    Vector2.one, root.transform);
            }

            for (int end = 0; end < 2; end++)
            {
                float s = end == 0 ? canopyStart + 8f : canopyEnd - 8f;
                var post = PointOnLine(s, side, 0f) + across * (4.2f * side);
                SceneBuilder.Box("Name board", post + Vector3.up * 2.6f, new Vector3(0.12f, 1.0f, 3.6f), "CreamWall",
                    Vector2.one, root.transform);
                SceneBuilder.Box("Name board band", post + Vector3.up * 2.95f, new Vector3(0.15f, 0.3f, 3.6f), "BlueEnamel",
                    Vector2.one, root.transform);
                SceneBuilder.Box("Board post", post + Vector3.up * 1.1f, new Vector3(0.16f, 2.2f, 0.16f), "RailSteel",
                    Vector2.one, root.transform);
            }
        }

        var bridgeCentre = new Vector3(X(mid), 6.2f, Z(mid));
        var deck = SceneBuilder.Box("Footbridge deck", bridgeCentre, new Vector3(17f, 0.3f, 1.2f), "Concrete", Vector2.one, root.transform);
        deck.transform.rotation = rot;
        for (int side = -1; side <= 1; side += 2)
        {
            SceneBuilder.Box("Footbridge stairs", bridgeCentre + across * (8.2f * side) + Vector3.up * -2.0f,
                new Vector3(3.2f, 4.4f, 1.6f), "Concrete", Vector2.one, root.transform);
            SceneBuilder.Box("Footbridge column", bridgeCentre + across * (4.2f * side) + Vector3.up * -2.9f,
                new Vector3(0.5f, 2.2f, 0.5f), "Concrete", Vector2.one, root.transform);
        }

        var building = PointOnLine(mid + 40f, 1, 0f) + across * 15f;
        SceneBuilder.Box("Shubra station building", building + Vector3.up * 4f, new Vector3(9f, 8f, 34f), "CreamWall",
            new Vector2(6f, 3f), root.transform);
        SceneBuilder.Box("Station entrance canopy", building + Vector3.up * 3.2f + across * -5.5f, new Vector3(3.5f, 0.2f, 20f),
            "Concrete", Vector2.one, root.transform);
        Debug.Log("[SCENE] Shubra El Kheima: platforms " + ShubraStart + "-" + ShubraEnd + ", canopy, name boards, footbridge");
    }

    // Ramses: the uncovered platforms that sit outside the trainshed on the Delta side.
    // Four islands on their own roads, open to the sky, with light flat canopies, a footbridge
    // and stairs, so the group reads as a separate part of the station rather than more shed.
    public const float YardStartX = 37f;
    const float YardPairSpacing = 4.6f;

    static void BuildOuterPlatforms(Transform parent)
    {
        var root = new GameObject("Ramses uncovered platforms");
        root.transform.SetParent(parent, false);
        float yardWidth = 4f * (SceneBuilder.IslandTrackSpacing + YardPairSpacing) - YardPairSpacing + 4f;
        SceneBuilder.Box("Outer yard ballast", new Vector3(YardStartX + yardWidth * 0.5f - 1f, 0.15f, 0f),
            new Vector3(yardWidth, 0.3f, 200f), "Ballast", new Vector2(6f, 40f), root.transform);

        for (int p = 0; p < 4; p++)
        {
            float left = YardStartX + p * (SceneBuilder.IslandTrackSpacing + YardPairSpacing);
            float right = left + SceneBuilder.IslandTrackSpacing;
            float centre = (left + right) * 0.5f;
            YardTrack(root.transform, left);
            YardTrack(root.transform, right);

            SceneBuilder.Box("Outer platform", new Vector3(centre, 0.5f, -10f), new Vector3(3.4f, 1.0f, 160f),
                "Concrete", new Vector2(2f, 40f), root.transform);
            for (int edge = -1; edge <= 1; edge += 2)
                SceneBuilder.Box("Outer platform edge", new Vector3(centre + edge * 1.66f, 1.01f, -10f),
                    new Vector3(0.12f, 0.03f, 160f), "YellowSteel", new Vector2(1f, 40f), root.transform);

            // A light flat canopy over the middle of the platform, not the shed's arched roof.
            SceneBuilder.Box("Outer canopy", new Vector3(centre, 4.2f, -10f), new Vector3(4.6f, 0.14f, 70f),
                "CreamWall", new Vector2(4f, 20f), root.transform);
            for (float z = -45f; z <= 25f; z += 10f)
            {
                SceneBuilder.Box("Outer canopy post", new Vector3(centre - 1.9f, 2.6f, z), new Vector3(0.18f, 4.2f, 0.18f),
                    "RailSteel", Vector2.one, root.transform);
                SceneBuilder.Box("Outer canopy post", new Vector3(centre + 1.9f, 2.6f, z), new Vector3(0.18f, 4.2f, 0.18f),
                    "RailSteel", Vector2.one, root.transform);
            }
            for (float z = -80f; z <= 60f; z += 35f)
            {
                SceneBuilder.Box("Outer lamp post", new Vector3(centre + 1.2f, 2.2f, z), new Vector3(0.1f, 4.4f, 0.1f),
                    "RailSteel", Vector2.one, root.transform);
                SceneBuilder.Box("Outer lamp head", new Vector3(centre + 1.2f, 4.45f, z), new Vector3(0.5f, 0.14f, 0.28f),
                    "LampGlow", Vector2.one, root.transform);
            }
            // Steps down to the concourse at the south end of each platform.
            var steps = SceneBuilder.Box("Outer platform steps", new Vector3(centre, 0.5f, -96f),
                new Vector3(2.4f, 0.2f, 8f), "Concrete", Vector2.one, root.transform);
            steps.transform.rotation = Quaternion.Euler(-7f, 0f, 0f);
        }

        // Footbridge over the whole group, with a stair down to each platform and one
        // back toward the trainshed.
        float bridgeY = 6.1f;
        float bridgeEnd = YardStartX + 4f * (SceneBuilder.IslandTrackSpacing + YardPairSpacing) - YardPairSpacing;
        SceneBuilder.Box("Outer footbridge deck", new Vector3((YardStartX + bridgeEnd) * 0.5f, bridgeY, -45f),
            new Vector3(bridgeEnd - YardStartX + 6f, 0.3f, 2.4f), "Concrete", new Vector2(8f, 1f), root.transform);
        for (int pier = 0; pier < 4; pier++)
        {
            float x = YardStartX + 3f + pier * (YardPairSpacing + SceneBuilder.IslandTrackSpacing);
            SceneBuilder.Box("Outer footbridge pier", new Vector3(x, bridgeY * 0.5f, -45f),
                new Vector3(0.55f, bridgeY, 0.55f), "Concrete", Vector2.one, root.transform);
        }
        for (int p = 0; p < 4; p++)
        {
            float centre = YardStartX + p * (SceneBuilder.IslandTrackSpacing + YardPairSpacing) + SceneBuilder.IslandTrackSpacing * 0.5f;
            var stair = SceneBuilder.Box("Footbridge stair", new Vector3(centre, 3.6f, -50f),
                new Vector3(1.5f, 0.22f, 7.5f), "Concrete", Vector2.one, root.transform);
            stair.transform.rotation = Quaternion.Euler(-33f, 0f, 0f);
        }
        var link = SceneBuilder.Box("Footbridge stair to shed", new Vector3(YardStartX - 1.5f, 3.6f, -45f),
            new Vector3(1.6f, 0.22f, 6f), "Concrete", Vector2.one, root.transform);
        link.transform.rotation = Quaternion.Euler(0f, 0f, 33f);

        SceneBuilder.Box("Outer yard boundary wall", new Vector3(bridgeEnd + 4.5f, 1.4f, 0f),
            new Vector3(0.4f, 2.8f, 200f), "CreamWall", new Vector2(1f, 20f), root.transform);
        Debug.Log("[SCENE] Ramses uncovered platforms: 4 islands, 8 roads, footbridge at z=-45");
    }

    static void YardTrack(Transform parent, float x)
    {
        var sleepers = new Mesher();
        for (float z = -100f; z <= 100f; z += 1.3f)
            sleepers.Box(new Vector3(x, 0.33f, z), 0f, new Vector3(2.6f, 0.18f, 0.26f), Vector2.one);
        sleepers.Commit("Outer sleepers", "Concrete", Vector2.one, parent);

        float halfRail = (Gauge + 0.08f) / 2f;
        var rails = new Mesher();
        rails.Box(new Vector3(x - halfRail, 0.51f, 0f), 0f, new Vector3(0.08f, 0.17f, 200f), new Vector2(1f, 60f));
        rails.Box(new Vector3(x + halfRail, 0.51f, 0f), 0f, new Vector3(0.08f, 0.17f, 200f), new Vector2(1f, 60f));
        rails.Commit("Outer rails", "RailSteel", new Vector2(1f, 60f), parent);

        SceneBuilder.Box("Outer buffer stop", new Vector3(x, 0.9f, 96f), new Vector3(3.2f, 1.1f, 1.4f), "Concrete",
            Vector2.one, parent);
        SceneBuilder.Box("Outer buffer beam", new Vector3(x, 1.5f, 96.6f), new Vector3(3.0f, 0.5f, 0.35f), "Hazard",
            new Vector2(4f, 1f), parent);
    }

    static Material Lens(string name, Color colour) => Surface("Signal" + name, colour, 0.6f, true);

    static Material Surface(string name, Color colour, float smoothness, bool emissive = false)
    {
        string path = "Assets/Materials/Line" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", colour);
        mat.color = colour;
        mat.SetFloat("_Smoothness", smoothness);
        if (emissive)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", colour * 3f);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
