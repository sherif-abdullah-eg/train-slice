using System.Collections.Generic;
using UnityEngine;

// The edge between his row of blocks and the railway.
//
// He asked for it twice: at 01:53 with "وفي صور بيفصلها عن سكه القطار", and again at 04:18 when the
// frame showed a row of buildings standing on a lawn with nothing between them and the line. What
// was there before was one stretch of posts and rails along the diesel workshop, 190 m of it, and
// nothing along the row at all.
//
// So this is the boundary a street of blocks has in Egypt: a rendered block wall about knee high
// along the plot edge, square piers every four metres carrying it up to head height, and three steel
// rails between the piers. It runs the whole length of the row on both sides of the line, and behind
// it a concrete footway runs along the front of the blocks, so the row has a plot edge and a street
// rather than a building dropped on grass.
public static class LinesideFence
{
    const float From = 1400f;
    const float To = 3050f;
    // Between the verge and the row: outside the structure gauge and inside the 24 m setback.
    const float WallLateral = 11.5f;
    // The footway in front of the blocks, just outside the row's own setback.
    const float FootwayLateral = 19.5f;
    const float FootwayWidth = 2.4f;
    const float Spacing = 4f;
    // His photographs: the edge of the line here is a solid cream concrete wall above head height
    // with gate openings in it, not a knee-high railing with steel bars. The bars are gone and the
    // wall carries the height; the piers stay as pilasters standing proud of it.
    const float WallHeight = 2.15f;
    const float PierHeight = 2.15f;

    public static void Build(Transform parent)
    {
        var root = new GameObject("Lineside fence and footway");
        root.transform.SetParent(parent, false);

        var wallV = new List<Vector3>(); var wallN = new List<Vector3>(); var wallUv = new List<Vector2>(); var wallT = new List<int>();
        var railV = new List<Vector3>(); var railN = new List<Vector3>(); var railUv = new List<Vector2>(); var railT = new List<int>();
        var pathV = new List<Vector3>(); var pathN = new List<Vector3>(); var pathUv = new List<Vector2>(); var pathT = new List<int>();

        int piers = 0;
        for (int side = -1; side <= 1; side += 2)
        {
            for (float s = From; s < To; s += Spacing)
            {
                float s1 = Mathf.Min(s + Spacing, To);
                var a = Point(s, WallLateral * side);
                var b = Point(s1, WallLateral * side);
                var heading = AlexandriaPath.Heading(s + Spacing * 0.5f);
                var rot = Quaternion.Euler(0f, heading, 0f);

                // A gate opening every sixty metres, as the real wall has, so the line is not a
                // sealed tube.
                bool gate = Mathf.Repeat(s, 60f) < Spacing;
                if (!gate)
                    Wall(wallV, wallN, wallUv, wallT, a, b, 0.30f, WallHeight);
                // The pier, standing proud of it, and carrying the gateposts.
                Box(wallV, wallN, wallUv, wallT, a + Vector3.up * (PierHeight * 0.5f), rot,
                    new Vector3(0.38f, PierHeight, 0.38f));
                if (!gate)
                {
                    // The coping along the top of the wall.
                    float y = WallHeight + 0.06f;
                    Box(railV, railN, railUv, railT, (a + b) * 0.5f + Vector3.up * y, rot,
                        new Vector3(0.44f, 0.12f, (b - a).magnitude));
                }
                piers++;
            }
            // The footway along the front of the blocks.
            for (float s = From; s < To; s += 5f)
            {
                float s1 = Mathf.Min(s + 5f, To);
                var a = Point(s, (FootwayLateral - FootwayWidth * 0.5f) * side);
                var b = Point(s, (FootwayLateral + FootwayWidth * 0.5f) * side);
                var a1 = Point(s1, (FootwayLateral - FootwayWidth * 0.5f) * side);
                var b1 = Point(s1, (FootwayLateral + FootwayWidth * 0.5f) * side);
                Quad(pathV, pathN, pathUv, pathT, a, a1, b1, b, 0.10f);
            }
        }

        Make(root.transform, "plot wall", wallV, wallN, wallUv, wallT, Flat(new Color(0.72f, 0.67f, 0.56f), 0.06f));
        Make(root.transform, "fence rails", railV, railN, railUv, railT, Flat(new Color(0.34f, 0.35f, 0.36f), 0.35f));
        Make(root.transform, "footway", pathV, pathN, pathUv, pathT, Flat(new Color(0.58f, 0.57f, 0.54f), 0.08f));

        Debug.Log("[FENCE] plot wall, " + piers + " piers and three rails along both sides of the row from "
                  + From.ToString("F0") + " m to " + To.ToString("F0") + " m, at "
                  + WallLateral.ToString("F1") + " m from the line, with a footway in front of the blocks");
    }

    static Vector3 Point(float s, float lateral)
    {
        var origin = AlexandriaPath.At(300f, 0f, 0f);
        var p = AlexandriaPath.At(Mathf.Clamp(s, 0f, AlexandriaPath.Length - 1f), lateral, 0f);
        return new Vector3(p.x + (8.55f - origin.x), -0.56f, p.z + (300f - origin.z));
    }

    // A low wall between two points: a top and two sides.
    static void Wall(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                     Vector3 a, Vector3 b, float thickness, float height)
    {
        Vector3 dir = b - a; dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return;
        dir.Normalize();
        var side = new Vector3(-dir.z, 0f, dir.x) * (thickness * 0.5f);
        var a1 = a + side; var a2 = a - side; var b1 = b + side; var b2 = b - side;
        var top1 = a1 + Vector3.up * height; var top2 = a2 + Vector3.up * height;
        var top3 = b1 + Vector3.up * height; var top4 = b2 + Vector3.up * height;
        Strip(v, n, uv, t, top1, top3, top4, top2, Vector3.up);
        Strip(v, n, uv, t, a1, b1, top3, top1, side.normalized);
        Strip(v, n, uv, t, a2, b2, top4, top2, -side.normalized);
    }

    static void Box(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                    Vector3 centre, Quaternion rot, Vector3 size)
    {
        var up = Vector3.up * size.y * 0.5f;
        var right = rot * Vector3.right * size.x * 0.5f;
        var fwd = rot * Vector3.forward * size.z * 0.5f;
        var c = centre;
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

    static void Quad(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                     Vector3 a, Vector3 b, Vector3 c, Vector3 d, float lift)
    {
        a.y += lift; b.y += lift; c.y += lift; d.y += lift;
        Strip(v, n, uv, t, a, b, c, d, Vector3.up);
    }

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

    static void Make(Transform parent, string name, List<Vector3> v, List<Vector3> n,
                     List<Vector2> uv, List<int> t, Material material)
    {
        if (v.Count == 0) return;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var mesh = new Mesh { name = name };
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
        var material = new Material(shader) { name = "lineside fence " + colour.ToString() };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (material.HasProperty("_Cull")) material.SetFloat("_Cull", 0f);
        return material;
    }
}
