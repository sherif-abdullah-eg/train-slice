using UnityEngine;
using System.Collections.Generic;

// The trees along the line, built the way Trainz builds them and using his own photographs.
//
// He asked for his pack's trees, unchanged, because every time we draw our own it reads as cartoon.
// His trees are crossed billboards: two planes at right angles carrying a photograph of a real tree
// with an alpha channel, which is how a route full of trees stays cheap. This is the same idea, and
// the photographs are his: the fan palm from [BY PBM] Palm Group 1 and the broadleaf from YR-Tree 6,
// both copied in unmodified.
//
// One mesh for the whole line, so a few hundred trees cost one draw call, and nothing casts a shadow.
public static class Vegetation
{
    const float MinOffset = 8.5f;
    // Out into the fields as well as along the wall: from the cab the delta is planted to the
    // horizon, and 578 trees over 26.9 km left the corridor bare.
    const float MaxOffset = 62f;
    // His photographs of the line: trees and palms stand close together along the wall, not one
    // every thirty metres. The gaps come down and the count roughly doubles.
    const float MinGap = 3.5f;
    const float MaxGap = 9f;

    // Past this the line runs through the fields he asked for at 02:38, and the planting there is
    // kept to the broadleaf trees: the palms go out with the farmland build, not before it.
    const float OpenCountryFrom = 4960f;
    const float PalmClearance = 14f;
    // No tree inside this of the line: a billboard seen from a few metres is a card, not a tree.
    const float TreeClearance = 22f;

    public static Texture2D PalmTexture;
    public static Texture2D BroadleafTexture;

    public static void Build(Transform parent)
    {
        var palmV = new List<Vector3>();
        var palmN = new List<Vector3>();
        var palmU = new List<Vector2>();
        var palmT = new List<int>();

        var leafV = new List<Vector3>();
        var leafN = new List<Vector3>();
        var leafU = new List<Vector2>();
        var leafT = new List<int>();

        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;

        var random = new System.Random(20261229);
        int broadleaf = 0, palms = 0;

        for (int side = -1; side <= 1; side += 2)
        {
            float s = 40f;
            while (s < AlexandriaPath.Length - 20f)
            {
                s += Mathf.Lerp(MinGap, MaxGap, (float)random.NextDouble());
                if (s >= AlexandriaPath.Length - 20f) break;
                if (InStationArea(s)) continue;

                // The palms are the ones that read as floating fronds when they stand close to the
                // line, so they are kept further out than the broadleaf trees.
                float offset = Mathf.Lerp(MinOffset, MaxOffset, (float)random.NextDouble());
                // The palms are out altogether: a fan palm on a crossed plane reads as a flat card
                // from the angles the cab camera actually uses, and he sees it. What is left is the
                // broadleaf, which holds up better, and only from further back.
                bool palmHere = false;
                if (palmHere) offset = Mathf.Max(offset, PalmClearance);
                offset = Mathf.Max(offset, TreeClearance);
                var p = AlexandriaPath.At(s, 0f, 0f);
                float rad = AlexandriaPath.Heading(s) * Mathf.Deg2Rad;
                var across = new Vector3(Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
                var at = new Vector3(p.x + offsetX, -0.56f, p.z + offsetZ) + across * (offset * side);

                float yaw = (float)random.NextDouble() * 360f;
                if (palmHere)
                {
                    // The fan palm photograph is twice as wide as it is tall, and the tree fills only
                    // about a third of its pixels, so the plane has to be larger than the tree he sees:
                    // at these numbers the palm reads about 4 to 6 m tall and 9 to 12 m across.
                    float height = Mathf.Lerp(6.5f, 9.0f, (float)random.NextDouble());
                    Billboard(palmV, palmN, palmU, palmT, at, height, height * 2f, yaw);
                    palms++;
                }
                else
                {
                    // Same for the broadleaf: the photograph's tree fills about 45% of its height.
                    float height = Mathf.Lerp(10f, 15f, (float)random.NextDouble());
                    Billboard(leafV, leafN, leafU, leafT, at, height, height * 0.95f, yaw);
                    broadleaf++;
                }
            }
        }

        Make(parent, "palm billboards", palmV, palmN, palmU, palmT, Foliage(PalmTexture, "palm"));
        Make(parent, "tree billboards", leafV, leafN, leafU, leafT, Foliage(BroadleafTexture, "broadleaf"));

        Debug.Log("[TREES] billboards planted: " + broadleaf + " broadleaf, " + palms + " palms, "
                  + (palmV.Count + leafV.Count) + " vertices in two meshes");
    }

    static bool InStationArea(float s)
    {
        if (s < 340f) return true;
        if (s > 1880f && s < 2620f) return true;   // the whole of Al-Hadra and its workshops
        if (s > 4250f) return true;
        return false;
    }

    // Two planes at right angles, each carrying the whole photograph, standing on the ground.
    static void Billboard(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                          Vector3 at, float height, float width, float yaw)
    {
        // Three planes at sixty degrees rather than two at ninety: from the cab the crossing angle
        // is what gives a billboard away, and a third plane hides it from more of them.
        for (int plane = 0; plane < 3; plane++)
        {
            float a = (yaw + plane * 60f) * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (width * 0.5f);
            var normal = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a));
            int i0 = v.Count;
            v.Add(at - dir);                       // bottom left
            v.Add(at + dir);                       // bottom right
            v.Add(at + dir + Vector3.up * height); // top right
            v.Add(at - dir + Vector3.up * height); // top left
            for (int k = 0; k < 4; k++) n.Add(normal);
            uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(1f, 0f));
            uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(0f, 1f));
            t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2);
            t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 3);
            // The back of the plane, so the tree is there from both sides of the line.
            t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 1);
            t.Add(i0); t.Add(i0 + 3); t.Add(i0 + 2);
        }
    }

    // A cut-out material: his photograph, its alpha, no shadow, and culling off so a plane is visible
    // from behind as well.
    static Material Foliage(Texture2D texture, string name)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        material.name = "foliage " + name;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.05f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (texture != null)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
        }
        if (material.HasProperty("_AlphaClip")) material.SetFloat("_AlphaClip", 1f);
        if (material.HasProperty("_Cutoff")) material.SetFloat("_Cutoff", 0.35f);
        if (material.HasProperty("_Cull")) material.SetFloat("_Cull", 0f);
        material.EnableKeyword("_ALPHATEST_ON");
        material.renderQueue = 2450;
        return material;
    }

    static void Make(Transform parent, string name, List<Vector3> verts, List<Vector3> norms,
                     List<Vector2> uvs, List<int> tris, Material material)
    {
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
