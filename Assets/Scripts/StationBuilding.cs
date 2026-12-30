using System.Collections.Generic;
using UnityEngine;

// The relay building that stands at the end of every station, from the photograph he sent on 30 Dec
// 2026: two storeys of beige render on a dark brown plinth, a tall stair block in the middle of the
// roof, an enclosed balcony corner projecting at the right end with a band of grey-framed windows,
// steel doors, small square windows, lamps and a camera on the wall, and a concrete apron in front
// of it between the building and the ballast.
//
// The proportions are measured off his photograph rather than guessed: 28.0 m long, 9.7 m to the
// main roof, the stair block 5.3 m wide and 2.5 m above the roof, the corner 6.5 m wide and 0.5 m
// above the roof and projecting 1.2 m, the plinth 0.8 m. See NOTES.md for the pixel measurements.
public static class StationBuilding
{
    public const float Length = 28.0f;
    public const float Height = 9.7f;
    public const float Depth = 9.0f;
    const float Plinth = 0.8f;
    const float TowerWidth = 5.3f;
    const float TowerRise = 2.5f;
    const float CornerWidth = 6.5f;
    const float CornerRise = 0.5f;
    const float CornerProject = 1.2f;

    public static void Build(Transform parent)
    {
        var wall = new List<Vector3>(); var wallN = new List<Vector3>(); var wallUv = new List<Vector2>(); var wallT = new List<int>();
        var plinth = new List<Vector3>(); var plinthN = new List<Vector3>(); var plinthUv = new List<Vector2>(); var plinthT = new List<int>();
        var metal = new List<Vector3>(); var metalN = new List<Vector3>(); var metalUv = new List<Vector2>(); var metalT = new List<int>();
        var glass = new List<Vector3>(); var glassN = new List<Vector3>(); var glassUv = new List<Vector2>(); var glassT = new List<int>();
        // The apron is concrete, not the dark plinth stone: drawn with the plinth material it read as a
        // patch of brown earth in front of the building, which is what it looked like in the frames.
        var apron = new List<Vector3>(); var apronN = new List<Vector3>(); var apronUv = new List<Vector2>(); var apronT = new List<int>();

        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;

        // One at the end of each station, on the yard side, clear of the track. Same rule as the
        // cabinet: the distance is checked, not assumed.
        var stations = new[]
        {
            new Spot { name = "Misr", s = 300f, lateral = -40f },
            new Spot { name = "Al-Hadra", s = 2552f, lateral = -40f },
            new Spot { name = "Sidi Gaber", s = 4723f, lateral = -38f },
            new Spot { name = "Kafr El-Dauwar", s = 26900f, lateral = -26f },
        };

        int built = 0;
        foreach (var st in stations)
        {
            if (st.s > AlexandriaPath.Length - 5f)
            {
                Debug.LogWarning("[RELAY] " + st.name + " is past the loaded line: no building");
                continue;
            }
            float lateral = st.lateral;
            int guard = 0;
            while (Mathf.Abs(lateral) < 18f && guard++ < 100) lateral -= Mathf.Sign(lateral) * 1f;

            var p = AlexandriaPath.At(st.s, lateral, 0f);
            float bank = AlexandriaPath.RailLift(st.s);
            var foot = new Vector3(p.x + offsetX, bank, p.z + offsetZ);
            var rot = Quaternion.Euler(0f, AlexandriaPath.Heading(st.s) + 90f, 0f);
            One(foot, rot, wall, wallN, wallUv, wallT, plinth, plinthN, plinthUv, plinthT,
                metal, metalN, metalUv, metalT, glass, glassN, glassUv, glassT,
                apron, apronN, apronUv, apronT);
            // The building runs alongside the track, so the dimension facing it is the depth, not the
            // length: the line this replaces took the 28 m length off the lateral and reported 9.9 m at
            // Kafr El-Dauwar where the truth is 19.4 m to the wall. Measured off the parts that are
            // really there: the wall, the corner that projects 1.2 m, and the apron in front.
            // Kafr El-Dauwar's station sits on the embankment, and 26 m out from the centre line is
            // past the toe of it: the building's floor is at rail level, so without a terrace it would
            // stand 3.5 m in the air over the field. A station on a bank has its yard built up to
            // track level behind a retaining wall, which is what this draws, and it carries the
            // cabinet beside it as well.
            if (bank > 0.05f)
                Box(apron, apronN, apronUv, apronT,
                    foot + rot * new Vector3(0f, 0f, 1.7f) + Vector3.up * (bank * 0.5f),
                    new Vector3(Length + 4f, bank, 14.4f), rot);
            float roadCentre = 2.1f;
            float face = Mathf.Abs(lateral) - Depth * 0.5f - roadCentre;
            float corner = face - CornerProject;
            float apronGap = Mathf.Abs(lateral) - (Depth * 0.5f + 4.4f) - roadCentre;
            Debug.Log("[RELAY] " + st.name + " relay building at " + st.s.ToString("F0") + " m, lateral "
                      + lateral.ToString("F0") + " m, bank " + bank.ToString("F2")
                      + " m: wall " + face.ToString("F1") + " m from the nearest road centre, the "
                      + "projecting corner " + corner.ToString("F1") + " m, the apron " + apronGap.ToString("F1") + " m");
            if (apronGap < 12f)
                Debug.LogWarning("[RELAY] " + st.name + " apron is only " + apronGap.ToString("F1")
                                 + " m from the road centre, inside the 12 m rule");
            built++;
        }

        Make(parent, "relay building wall", wall, wallN, wallUv, wallT, Plain(new Color(0.78f, 0.72f, 0.60f), 0.05f));
        Make(parent, "relay building plinth", plinth, plinthN, plinthUv, plinthT, Plain(new Color(0.33f, 0.24f, 0.19f), 0.05f));
        Make(parent, "relay building metal", metal, metalN, metalUv, metalT, Plain(new Color(0.46f, 0.48f, 0.50f), 0.25f));
        Make(parent, "relay building glass", glass, glassN, glassUv, glassT, Plain(new Color(0.16f, 0.20f, 0.26f), 0.55f));
        Make(parent, "relay building apron", apron, apronN, apronUv, apronT, Plain(new Color(0.60f, 0.59f, 0.56f), 0.04f));
        Debug.Log("[RELAY] " + built + " relay buildings, " + Length.ToString("F1") + " m long, "
                  + Height.ToString("F1") + " m to the roof, measured from his photograph");
    }

    struct Spot { public string name; public float s; public float lateral; }

    // One building, built about its own origin with +x along its length and +z out of its face.
    static void One(Vector3 foot, Quaternion rot,
                    List<Vector3> wv, List<Vector3> wn, List<Vector2> wu, List<int> wt,
                    List<Vector3> pv, List<Vector3> pn, List<Vector2> pu, List<int> pt,
                    List<Vector3> mv, List<Vector3> mn, List<Vector2> mu, List<int> mt,
                    List<Vector3> gv, List<Vector3> gn, List<Vector2> gu, List<int> gt,
                    List<Vector3> av, List<Vector3> an, List<Vector2> au, List<int> apt)
    {
        var right = rot * Vector3.right;
        var fwd = rot * Vector3.forward;
        var body = new Vector3(Length, Height - Plinth, Depth);
        var centre = foot + Vector3.up * (Plinth + body.y * 0.5f);

        // The plinth, a little proud of the wall above it.
        Box(pv, pn, pu, pt, foot + Vector3.up * (Plinth * 0.5f), new Vector3(Length + 0.3f, Plinth, Depth + 0.3f), rot);
        // The two storeys.
        Box(wv, wn, wu, wt, centre, body, rot);

        // The stair block in the middle of the roof.
        float towerX = -0.02f * Length;
        Box(wv, wn, wu, wt, foot + right * towerX + Vector3.up * (Height + TowerRise * 0.5f),
            new Vector3(TowerWidth, TowerRise, Depth * 0.75f), rot);

        // The corner at the right end: a block that rises a little above the roof and comes forward.
        float cornerX = Length * 0.5f - CornerWidth * 0.5f;
        var cornerCentre = foot + right * cornerX + fwd * (CornerProject * 0.5f)
                         + Vector3.up * (Height + CornerRise * 0.5f);
        Box(wv, wn, wu, wt, cornerCentre, new Vector3(CornerWidth, CornerRise, Depth + CornerProject), rot);
        // Its band of windows: four panes with grey frames, one and a half metres deep.
        for (int i = 0; i < 4; i++)
        {
            float x = cornerX - CornerWidth * 0.5f + 0.7f + i * 1.35f;
            var at = foot + right * x + fwd * (Depth * 0.5f + CornerProject) + Vector3.up * (Height - 2.1f);
            Box(gv, gn, gu, gt, at, new Vector3(1.15f, 1.4f, 0.08f), rot);
            Box(mv, mn, mu, mt, at - fwd * 0.02f, new Vector3(1.35f, 1.6f, 0.06f), rot);
        }

        // The doors: one single in the middle, two double doors at the right.
        Door(mv, mn, mu, mt, gv, gn, gu, gt, foot, right, fwd, -1.5f, 1.1f, 2.2f, Depth);
        Door(mv, mn, mu, mt, gv, gn, gu, gt, foot, right, fwd, Length * 0.5f - 3.4f, 1.6f, 2.3f, Depth);
        Door(mv, mn, mu, mt, gv, gn, gu, gt, foot, right, fwd, Length * 0.5f - 1.4f, 1.6f, 2.3f, Depth);

        // Small square windows and a louvre vent on the left.
        foreach (float x in new[] { -Length * 0.30f, -Length * 0.12f, Length * 0.16f })
        {
            var at = foot + right * x + fwd * (Depth * 0.5f + 0.03f) + Vector3.up * (Plinth + 2.2f);
            Box(gv, gn, gu, gt, at, new Vector3(1.0f, 1.0f, 0.07f), rot);
            Box(mv, mn, mu, mt, at - fwd * 0.03f, new Vector3(1.2f, 1.2f, 0.05f), rot);
        }
        var vent = foot + right * (-Length * 0.44f) + fwd * (Depth * 0.5f + 0.03f) + Vector3.up * (Plinth + 1.6f);
        Box(mv, mn, mu, mt, vent, new Vector3(1.1f, 1.2f, 0.07f), rot);

        // Lamps, a camera, and the small sign beside the doors.
        foreach (float x in new[] { -Length * 0.34f, -Length * 0.02f, Length * 0.30f })
        {
            var at = foot + right * x + fwd * (Depth * 0.5f + 0.10f) + Vector3.up * (Height - 2.6f);
            Box(mv, mn, mu, mt, at, new Vector3(0.26f, 0.20f, 0.18f), rot);
        }
        var camera = foot + right * (-Length * 0.40f) + fwd * (Depth * 0.5f + 0.12f) + Vector3.up * (Height - 1.6f);
        Box(mv, mn, mu, mt, camera, new Vector3(0.22f, 0.18f, 0.30f), rot);
        var sign = foot + right * (Length * 0.5f - 5.6f) + fwd * (Depth * 0.5f + 0.04f) + Vector3.up * 2.6f;
        Box(mv, mn, mu, mt, sign, new Vector3(0.9f, 0.5f, 0.05f), rot);

        // The concrete apron between the building and the ballast.
        Box(av, an, au, apt, foot + fwd * (Depth * 0.5f + 2.2f) + Vector3.up * 0.06f,
            new Vector3(Length + 2f, 0.12f, 4.4f), rot);
    }

    static void Door(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                     List<Vector3> rv, List<Vector3> rn, List<Vector2> ru, List<int> rt,
                     Vector3 foot, Vector3 right, Vector3 fwd, float x, float halfWidth, float height, float depth)
    {
        // A leaf of flat grey against a beige wall reads as a painted panel, not a door. The reveal
        // behind it, ten centimetres wider and set back, is what makes it read as an opening.
        var reveal = foot + right * x + fwd * (depth * 0.5f + 0.01f) + Vector3.up * (height * 0.5f + 0.05f);
        Box(rv, rn, ru, rt, reveal, new Vector3(halfWidth * 2f + 0.2f, height + 0.1f, 0.06f),
            Quaternion.LookRotation(fwd, Vector3.up));
        var at = foot + right * x + fwd * (depth * 0.5f + 0.04f) + Vector3.up * (height * 0.5f + 0.02f);
        Box(v, n, uv, t, at, new Vector3(halfWidth * 2f, height, 0.08f), Quaternion.LookRotation(fwd, Vector3.up));
    }

    static void Box(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                    Vector3 centre, Vector3 size, Quaternion rot)
    {
        var h = size * 0.5f;
        Vector3[] c =
        {
            new Vector3(-h.x,-h.y,-h.z), new Vector3(h.x,-h.y,-h.z), new Vector3(h.x,-h.y,h.z), new Vector3(-h.x,-h.y,h.z),
            new Vector3(-h.x, h.y,-h.z), new Vector3(h.x, h.y,-h.z), new Vector3(h.x, h.y,h.z), new Vector3(-h.x, h.y,h.z),
        };
        for (int i = 0; i < 8; i++) c[i] = centre + rot * c[i];
        int b = v.Count;
        foreach (var q in c) { v.Add(q); n.Add(Vector3.up); uv.Add(Vector2.zero); }
        int[] faces = { 4,5,6, 4,6,7, 0,2,1, 0,3,2, 3,7,6, 3,6,2, 0,1,5, 0,5,4, 1,2,6, 1,6,5, 0,4,7, 0,7,3 };
        foreach (var f in faces) t.Add(b + f);
    }

    static void Make(Transform parent, string name, List<Vector3> v, List<Vector3> n,
                     List<Vector2> uv, List<int> t, Material material)
    {
        if (v.Count == 0) return;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var mesh = new Mesh { name = name };
        if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(v);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(t, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = true;
    }

    static Material Plain(Color colour, float smoothness)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = "relay " + colour.ToString() };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        return material;
    }
}
