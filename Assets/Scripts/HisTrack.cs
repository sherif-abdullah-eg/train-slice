using UnityEngine;
using System.Collections.Generic;

// His track, laid as he builds it.
//
// The textures he sent are not separate rails, sleepers and ballast: mstand_tex is a photograph of a
// whole track cross section seen from above, rails and sleepers and bed together, and Trainz sweeps
// that section along the route. That is why his track looks like his track, and it is why the only
// honest way to "use the track he sent" is to sweep the same photograph along our alignment.
//
// The ribbon sits at rail height so the wheels stand on the rails drawn in the picture, and it is
// four metres wide, which is the bed width he asked for.
public static class HisTrack
{
    public static Texture2D Section;      // mstand_tex: rails, sleepers and bed in one photograph
    public static float RailTop;          // where the railhead is, so the ribbon can sit under it
    const float HalfWidth = 2.0f;         // 4 m bed
    const float RepeatLength = 2.4f;      // metres of line per repeat: one sleeper pitch of the picture

    static float offsetX, offsetZ;

    // Where the pair sits at a chainage: the station's straight roads up to 300 m, the alignment
    // beyond it, both at rail height.
    static Vector3 CentreAt(float s)
    {
        if (s <= 300f) return new Vector3(8.55f, RailTop - 0.02f, s);
        var a = AlexandriaPath.At(s, 0f, 0f);
        return new Vector3(a.x + offsetX, RailTop - 0.02f, a.z + offsetZ);
    }

    public static void Build(Transform parent, float from, float to)
    {
        if (Section == null)
        {
            Debug.LogWarning("[HISTRACK] no section texture: nothing laid");
            return;
        }

        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();

        var origin = AlexandriaPath.At(300f, 0f, 0f);
        offsetX = 8.55f - origin.x;
        offsetZ = 300f - origin.z;

        // Two roads: our running pair stands 2.3 m either side of the alignment, and a train runs on
        // the left one, so each road gets its own sweep of his section. Where the two beds meet they
        // join into one, which is what double track looks like.
        int sections = 0;
        foreach (float roadOffset in new[] { -2.3f, 2.3f })
        for (float s = from; s < to; s += 5f)
        {
            float s2 = Mathf.Min(s + 5f, to);
            var a = AlexandriaPath.At(s, 0f, 0f);
            var b = AlexandriaPath.At(s2, 0f, 0f);
            float radA = (s <= 300f ? 0f : AlexandriaPath.Heading(s)) * Mathf.Deg2Rad;
            float radB = (s2 <= 300f ? 0f : AlexandriaPath.Heading(s2)) * Mathf.Deg2Rad;
            var acrossA = new Vector3(Mathf.Cos(radA), 0f, -Mathf.Sin(radA));
            var acrossB = new Vector3(Mathf.Cos(radB), 0f, -Mathf.Sin(radB));

            // Through the station the road is the station's own straight pair; past 300 m it follows
            // the alignment. Both are expressed the same way here, so the sweep is continuous.
            var pa = CentreAt(s) + acrossA * roadOffset;
            var pb = CentreAt(s2) + acrossB * roadOffset;

            int i0 = verts.Count;
            verts.Add(pa - acrossA * HalfWidth);
            verts.Add(pa + acrossA * HalfWidth);
            verts.Add(pb + acrossB * HalfWidth);
            verts.Add(pb - acrossB * HalfWidth);
            for (int k = 0; k < 4; k++) norms.Add(Vector3.up);
            uvs.Add(new Vector2(0f, s / RepeatLength));
            uvs.Add(new Vector2(1f, s / RepeatLength));
            uvs.Add(new Vector2(1f, s2 / RepeatLength));
            uvs.Add(new Vector2(0f, s2 / RepeatLength));
            tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
            tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 3);
            sections++;
        }

        var mesh = new Mesh { name = "his track" };
        if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        var go = new GameObject("his track");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = Material();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Debug.Log("[HISTRACK] his section swept over " + sections + " sections, "
                  + (HalfWidth * 2f).ToString("F1") + " m wide, from " + from.ToString("F0")
                  + " to " + to.ToString("F0") + " m, at rail height " + RailTop.ToString("F2"));
    }

    static Material Material()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        material.name = "his track section";
        // Untinted: his photograph supplies the colour, and he asked for the bed to be grey.
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.22f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0.15f);
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", Section);
        if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", Section);
        return material;
    }
}
