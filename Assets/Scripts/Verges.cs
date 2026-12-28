using UnityEngine;
using System.Collections.Generic;

// The green either side of the line.
//
// His corridor video: the track is not a ballast strip through bare ground. There are wide green
// verges between and outside the tracks, and from a train window the green is a large part of what
// you see. So the corridor gets its own ribbon of grass, following the alignment, laid under the
// ballast and running out to either side.
public static class Verges
{
    const float HalfWidth = 15f;      // 30 m of green across
    const float Height = -0.56f;      // just above the site ground plane

    public static void Build(Transform parent)
    {
        var go = new GameObject("Corridor verges");
        go.transform.SetParent(parent, false);

        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;

        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var tris = new List<int>();

        int samples = 0;
        for (float s = 0f; s < AlexandriaPath.Length; s += 5f)
        {
            float s2 = Mathf.Min(s + 5f, AlexandriaPath.Length);
            var a = AlexandriaPath.At(s, 0f, 0f);
            var b = AlexandriaPath.At(s2, 0f, 0f);
            var pa = new Vector3(a.x + offsetX, Height, a.z + offsetZ);
            var pb = new Vector3(b.x + offsetX, Height, b.z + offsetZ);

            float rad = AlexandriaPath.Heading(s + 2.5f) * Mathf.Deg2Rad;
            var across = new Vector3(Mathf.Cos(rad), 0f, -Mathf.Sin(rad)) * HalfWidth;

            int i0 = verts.Count;
            verts.Add(pa - across); verts.Add(pb - across);
            verts.Add(pb + across); verts.Add(pa + across);
            for (int k = 0; k < 4; k++) norms.Add(Vector3.up);
            tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 1);
            tris.Add(i0); tris.Add(i0 + 3); tris.Add(i0 + 2);
            samples++;
        }

        var mesh = new Mesh { name = "corridor verges" };
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = Grass();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Debug.Log("[VERGE] corridor grass laid: " + samples + " quads, " + (HalfWidth * 2f).ToString("F0")
                  + " m across, from 0 to " + AlexandriaPath.Length.ToString("F0") + " m");
    }

    static Material Grass()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        // Green enough to read as grass beside black ballast: at 0.24, 0.34, 0.16 it came out
        // almost black, and at 0.31, 0.44, 0.20 it still read olive grey in the corridor frame,
        // which is the one thing he asked for. The green is pushed and the red pulled down.
        material.SetColor("_BaseColor", new Color(0.20f, 0.46f, 0.13f));
        material.SetColor("_Color", new Color(0.20f, 0.46f, 0.13f));
        material.SetFloat("_Smoothness", 0.05f);
        material.SetFloat("_Metallic", 0f);
        return material;
    }
}
