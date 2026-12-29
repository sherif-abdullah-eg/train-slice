using UnityEngine;
using System.Collections.Generic;

// The trees along the line.
//
// His reference video has broadleaf trees and palms standing at irregular spacing and size along
// both sides of the corridor, and they are most of what makes the line read as Egypt rather than as
// a test track. They are built as two combined meshes, one for the trunks and one for the crowns,
// because a few hundred separate GameObjects would cost more in draw calls on his phone than the
// geometry is worth. Nothing here casts a shadow: he asked for shadows on the train only, and a few
// hundred shadow casters would cost more than the whole look is worth on a mid-range device.
public static class Vegetation
{
    const float MinOffset = 7.5f;    // keep clear of the shoulder and anything standing on it
    const float MaxOffset = 30f;
    const float MinGap = 9f;         // irregular, but never a hedge
    const float MaxGap = 34f;

    public static void Build(Transform parent)
    {
        var trunkV = new List<Vector3>();
        var trunkN = new List<Vector3>();
        var trunkT = new List<int>();
        var crownV = new List<Vector3>();
        var crownN = new List<Vector3>();
        var crownT = new List<int>();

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

                float offset = Mathf.Lerp(MinOffset, MaxOffset, (float)random.NextDouble());
                var p = AlexandriaPath.At(s, 0f, 0f);
                float rad = AlexandriaPath.Heading(s) * Mathf.Deg2Rad;
                var across = new Vector3(Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
                var at = new Vector3(p.x + offsetX, 0f, p.z + offsetZ) + across * (offset * side);
                at.y = -0.56f;

                float scale = Mathf.Lerp(0.75f, 1.45f, (float)random.NextDouble());
                float yaw = (float)random.NextDouble() * 360f;

                if (random.NextDouble() < 0.4)
                {
                    Palm(trunkV, trunkN, trunkT, crownV, crownN, crownT, at, scale, yaw, random);
                    palms++;
                }
                else
                {
                    Broadleaf(trunkV, trunkN, trunkT, crownV, crownN, crownT, at, scale, yaw, random);
                    broadleaf++;
                }
            }
        }

        Make(parent, "tree trunks", trunkV, trunkN, trunkT, Colour(new Color(0.31f, 0.23f, 0.16f), 0.05f));
        Make(parent, "tree crowns", crownV, crownN, crownT, Colour(new Color(0.21f, 0.48f, 0.15f), 0.04f));

        Debug.Log("[TREES] planted " + broadleaf + " broadleaf and " + palms + " palms, crowns "
                  + crownV.Count + " verts, trunks " + trunkV.Count + " verts");
    }

    // The two stations and the workshop yard keep their ground clear.
    static bool InStationArea(float s)
    {
        if (s < 340f) return true;                 // Misr terminus and its throat
        if (s > 2330f && s < 2560f) return true;   // Al-Hadra platforms and yard
        if (s > 4250f) return true;                // Sidi Gaber
        return false;
    }

    static void Broadleaf(List<Vector3> tv, List<Vector3> tn, List<int> tt,
                          List<Vector3> cv, List<Vector3> cn, List<int> ct,
                          Vector3 at, float scale, float yaw, System.Random random)
    {
        float trunkH = 2.4f * scale;
        float trunkR = 0.16f * scale;
        Box(tv, tn, tt, at + Vector3.up * (trunkH * 0.5f), new Vector3(trunkR * 2f, trunkH, trunkR * 2f), yaw);

        // Two overlapping crowns of different size, so no two trees read as the same object.
        float r = Mathf.Lerp(1.5f, 2.3f, (float)random.NextDouble()) * scale;
        var top = at + Vector3.up * (trunkH + r * 0.55f);
        Sphere(cv, cn, ct, top, r, r * 0.85f, r, 8, 5);
        var lean = new Vector3(Mathf.Cos(yaw * Mathf.Deg2Rad), 0f, Mathf.Sin(yaw * Mathf.Deg2Rad));
        Sphere(cv, cn, ct, top + lean * (r * 0.6f) + Vector3.up * (r * 0.35f), r * 0.7f, r * 0.6f, r * 0.7f, 7, 4);
    }

    static void Palm(List<Vector3> tv, List<Vector3> tn, List<int> tt,
                     List<Vector3> cv, List<Vector3> cn, List<int> ct,
                     Vector3 at, float scale, float yaw, System.Random random)
    {
        float h = Mathf.Lerp(5.5f, 8.5f, (float)random.NextDouble()) * scale;
        // Palms lean: a straight one looks like a lamppost.
        float leanDeg = Mathf.Lerp(-7f, 7f, (float)random.NextDouble());
        var lean = Quaternion.Euler(0f, yaw, leanDeg);
        var axis = lean * Vector3.up;
        Box(tv, tn, tt, at + axis * (h * 0.5f), new Vector3(0.26f * scale, h, 0.26f * scale), yaw);

        var crown = at + axis * h;
        int fronds = 11;
        for (int i = 0; i < fronds; i++)
        {
            float a = yaw + i * (360f / fronds) + (float)random.NextDouble() * 12f;
            float droop = Mathf.Lerp(18f, 38f, (float)random.NextDouble());
            float len = Mathf.Lerp(2.6f, 3.8f, (float)random.NextDouble()) * scale;
            var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
            var mid = crown + dir * (len * 0.45f) + Vector3.up * (Mathf.Cos(droop * Mathf.Deg2Rad) * len * 0.2f);
            var rot = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(droop, 0f, 0f);
            BoxQuat(cv, cn, ct, mid, new Vector3(0.34f * scale, 0.05f * scale, len), rot);
        }
        Sphere(cv, cn, ct, crown, 0.35f * scale, 0.3f * scale, 0.35f * scale, 6, 3);
    }

    static void Sphere(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 centre,
                       float rx, float ry, float rz, int lon, int lat)
    {
        int start = v.Count;
        for (int i = 0; i <= lat; i++)
        {
            float phi = Mathf.PI * i / lat;
            float y = Mathf.Cos(phi);
            float r = Mathf.Sin(phi);
            for (int j = 0; j <= lon; j++)
            {
                float th = 2f * Mathf.PI * j / lon;
                var dir = new Vector3(r * Mathf.Cos(th), y, r * Mathf.Sin(th));
                v.Add(centre + new Vector3(dir.x * rx, dir.y * ry, dir.z * rz));
                n.Add(new Vector3(dir.x / Mathf.Max(0.001f, rx), dir.y / Mathf.Max(0.001f, ry), dir.z / Mathf.Max(0.001f, rz)).normalized);
            }
        }
        for (int i = 0; i < lat; i++)
        {
            for (int j = 0; j < lon; j++)
            {
                int a = start + i * (lon + 1) + j;
                int b = a + lon + 1;
                t.Add(a); t.Add(b); t.Add(a + 1);
                t.Add(a + 1); t.Add(b); t.Add(b + 1);
            }
        }
    }

    static void Box(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 centre, Vector3 size, float yaw)
    {
        BoxQuat(v, n, t, centre, size, Quaternion.Euler(0f, yaw, 0f));
    }

    // One box as six flat faces, each with its own four vertices, so a box is shaded flat and its
    // normals cannot leak into the next face. The winding is fixed up per face against the centre,
    // which is cheaper to get right than remembering which order each face wants.
    static void BoxQuat(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 centre, Vector3 size, Quaternion rot)
    {
        var h = size * 0.5f;
        var c = new Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            var corner = new Vector3(
                ((i & 1) == 0 ? -h.x : h.x),
                ((i & 2) == 0 ? -h.y : h.y),
                ((i & 4) == 0 ? -h.z : h.z));
            c[i] = centre + rot * corner;
        }

        var faces = new[]
        {
            new[] { 0, 2, 3, 1 },   // -z
            new[] { 4, 5, 7, 6 },   // +z
            new[] { 0, 1, 5, 4 },   // -y
            new[] { 2, 6, 7, 3 },   // +y
            new[] { 0, 4, 6, 2 },   // -x
            new[] { 1, 3, 7, 5 },   // +x
        };

        for (int f = 0; f < 6; f++)
        {
            var q = faces[f];
            var a = c[q[0]]; var b = c[q[1]]; var cc = c[q[2]]; var d = c[q[3]];
            var normal = Vector3.Cross(b - a, cc - a).normalized;
            if (Vector3.Dot(normal, a - centre) < 0f)
            {
                var swap = b; b = d; d = swap;
                normal = -normal;
            }
            int i0 = v.Count;
            v.Add(a); v.Add(b); v.Add(cc); v.Add(d);
            for (int k = 0; k < 4; k++) n.Add(normal);
            t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2);
            t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 3);
        }
    }

    static void Make(Transform parent, string name, List<Vector3> verts, List<Vector3> norms,
                     List<int> tris, Material material)
    {
        var mesh = new Mesh { name = name };
        if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static Material Colour(Color colour, float smoothness)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        return material;
    }
}
