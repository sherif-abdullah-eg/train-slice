using System.Collections.Generic;
using UnityEngine;

// The yard behind Misr station, and the buildings around it.
//
// He asked at 04:52 to complete the yard at Misr station: the track and the buildings around them.
// The station itself is there - seven roads, the platforms, the throat where they join - but behind
// the platforms the roads simply stopped, and the ground around them was bare.
//
// So the outer roads carry on behind the station to a set of buffer stops, which is what a terminus
// yard is, and the blocks stand along the yard's edges on his own apartment mesh rather than on the
// generic boxes the map has: the same mesh, the same material, the same photographic faces as his row.
public static class StationYard
{
    // Where the yard roads stop, matching TrackGuard's own yardFromZ.
    const float YardEnd = -320f;
    // The yard roads: the five that already run through the station, carried on behind it.
    public static readonly float[] YardRoads = { -38.60f, -23.35f, -10.85f, 10.85f, 23.35f };

    public static void Build(Transform parent)
    {
        var root = new GameObject("Misr station yard");
        root.transform.SetParent(parent, false);
        int stops = BufferStops(root.transform);
        int blocks = Blocks(root.transform);
        int yardStops = KafrYardStops(root.transform);
        Debug.Log("[YARD] " + YardRoads.Length + " roads carried on behind the station to z="
                  + YardEnd.ToString("F0") + ", " + stops + " buffer stops, and " + blocks
                  + " blocks standing along the yard on his own mesh, and " + yardStops
                  + " buffer stops at the end of the five roads past Sidi Gaber");
    }

    // The end of each of the five roads in the yard past Sidi Gaber, which is where a yard road
    // finishes: the track stops, the stop does not.
    static int KafrYardStops(Transform parent)
    {
        var concrete = Plain(new Color(0.58f, 0.56f, 0.50f), 0.08f);
        var hazard = Plain(new Color(0.72f, 0.16f, 0.10f), 0.10f);
        float[] offsets = { 8f, 13.5f, 19f, 24.5f, 30f };
        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;
        int built = 0;
        foreach (var lateral in offsets)
        {
            var p = AlexandriaPath.At(6088f, lateral, 0f);
            var at = new Vector3(p.x + offsetX, 0f, p.z + offsetZ);
            float heading = AlexandriaPath.Heading(6088f);
            var rot = Quaternion.Euler(0f, heading, 0f);
            Stop(parent, at + Vector3.up * 0.75f, rot, new Vector3(3.2f, 1.1f, 1.4f), concrete);
            Stop(parent, at + rot * Vector3.forward * 0.6f + Vector3.up * 1.35f, rot, new Vector3(3.0f, 0.5f, 0.35f), hazard);
            built++;
        }
        return built;
    }

    static void Stop(Transform parent, Vector3 centre, Quaternion rot, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "yard buffer stop";
        go.transform.SetParent(parent, false);
        go.transform.position = centre;
        go.transform.rotation = rot;
        go.transform.localScale = size;
        var collider = go.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        go.GetComponent<Renderer>().sharedMaterial = material;
    }

    static int BufferStops(Transform parent)
    {
        int built = 0;
        var concrete = Plain(new Color(0.58f, 0.56f, 0.50f), 0.08f);
        var hazard = Plain(new Color(0.72f, 0.16f, 0.10f), 0.10f);
        foreach (var x in YardRoads)
        {
            Box(parent, new Vector3(x, 0.75f, YardEnd + 6f), new Vector3(3.2f, 1.1f, 1.4f), concrete);
            Box(parent, new Vector3(x, 1.35f, YardEnd + 6.6f), new Vector3(3.0f, 0.5f, 0.35f), hazard);
            built++;
        }
        return built;
    }

    // A row of blocks down each side of the yard, on his mesh, facing the tracks.
    static int Blocks(Transform parent)
    {
        if (Buildings.BlockMesh == null) return 0;
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        var random = new System.Random(90412);
        const float BaseHeight = 1.83f;
        int placed = 0;
        for (int side = -1; side <= 1; side += 2)
        {
            float lateral = side < 0 ? -66f : 52f;
            for (float z = YardEnd + 30f; z < -120f; z += 15f)
            {
                float height = Mathf.Lerp(15f, 23f, (float)random.NextDouble());
                float scale = height / BaseHeight;
                float yaw = (side < 0 ? 90f : -90f) + Mathf.Lerp(-6f, 6f, (float)random.NextDouble());
                var centre = new Vector3(lateral + Mathf.Lerp(-3f, 3f, (float)random.NextDouble()),
                                         height * 0.5f - 0.56f,
                                         z + Mathf.Lerp(-2f, 2f, (float)random.NextDouble()));
                var rot = Quaternion.Euler(0f, yaw, 0f);
                var size = new Vector3(scale * Mathf.Lerp(0.9f, 1.2f, (float)random.NextDouble()),
                                       scale,
                                       scale * Mathf.Lerp(0.9f, 1.2f, (float)random.NextDouble()));
                Append(Buildings.BlockMesh, Matrix4x4.TRS(centre, rot, size), verts, norms, uvs, tris);
                placed++;
            }
        }
        if (placed == 0) return 0;
        var go = new GameObject("yard blocks");
        go.transform.SetParent(parent, false);
        var mesh = new Mesh { name = "yard blocks" };
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = Buildings.BlockMaterial;
        return placed;
    }

    static void Append(Mesh source, Matrix4x4 m, List<Vector3> verts, List<Vector3> norms,
                       List<Vector2> uvs, List<int> tris)
    {
        int baseIndex = verts.Count;
        var sv = source.vertices;
        var sn = source.normals;
        var su = source.uv;
        var st = source.triangles;
        var normalMatrix = m.inverse.transpose;
        for (int i = 0; i < sv.Length; i++)
        {
            verts.Add(m.MultiplyPoint3x4(sv[i]));
            norms.Add(normalMatrix.MultiplyVector(sn.Length > i ? sn[i] : Vector3.up).normalized);
            uvs.Add(su.Length > i ? su[i] : Vector2.zero);
        }
        for (int i = 0; i < st.Length; i++) tris.Add(st[i] + baseIndex);
    }

    static void Box(Transform parent, Vector3 centre, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "yard buffer stop";
        go.transform.SetParent(parent, false);
        go.transform.position = centre;
        go.transform.localScale = size;
        var collider = go.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        go.GetComponent<Renderer>().sharedMaterial = material;
    }

    static Material Plain(Color colour, float smoothness)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = "yard " + colour.ToString() };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        return material;
    }
}
