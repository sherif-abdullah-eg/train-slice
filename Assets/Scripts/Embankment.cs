using System.Collections.Generic;
using UnityEngine;

// The line past the built end runs on an embankment above the farmland, which is what he asked for
// at 17:20: «عايزين الارض الي هيكون عليها السكه تكون عاليه عن الارض الطبيعيه». The height is the
// published figure for this line (see AlexandriaPath.EmbankmentTop) and the side slopes are the ones
// in the same cross-section, 2 horizontal to 1 vertical.
//
// It is built as two long faces rather than a solid: the top is already covered by the ballast bed,
// and a solid body would be thousands of triangles nobody can see.
public static class Embankment
{
    public static void Build(Transform parent)
    {
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();

        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;

        const float step = 5f;
        float from = AlexandriaPath.EmbankmentFrom;
        float to = AlexandriaPath.Length;
        float run = AlexandriaPath.EmbankmentSlope;

        // The top of the bank is the width of the ballast bed, so the ballast edge is the crest.
        for (float s = from; s < to - step; s += step)
        {
            float s0 = s, s1 = Mathf.Min(s + step, to);
            for (int side = -1; side <= 1; side += 2)
            {
                float half0 = Half(s0), half1 = Half(s1);
                float rise0 = AlexandriaPath.RailLift(s0), rise1 = AlexandriaPath.RailLift(s1);
                if (rise0 < 0.01f && rise1 < 0.01f) continue;

                var a0 = Point(s0, side * (half0 + 3.5f));
                var b0 = Point(s1, side * (half1 + 3.5f));
                var a1 = Point(s0, side * (half0 + 3.5f + run * rise0));
                var b1 = Point(s1, side * (half1 + 3.5f + run * rise1));
                a0.y = rise0; b0.y = rise1;
                a1.y = 0f; b1.y = 0f;

                var outward = side > 0 ? 1f : -1f;
                Quad(verts, norms, uvs, tris, a0, b0, b1, a1,
                     new Vector3(outward, 0f, 0f));
            }
        }

        if (verts.Count == 0)
        {
            Debug.LogWarning("[EMBANKMENT] nothing built: the loaded line never reaches the embankment");
            return;
        }

        var go = new GameObject("embankment");
        go.transform.SetParent(parent, false);
        var mesh = new Mesh { name = "embankment" };
        if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = Soil();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = true;

        Debug.Log("[EMBANKMENT] the line from " + from.ToString("F0") + " m to " + to.ToString("F0")
                  + " m on a bank " + AlexandriaPath.EmbankmentTop.ToString("F1") + " m above the ground,"
                  + " side slopes " + AlexandriaPath.EmbankmentSlope.ToString("F0") + " to 1, "
                  + (verts.Count / 4) + " faces");
    }

    // The same taper the corridor uses, so the crest follows the track exactly.
    static float Half(float s)
    {
        return Mathf.Lerp(2.3f, 1.9f, Mathf.InverseLerp(300f, 6435f, s));
    }

    static Vector3 Point(float s, float lateral)
    {
        var origin = AlexandriaPath.At(300f, 0f, 0f);
        var p = AlexandriaPath.At(s, lateral, 0f);
        return new Vector3(p.x + (8.55f - origin.x), 0f, p.z + (300f - origin.z));
    }

    static void Quad(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                     Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
    {
        int i = v.Count;
        v.Add(a); v.Add(b); v.Add(c); v.Add(d);
        var computed = Vector3.Cross(b - a, c - a).normalized;
        var use = computed.sqrMagnitude > 0.001f ? computed : normal;
        for (int k = 0; k < 4; k++) n.Add(use);
        uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(1f, 0f));
        uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(0f, 1f));
        t.Add(i); t.Add(i + 1); t.Add(i + 2);
        t.Add(i); t.Add(i + 2); t.Add(i + 3);
    }

    static Material Soil()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        // Grass on the slopes, which is what he asked for at 17:24: «الميل الي يمين وشمال السكه
        // كله عشب». The colour is a grass green so it reads green even if the photograph is missing.
        var material = new Material(shader) { name = "embankment earth" };
        // Sandy earth with dry growth on it, which is what the photographs of this line show: the
        // slope is not a lawn.
        // Green, and carrying the grass photograph the verges use. Flat sandy earth on a 2 to 1
        // slope is what made the line look built on the air at the farm road: the bank was there but
        // it had nothing growing on it, so it read as a bare surface with a hard edge.
        var colour = new Color(0.44f, 0.50f, 0.30f);
        material.SetColor("_BaseColor", colour);
        material.SetColor("_Color", colour);
        material.SetFloat("_Smoothness", 0.05f);
        material.SetFloat("_Metallic", 0f);
        if (Verges.GrassTexture != null)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", Verges.GrassTexture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", Verges.GrassTexture);
        }
        // No texture here: the loader for his photographs lives in the editor assembly, and a bank
        // face with no texture reads better than one that failed to compile. The tufts along the
        // verges are what carry the detail.
        return material;
    }
}
