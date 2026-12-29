using UnityEngine;
using System.Collections.Generic;

// The horizon.
//
// His reference video has low dark green hills sitting against the sky a long way off, and they are
// what stops the distance reading as a flat line where the ground meets the sky. They are cheap: a
// handful of long low ridges on each side, well past the trees, dark green, no shadows, and the fog
// that already runs to 1400 m does the rest of the work.
public static class Hills
{
    const float NearOffset = 520f;
    const float FarOffset = 1150f;
    const float Step = 260f;

    public static void Build(Transform parent)
    {
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var tris = new List<int>();

        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;

        var random = new System.Random(90210);
        int ridges = 0;

        for (int side = -1; side <= 1; side += 2)
        {
            for (float s = 0f; s < AlexandriaPath.Length + 200f; s += Step)
            {
                float offset = Mathf.Lerp(NearOffset, FarOffset, (float)random.NextDouble());
                float width = Mathf.Lerp(240f, 420f, (float)random.NextDouble());
                float height = Mathf.Lerp(22f, 62f, (float)random.NextDouble());
                float length = Mathf.Lerp(280f, 520f, (float)random.NextDouble());

                var p = AlexandriaPath.At(Mathf.Min(s, AlexandriaPath.Length - 1f), 0f, 0f);
                float rad = AlexandriaPath.Heading(Mathf.Min(s, AlexandriaPath.Length - 1f)) * Mathf.Deg2Rad;
                var across = new Vector3(Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
                var at = new Vector3(p.x + offsetX, -0.56f, p.z + offsetZ) + across * (offset * side);

                Ridge(verts, norms, tris, at, width, height, length, AlexandriaPath.Heading(s));
                ridges++;
            }
        }

        var mesh = new Mesh { name = "horizon hills" };
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        var go = new GameObject("horizon hills");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = Colour(new Color(0.13f, 0.24f, 0.12f));
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Debug.Log("[HILLS] horizon laid: " + ridges + " ridges between " + NearOffset.ToString("F0")
                  + " and " + FarOffset.ToString("F0") + " m off the line");
    }

    // A long tent: four base corners and a ridge line along its length, so it reads as a hill rather
    // than as a wall. Each face carries its own vertices and its winding is fixed up against the
    // ridge line, so nothing is shaded or culled from the wrong side.
    static void Ridge(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 at,
                      float width, float height, float length, float yaw)
    {
        var rot = Quaternion.Euler(0f, yaw, 0f);
        float hw = width * 0.5f, hl = length * 0.5f;

        var b0 = at + rot * new Vector3(-hw, 0f, -hl);
        var b1 = at + rot * new Vector3(hw, 0f, -hl);
        var b2 = at + rot * new Vector3(hw, 0f, hl);
        var b3 = at + rot * new Vector3(-hw, 0f, hl);
        var r0 = at + rot * new Vector3(0f, height, -hl);
        var r1 = at + rot * new Vector3(0f, height, hl);
        var inside = at + rot * new Vector3(0f, height * 0.3f, 0f);

        Face(v, n, t, b0, r0, r1, b3, inside);   // left slope
        Face(v, n, t, b1, b2, r1, r0, inside);   // right slope
        Face(v, n, t, b0, b1, r0, r0, inside);   // near end
        Face(v, n, t, b3, r1, b2, b2, inside);   // far end
    }

    // A quad as two triangles, or a triangle when c and d are the same point, with the winding
    // turned so the face looks away from the middle of the ridge.
    static void Face(List<Vector3> v, List<Vector3> n, List<int> t,
                     Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside)
    {
        bool triangle = (c == d);
        var normal = Vector3.Cross(b - a, c - a).normalized;
        if (Vector3.Dot(normal, a - inside) < 0f)
        {
            var swap = b; b = d; d = swap;
            normal = -normal;
        }
        int i0 = v.Count;
        v.Add(a); v.Add(b); v.Add(c);
        if (!triangle) v.Add(d);
        int count = triangle ? 3 : 4;
        for (int k = 0; k < count; k++) n.Add(normal);
        t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2);
        if (!triangle) { t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 3); }
    }

    static Material Colour(Color colour)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.03f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        return material;
    }
}
