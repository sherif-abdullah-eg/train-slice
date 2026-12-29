using UnityEngine;
using System.Collections.Generic;

// The blocks behind the line, built the way his pack builds them: a plain box carrying a photograph
// of a real facade, unchanged. He asked for his textures rather than ours, because ours read as
// cartoon, so each building is one box and one of his apartment photographs, tiled so a storey in
// the texture is about a storey on the building.
//
// One mesh per facade texture, so three photographs cost three draw calls for the whole line, and
// nothing casts a shadow.
public static class Buildings
{
    const float MinOffset = 21f;      // he asked for 15 to 20 m back from the line, measured to the wall
    const float MaxOffset = 32f;
    const float MinGap = 38f;
    const float MaxGap = 78f;
    const float StoreyHeight = 3.2f;
    const float FacadeTileWidth = 24f;   // metres of wall per repeat of the photograph
    const float FacadeTileHeight = 16f;  // metres of height per repeat

    public static Texture2D[] Facades;

    public static void Build(Transform parent)
    {
        if (Facades == null || Facades.Length == 0)
        {
            Debug.LogWarning("[BUILDINGS] no facade textures: nothing placed");
            return;
        }

        var meshes = new List<List<Vector3>>();
        var normals = new List<List<Vector3>>();
        var uvs = new List<List<Vector2>>();
        var tris = new List<List<int>>();
        for (int i = 0; i < Facades.Length; i++)
        {
            meshes.Add(new List<Vector3>());
            normals.Add(new List<Vector3>());
            uvs.Add(new List<Vector2>());
            tris.Add(new List<int>());
        }

        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;

        var random = new System.Random(77123);
        int placed = 0;

        for (int side = -1; side <= 1; side += 2)
        {
            float s = 360f;
            while (s < AlexandriaPath.Length - 120f)
            {
                s += Mathf.Lerp(MinGap, MaxGap, (float)random.NextDouble());
                if (s >= AlexandriaPath.Length - 120f) break;
                if (InStationArea(s)) continue;

                int kind = random.Next(Facades.Length);
                float offset = Mathf.Lerp(MinOffset, MaxOffset, (float)random.NextDouble());
                float width = Mathf.Lerp(16f, 30f, (float)random.NextDouble());
                float depth = Mathf.Lerp(12f, 18f, (float)random.NextDouble());
                float height = Mathf.Round(Mathf.Lerp(4f, 6.4f, (float)random.NextDouble())) * StoreyHeight;

                var p = AlexandriaPath.At(s, 0f, 0f);
                float rad = AlexandriaPath.Heading(s) * Mathf.Deg2Rad;
                var across = new Vector3(Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
                var centre = new Vector3(p.x + offsetX, -0.56f + height * 0.5f, p.z + offsetZ)
                             + across * ((offset + depth * 0.5f) * side);

                Block(meshes[kind], normals[kind], uvs[kind], tris[kind], centre, width, height, depth,
                      AlexandriaPath.Heading(s));
                placed++;
            }
        }

        for (int i = 0; i < Facades.Length; i++)
            Make(parent, "buildings " + i, meshes[i], normals[i], uvs[i], tris[i], Facade(Facades[i], i));

        Debug.Log("[BUILDINGS] placed " + placed + " blocks on " + Facades.Length + " facade photographs");
    }

    static bool InStationArea(float s)
    {
        if (s < 340f) return true;
        if (s > 2300f && s < 2600f) return true;
        if (s > 4200f) return true;
        return false;
    }

    // One box, six faces, each face's own four vertices so the texture is not shared across a corner,
    // and UVs measured in metres so a storey in the photograph is a storey of building.
    static void Block(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                      Vector3 centre, float width, float height, float depth, float yaw)
    {
        var rot = Quaternion.Euler(0f, yaw, 0f);
        float hw = width * 0.5f, hh = height * 0.5f, hd = depth * 0.5f;

        var c = new Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            var corner = new Vector3(
                ((i & 1) == 0 ? -hw : hw),
                ((i & 2) == 0 ? -hh : hh),
                ((i & 4) == 0 ? -hd : hd));
            c[i] = centre + rot * corner;
        }

        // Six faces, indexed by the same bit pattern the corners were built with: bit 0 is x, bit 1 is
        // y, bit 2 is z. Getting these wrong is what made the first attempt look like tilted planks:
        // two of the four walls were missing and the roof was drawn twice, so a block was an open
        // shell seen through its own missing side.
        Wall(v, n, uv, t, c[0], c[2], c[3], c[1], centre, FacadeTileWidth, FacadeTileHeight);   // -z
        Wall(v, n, uv, t, c[4], c[5], c[7], c[6], centre, FacadeTileWidth, FacadeTileHeight);   // +z
        Wall(v, n, uv, t, c[1], c[3], c[7], c[5], centre, FacadeTileWidth, FacadeTileHeight);   // +x
        Wall(v, n, uv, t, c[0], c[4], c[6], c[2], centre, FacadeTileWidth, FacadeTileHeight);   // -x
        Wall(v, n, uv, t, c[2], c[6], c[7], c[3], centre, 400f, 400f);                          // +y roof
        Wall(v, n, uv, t, c[0], c[1], c[5], c[4], centre, 400f, 400f);                          // -y underside
    }

    static void Wall(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                     Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside,
                     float tileW, float tileH)
    {
        var normal = Vector3.Cross(b - a, c - a).normalized;
        if (Vector3.Dot(normal, a - inside) < 0f)
        {
            var swap = b; b = d; d = swap;
            normal = -normal;
        }
        float w = Vector3.Distance(a, b);
        float h = Vector3.Distance(a, d);
        int i0 = v.Count;
        v.Add(a); v.Add(b); v.Add(c); v.Add(d);
        for (int k = 0; k < 4; k++) n.Add(normal);
        uv.Add(new Vector2(0f, 0f));
        uv.Add(new Vector2(w / tileW, 0f));
        uv.Add(new Vector2(w / tileW, h / tileH));
        uv.Add(new Vector2(0f, h / tileH));
        t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2);
        t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 3);
    }

    static Material Facade(Texture2D texture, int index)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        material.name = "facade " + index;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.08f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (texture != null)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
        }
        return material;
    }

    static void Make(Transform parent, string name, List<Vector3> verts, List<Vector3> norms,
                     List<Vector2> uvs, List<int> tris, Material material)
    {
        if (verts.Count == 0) return;
        var mesh = new Mesh { name = name };
        if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
