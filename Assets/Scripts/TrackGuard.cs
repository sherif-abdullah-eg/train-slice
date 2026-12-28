using System.Collections.Generic;
using UnityEngine;

// The track has to be visible in the player. Twice now the imported track has reported itself
// present (311 renderers, every one with a material) and drawn nothing on his phone, while the
// editor showed it. So the game no longer relies on it: at start it builds its own track as one
// mesh in three parts — gravel bed, sleepers, two rails — in the colours of his reference
// frames, and switches the imported chunks off. One mesh is also three draw calls instead of
// three hundred, which is most of why the phone was running at nine frames a second.
public class TrackGuard : MonoBehaviour
{
    public float railX = 6.25f;
    public float railTop = 0.257f;
    public float fromZ = 0f;
    public float toZ = 620f;

    public static int Imported;
    public static int ImportedVisible;
    public static bool Rebuilt;

    void Start()
    {
        var imported = GameObject.Find("Road 5, his 1435 mm track");
        Imported = 0;
        ImportedVisible = 0;
        if (imported != null)
        {
            foreach (var r in imported.GetComponentsInChildren<Renderer>())
            {
                Imported++;
                if (r.enabled && r.gameObject.activeInHierarchy && r.bounds.size.sqrMagnitude > 0.0001f)
                    ImportedVisible++;
                r.enabled = false;          // its own track replaces it
            }
        }
        BuildOwnTrack();
        Debug.Log("[TRACK] imported " + Imported + " renderers, " + ImportedVisible
                  + " of them visible with real bounds; laid the game's own track instead");
    }

    // Shader.Find only reaches shaders that were included in the build, and a shader created at
    // run time from a name can come back null in the player while working in the editor — which is
    // exactly the fault that made the game's own track invisible on his phone. So the material is
    // cloned from a material that is already in the scene: whatever shader the station and the
    // coaches render with is guaranteed to be in the build, and this one uses the same.
    static Material Plain(Color colour, float smoothness, float metallic)
    {
        Material source = null;
        foreach (var r in Object.FindObjectsOfType<Renderer>())
        {
            if (r == null) continue;
            foreach (var m in r.sharedMaterials)
                if (m != null && m.shader != null && m.shader.isSupported) { source = m; break; }
            if (source != null) break;
        }

        Material material;
        if (source != null)
        {
            material = new Material(source) { name = "track plain" };
            material.SetTexture("_BaseMap", null);
            material.SetTexture("_MainTex", null);
        }
        else
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader) { name = "track plain" };
            Debug.LogWarning("[TRACK] no scene material to clone; fell back to Shader.Find");
        }
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
        Debug.Log("[TRACK] plain material from " + (source != null ? source.name + " shader " + source.shader.name : "Shader.Find")
                  + ", shader now " + (material.shader != null ? material.shader.name : "NULL"));
        return material;
    }

    static void Box(List<Vector3> verts, List<Vector3> norms, List<int> tris, Vector3 centre, Vector3 size)
    {
        Vector3 h = size * 0.5f;
        Vector3[] c =
        {
            centre + new Vector3(-h.x, -h.y, -h.z), centre + new Vector3(h.x, -h.y, -h.z),
            centre + new Vector3(h.x, -h.y, h.z),   centre + new Vector3(-h.x, -h.y, h.z),
            centre + new Vector3(-h.x, h.y, -h.z),  centre + new Vector3(h.x, h.y, -h.z),
            centre + new Vector3(h.x, h.y, h.z),    centre + new Vector3(-h.x, h.y, h.z),
        };
        Vector3[] n = { Vector3.down, Vector3.up, Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
        int[][] faces =
        {
            new[] { 0, 1, 2, 3 }, new[] { 7, 6, 5, 4 }, new[] { 0, 4, 5, 1 },
            new[] { 1, 5, 6, 2 }, new[] { 2, 6, 7, 3 }, new[] { 3, 7, 4, 0 },
        };
        for (int f = 0; f < faces.Length; f++)
        {
            int start = verts.Count;
            for (int k = 0; k < 4; k++) { verts.Add(c[faces[f][k]]); norms.Add(n[f]); }
            tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
            tris.Add(start); tris.Add(start + 2); tris.Add(start + 3);
        }
    }

    void BuildOwnTrack()
    {
        float length = toZ - fromZ;
        float midZ = fromZ + length * 0.5f;

        var root = new GameObject("Track (built by the game)");
        root.transform.SetParent(transform.parent, false);

        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var ballast = new List<int>();
        var sleepers = new List<int>();
        var rails = new List<int>();

        Box(verts, norms, ballast, new Vector3(railX, 0.04f, midZ), new Vector3(4.8f, 0.08f, length));
        for (float z = fromZ; z < toZ; z += 0.65f)
            Box(verts, norms, sleepers, new Vector3(railX, 0.11f, z), new Vector3(2.6f, 0.10f, 0.26f));
        for (int side = -1; side <= 1; side += 2)
            Box(verts, norms, rails, new Vector3(railX + side * 0.7175f, railTop - 0.06f, midZ),
                new Vector3(0.07f, 0.12f, length));

        var mesh = new Mesh { name = "plain track" };
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.subMeshCount = 3;
        mesh.SetTriangles(ballast, 0);
        mesh.SetTriangles(sleepers, 1);
        mesh.SetTriangles(rails, 2);
        mesh.RecalculateBounds();

        var go = new GameObject("plain track mesh");
        go.transform.SetParent(root.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = new[]
        {
            // The colours of his reference frames, and deliberately darker than they look on paper:
            // the device renders far brighter than the editor, and the first pass came out cream.
            Plain(new Color(0.26f, 0.22f, 0.18f), 0.10f, 0f),
            Plain(new Color(0.30f, 0.29f, 0.27f), 0.16f, 0f),
            Plain(new Color(0.62f, 0.63f, 0.66f), 0.80f, 0.60f),
        };
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Rebuilt = true;
        Debug.Log("[TRACK] built one mesh: " + verts.Count + " vertices, 3 submeshes, "
                  + sleepers.Count / 6 + " sleepers, from z=" + fromZ + " to z=" + toZ);
    }
}
