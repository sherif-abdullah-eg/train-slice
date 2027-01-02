using System.Collections.Generic;
using UnityEngine;

// The open country past Sidi Gaber, as he asked for it at 02:38: the line running through farmland
// with fields on both sides, and the buildings well back from the track instead of lining it.
//
// Not a green plane. Egyptian delta farmland read from a train is a patchwork: plots of different
// crops at different stages, each one flat, divided by low earth bunds, with the irrigation channels
// running between them and the odd stand of palms. So the ground here is built as plots on a grid
// that follows the line, each plot its own crop, a raised bund along every edge, a water channel
// along some of them, and a handful of building clusters far enough out that the line passes through
// country rather than down a street.
//
// It starts where the corridor leaves the bridge and the town behind, and it is scenery only: no
// track, no signals, nothing that the game reads.
public static class Farmland
{
    // Where the fields begin: past the bridge at 4,900 m and past the old end of the surveyed line.
    public const float From = 4960f;
    // How far out the fields run. Past this the ground plane and the haze take over.
    // The delta does not stop at half a kilometre: past 470 m the plots ended and the bare site
    // ground showed through, which from 42 m up at Kafr El-Dauwar read as a blue-grey plain.
    const float OuterEdge = 900f;
    // The verge is green out to 40 m; the fields start outside it so the two never fight for the
    // same surface.
    const float InnerEdge = 44f;

    // The crops, in the order the plots are coloured: young wheat, ripening wheat, dark green
    // clover, stubble, ploughed earth, and a wet plot with the water still standing on it.
    static readonly Color[] Crops =
    {
        new Color(0.30f, 0.42f, 0.19f),
        new Color(0.53f, 0.55f, 0.24f),
        new Color(0.22f, 0.36f, 0.20f),
        new Color(0.60f, 0.55f, 0.36f),
        new Color(0.40f, 0.31f, 0.22f),
        new Color(0.26f, 0.34f, 0.30f)
    };

    public static void Build(Transform parent)
    {
        var root = new GameObject("Farmland past Sidi Gaber");
        root.transform.SetParent(parent, false);
        var rng = new System.Random(20261230);

        var meshes = new List<Vector3>[Crops.Length];
        var norms = new List<Vector3>[Crops.Length];
        var uvs = new List<Vector2>[Crops.Length];
        var tris = new List<int>[Crops.Length];
        for (int i = 0; i < Crops.Length; i++)
        {
            meshes[i] = new List<Vector3>();
            norms[i] = new List<Vector3>();
            uvs[i] = new List<Vector2>();
            tris[i] = new List<int>();
        }
        var bundV = new List<Vector3>(); var bundN = new List<Vector3>(); var bundUv = new List<Vector2>(); var bundT = new List<int>();
        var waterV = new List<Vector3>(); var waterN = new List<Vector3>(); var waterUv = new List<Vector2>(); var waterT = new List<int>();

        // The plots: a grid that steps along the line, each row cut into plots of different widths,
        // and each plot a crop of its own. A row is 60 to 100 m along the line and a plot 70 to 140 m
        // across, which is the size a delta field actually is.
        int plots = 0;
        for (int side = -1; side <= 1; side += 2)
        {
            float s = From;
            while (s < AlexandriaPath.Length - 40f)
            {
                float rowLength = 60f + (float)rng.NextDouble() * 40f;
                float s1 = Mathf.Min(s + rowLength, AlexandriaPath.Length - 20f);
                float across = InnerEdge;
                while (across < OuterEdge)
                {
                    float width = 70f + (float)rng.NextDouble() * 70f;
                    float across1 = Mathf.Min(across + width, OuterEdge);
                    int crop = rng.Next(Crops.Length);
                    Quad(meshes[crop], norms[crop], uvs[crop], tris[crop],
                         Corner(s, across * side), Corner(s1, across * side),
                         Corner(s1, across1 * side), Corner(s, across1 * side), 0.02f);
                    // A bund along the far edge of the plot, and along its two ends: the low earth
                    // wall that holds the water in and gives the land its worked look.
                    Bund(bundV, bundN, bundUv, bundT, Corner(s, across1 * side), Corner(s1, across1 * side), 0.35f);
                    Bund(bundV, bundN, bundUv, bundT, Corner(s, across * side), Corner(s, across1 * side), 0.35f);
                    Bund(bundV, bundN, bundUv, bundT, Corner(s1, across * side), Corner(s1, across1 * side), 0.35f);
                    // Every third plot carries a channel along its far bund, where the water comes in.
                    if (rng.Next(3) == 0)
                        Water(waterV, waterN, waterUv, waterT,
                              Corner(s + 3f, (across1 + 1.6f) * side), Corner(s1 - 3f, (across1 + 1.6f) * side));
                    plots++;
                    across = across1;
                }
                s = s1;
            }
        }

        for (int i = 0; i < Crops.Length; i++)
            Make(root.transform, "field " + i, meshes[i], norms[i], uvs[i], tris[i], Flat(Crops[i], 0.10f), 0.02f);
        Make(root.transform, "field bunds", bundV, bundN, bundUv, bundT, Flat(new Color(0.34f, 0.29f, 0.20f), 0.05f), 0f);
        Make(root.transform, "field channels", waterV, waterN, waterUv, waterT, Flat(new Color(0.13f, 0.18f, 0.19f), 0.65f), -0.18f);

        // The buildings, far off the line rather than along it: small clusters standing in the fields,
        // the way a delta village sits back from the railway.
        var walls = new List<Vector3>(); var wallN = new List<Vector3>(); var wallUv = new List<Vector2>(); var wallT = new List<int>();
        var roofs = new List<Vector3>(); var roofN = new List<Vector3>(); var roofUv = new List<Vector2>(); var roofT = new List<int>();
        int built = 0;
        for (int cluster = 0; cluster < 7; cluster++)
        {
            // 6,435 is the length the line had when these villages were placed, written as a number
            // on purpose: reading AlexandriaPath.Length would move every one of them the day the
            // line grows past it.
            float s = From + 90f + (float)rng.NextDouble() * (6435f - From - 200f);
            int side = cluster % 2 == 0 ? -1 : 1;
            float across = 230f + (float)rng.NextDouble() * 190f;
            int count = 2 + rng.Next(3);
            for (int b = 0; b < count; b++)
            {
                float ds = (float)(rng.NextDouble() - 0.5) * 90f;
                float da = (float)(rng.NextDouble() - 0.5) * 70f;
                var at = Corner(s + ds, (across + da) * side);
                float w = 9f + (float)rng.NextDouble() * 9f;
                float d = 8f + (float)rng.NextDouble() * 8f;
                float h = 6f + (float)rng.NextDouble() * 9f;
                var yaw = AlexandriaPath.Heading(s + ds) + (float)(rng.NextDouble() - 0.5) * 14f;
                Box(walls, wallN, wallUv, wallT, at, w, h, d, yaw);
                Box(roofs, roofN, roofUv, roofT, at + Vector3.up * h, w * 1.04f, 0.35f, d * 1.04f, yaw);
                built++;
            }
        }
        Make(root.transform, "farm buildings", walls, wallN, wallUv, wallT, Flat(new Color(0.72f, 0.66f, 0.54f), 0.12f), 0f);
        Make(root.transform, "farm roofs", roofs, roofN, roofUv, roofT, Flat(new Color(0.45f, 0.40f, 0.34f), 0.08f), 0f);

        Debug.Log("[FARMLAND] " + plots + " plots over " + (AlexandriaPath.Length - From).ToString("F0")
                  + " m of country either side of the line, out to " + OuterEdge.ToString("F0")
                  + " m, and " + built + " buildings standing back from the track");
    }

    // A point on the line, then out to the side of it: the same frame the rest of the scene uses.
    static Vector3 Corner(float s, float lateral)
    {
        var origin = AlexandriaPath.At(300f, 0f, 0f);
        var p = AlexandriaPath.At(Mathf.Clamp(s, 0f, AlexandriaPath.Length - 1f), lateral, 0f);
        return new Vector3(p.x + (8.55f - origin.x), p.y, p.z + (300f - origin.z));
    }

    static void Quad(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                     Vector3 a, Vector3 b, Vector3 c, Vector3 d, float lift)
    {
        a.y += lift; b.y += lift; c.y += lift; d.y += lift;
        Strip(v, n, uv, t, a, b, c, d, Vector3.up);
    }

    // A low earth bund along a line on the ground: a top strip and its two sides, so it has a shape
    // and a shadow rather than being a painted line.
    static void Bund(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                     Vector3 a, Vector3 b, float height)
    {
        Vector3 dir = b - a; dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;
        dir.Normalize();
        Vector3 side = new Vector3(-dir.z, 0f, dir.x) * 0.30f;
        var a1 = a + side; var a2 = a - side; var b1 = b + side; var b2 = b - side;
        var top1 = a1 + Vector3.up * height; var top2 = a2 + Vector3.up * height;
        var top3 = b1 + Vector3.up * height; var top4 = b2 + Vector3.up * height;
        Strip(v, n, uv, t, top1, top2, top3, top4, Vector3.up);
        Strip(v, n, uv, t, a1, top1, b1, top3, side.normalized);
        Strip(v, n, uv, t, a2, top2, b2, top4, -side.normalized);
    }

    static void Water(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t, Vector3 a, Vector3 b)
    {
        Vector3 dir = b - a; dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;
        dir.Normalize();
        Vector3 side = new Vector3(-dir.z, 0f, dir.x) * 1.5f;
        Quad(v, n, uv, t, a + side, b + side, b - side, a - side, 0.02f);
    }

    // One four sided face. The winding is worked out from the shape itself and flipped if it faces
    // the wrong way, because the plots are laid on both sides of the line and the corner order
    // reverses with the side: without this, every field on one side of the track comes out invisible.
    static void Strip(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                      Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
    {
        int i = v.Count;
        v.Add(a); v.Add(b); v.Add(c); v.Add(d);
        for (int k = 0; k < 4; k++) { n.Add(normal); uv.Add(Vector2.zero); }
        bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) > 0f;
        if (flip)
        {
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
            t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }
        else
        {
            t.Add(i); t.Add(i + 2); t.Add(i + 1);
            t.Add(i); t.Add(i + 3); t.Add(i + 2);
        }
    }

    static void Box(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                    Vector3 centre, float width, float height, float depth, float yaw)
    {
        var rot = Quaternion.Euler(0f, yaw, 0f);
        var up = Vector3.up * height * 0.5f;
        var right = rot * Vector3.right * width * 0.5f;
        var fwd = rot * Vector3.forward * depth * 0.5f;
        var c = centre + up;
        var p000 = c - right - up - fwd; var p100 = c + right - up - fwd;
        var p101 = c + right - up + fwd; var p001 = c - right - up + fwd;
        var p010 = c - right + up - fwd; var p110 = c + right + up - fwd;
        var p111 = c + right + up + fwd; var p011 = c - right + up + fwd;
        Strip(v, n, uv, t, p010, p110, p111, p011, Vector3.up);
        Strip(v, n, uv, t, p000, p001, p101, p100, Vector3.down);
        Strip(v, n, uv, t, p000, p100, p110, p010, -(rot * Vector3.forward));
        Strip(v, n, uv, t, p001, p011, p111, p101, rot * Vector3.forward);
        Strip(v, n, uv, t, p000, p010, p011, p001, -(rot * Vector3.right));
        Strip(v, n, uv, t, p100, p101, p111, p110, rot * Vector3.right);
    }

    static void Make(Transform parent, string name, List<Vector3> v, List<Vector3> n,
                     List<Vector2> uv, List<int> t, Material material, float lift)
    {
        if (v.Count == 0) return;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = Vector3.up * lift;
        var mesh = new Mesh();
        mesh.name = name;
        if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(v);
        mesh.SetNormals(n);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(t, 0);
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = true;
    }

    static Material Flat(Color colour, float smoothness)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = "farmland " + colour.ToString() };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        // These surfaces are flat sheets seen from one side, and a plot laid on the left of the line
        // winds the other way round from one on the right. Culling off means no field can come out
        // invisible because of the order its corners were laid in.
        if (material.HasProperty("_Cull")) material.SetFloat("_Cull", 0f);
        return material;
    }
}
