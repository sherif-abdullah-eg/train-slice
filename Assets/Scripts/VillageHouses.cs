using System.Collections.Generic;
using UnityEngine;

// The villages beside the line, as his video of the Sidi Gaber to Kafr El-Dauwar run shows them:
// red brick with white plaster on the lower floor, the top floor left unfinished with its brickwork
// bare and no roof, blue window shutters, and things standing on the roof. Our blocks were his
// finished apartment building repeated along the line, which is the city, not the village.
//
// Three materials carry it - plaster, brick, and the dark blue of the shutters - and everything else
// (tanks, junk on the roof) goes into the brick mesh so it costs no extra draw.
public static class VillageHouses
{
    public static void Build(Transform parent)
    {
        var plaster = new List<Vector3>(); var plasterN = new List<Vector3>(); var plasterUv = new List<Vector2>(); var plasterT = new List<int>();
        var brick = new List<Vector3>(); var brickN = new List<Vector3>(); var brickUv = new List<Vector2>(); var brickT = new List<int>();
        var shutters = new List<Vector3>(); var shutN = new List<Vector3>(); var shutUv = new List<Vector2>(); var shutT = new List<int>();
        // The village frontage wall. He said the houses stand on the line with nothing between them
        // and the track, which is not what his photographs show: every one of these villages has a
        // mud-brick wall along the railway, gates and all.
        var wall = new List<Vector3>(); var wallN = new List<Vector3>(); var wallUv = new List<Vector2>(); var wallT = new List<int>();

        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;
        var rng = new System.Random(20261231);
        int houses = 0;

        // A village every few hundred metres, on one side or the other, standing back from the line
        // the way the video shows: near enough to fill the frame at the window, never on the bank.
        for (float s = 700f; s < AlexandriaPath.Length - 200f; s += 240f + (float)rng.NextDouble() * 160f)
        {
            int side = rng.NextDouble() < 0.5 ? -1 : 1;
            int count = 3 + rng.Next(5);
            // Twenty-two metres put the near face of a house about sixteen metres from the centre
            // line, which reads as standing on the line. Thirty-four leaves the frontage wall and a
            // yard between them, which is the photograph.
            float baseLateral = 34f + (float)rng.NextDouble() * 10f;
            // The wall runs the length of the frontage, forty metres either side of the cluster.
            float wallFrom = s - 40f, wallTo = s + 40f;
            for (float w = wallFrom; w < wallTo; w += 4f)
            {
                float w1 = Mathf.Min(w + 4f, wallTo);
                var pa = AlexandriaPath.At(w, 15f * side, 0f);
                var pb = AlexandriaPath.At(w1, 15f * side, 0f);
                var fa = new Vector3(pa.x + offsetX, 0f, pa.z + offsetZ);
                var fb = new Vector3(pb.x + offsetX, 0f, pb.z + offsetZ);
                var mid = (fa + fb) * 0.5f;
                float seg = Vector3.Distance(fa, fb);
                float heading = Mathf.Atan2(fb.x - fa.x, fb.z - fa.z) * Mathf.Rad2Deg;
                var wrot = Quaternion.Euler(0f, heading, 0f);
                // A gate every forty metres, as a village wall has, so it is not a sealed box.
                bool gate = Mathf.Repeat(w, 40f) < 4f;
                if (!gate)
                    Box(wall, wallN, wallUv, wallT, mid + Vector3.up * 0.9f,
                        new Vector3(0.25f, 1.8f, seg + 0.1f), wrot);
                // A pier every sixteen metres, a little taller than the wall.
                if (Mathf.Repeat(w, 16f) < 4f)
                    Box(wall, wallN, wallUv, wallT, mid + Vector3.up * 1.05f,
                        new Vector3(0.45f, 2.1f, 0.45f), wrot);
            }
            for (int i = 0; i < count; i++)
            {
                float ds = (float)(rng.NextDouble() - 0.5) * 90f;
                float lateral = baseLateral + (float)rng.NextDouble() * 26f;
                float at = Mathf.Clamp(s + ds, 5f, AlexandriaPath.Length - 5f);
                var p = AlexandriaPath.At(at, lateral * side, 0f);
                float ground = AlexandriaPath.RailLift(at) > 0.5f ? 0f : 0f;
                var foot = new Vector3(p.x + offsetX, ground, p.z + offsetZ);
                var rot = Quaternion.Euler(0f, AlexandriaPath.Heading(at) + (float)rng.NextDouble() * 20f - 10f, 0f);
                House(foot, rot, plaster, plasterN, plasterUv, plasterT,
                      brick, brickN, brickUv, brickT, shutters, shutN, shutUv, shutT, rng);
                houses++;
            }
        }

        Make(parent, "village plaster", plaster, plasterN, plasterUv, plasterT, Plain(new Color(0.86f, 0.84f, 0.78f), 0.05f));
        Make(parent, "village brick", brick, brickN, brickUv, brickT, Plain(new Color(0.55f, 0.30f, 0.22f), 0.04f));
        Make(parent, "village shutters", shutters, shutN, shutUv, shutT, Plain(new Color(0.20f, 0.34f, 0.52f), 0.15f));
        Make(parent, "village wall", wall, wallN, wallUv, wallT, Plain(new Color(0.62f, 0.58f, 0.50f), 0.05f));
        Debug.Log("[VILLAGE] " + houses + " village houses along the line: white plaster below, bare brick"
                  + " above with the top floor unfinished, blue shutters");
    }

    static void House(Vector3 foot, Quaternion rot,
                      List<Vector3> pv, List<Vector3> pn, List<Vector2> pu, List<int> pt,
                      List<Vector3> bv, List<Vector3> bn, List<Vector2> bu, List<int> bt,
                      List<Vector3> sv, List<Vector3> sn, List<Vector2> su, List<int> st,
                      System.Random rng)
    {
        float w = 7f + (float)rng.NextDouble() * 4f;
        float d = 7f + (float)rng.NextDouble() * 4f;
        float plastered = 3.0f + (float)rng.NextDouble() * 0.6f;      // the finished ground floor
        float brickFloor = 2.8f + (float)rng.NextDouble() * 0.8f;     // the floor above it, bare brick

        // The plastered lower floor.
        Box(pv, pn, pu, pt, foot + Vector3.up * (plastered * 0.5f), new Vector3(w, plastered, d), rot);
        // The brick floor above, full height, because that is how these are left.
        Box(bv, bn, bu, bt, foot + Vector3.up * (plastered + brickFloor * 0.5f), new Vector3(w, brickFloor, d), rot);
        // The unfinished top: four walls and no roof.
        float parapet = 0.9f + (float)rng.NextDouble() * 0.5f;
        float top = plastered + brickFloor;
        var fwd = rot * Vector3.forward;
        var right = rot * Vector3.right;
        Box(bv, bn, bu, bt, foot + fwd * (d * 0.5f - 0.12f) + Vector3.up * (top + parapet * 0.5f),
            new Vector3(w, parapet, 0.24f), rot);
        Box(bv, bn, bu, bt, foot - fwd * (d * 0.5f - 0.12f) + Vector3.up * (top + parapet * 0.5f),
            new Vector3(w, parapet, 0.24f), rot);
        Box(bv, bn, bu, bt, foot + right * (w * 0.5f - 0.12f) + Vector3.up * (top + parapet * 0.5f),
            new Vector3(0.24f, parapet, d), rot);
        Box(bv, bn, bu, bt, foot - right * (w * 0.5f - 0.12f) + Vector3.up * (top + parapet * 0.5f),
            new Vector3(0.24f, parapet, d), rot);

        // Blue shutters on the plastered floor, two or three of them.
        int windows = 2 + rng.Next(2);
        for (int i = 0; i < windows; i++)
        {
            float across = -w * 0.3f + i * (w * 0.3f);
            var at = foot + right * across + fwd * (d * 0.5f + 0.02f) + Vector3.up * (plastered * 0.62f);
            Box(sv, sn, su, st, at, new Vector3(0.9f, 1.1f, 0.06f), rot);
        }

        // Things standing on the roof, which every one of these houses has.
        int junk = 1 + rng.Next(3);
        for (int i = 0; i < junk; i++)
        {
            float jx = (float)(rng.NextDouble() - 0.5) * (w - 2f);
            float jz = (float)(rng.NextDouble() - 0.5) * (d - 2f);
            var at = foot + right * jx + fwd * jz + Vector3.up * (top + 0.35f);
            Box(bv, bn, bu, bt, at, new Vector3(1.2f, 0.7f, 1.0f), rot);
        }
    }

    static void Box(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                    Vector3 centre, Vector3 size, Quaternion rot)
    {
        var h = size * 0.5f;
        Vector3[] corners =
        {
            new Vector3(-h.x, -h.y, -h.z), new Vector3(h.x, -h.y, -h.z),
            new Vector3(h.x, -h.y, h.z), new Vector3(-h.x, -h.y, h.z),
            new Vector3(-h.x, h.y, -h.z), new Vector3(h.x, h.y, -h.z),
            new Vector3(h.x, h.y, h.z), new Vector3(-h.x, h.y, h.z),
        };
        for (int i = 0; i < 8; i++) corners[i] = centre + rot * corners[i];
        int b = v.Count;
        foreach (var c in corners) { v.Add(c); n.Add(Vector3.up); uv.Add(Vector2.zero); }
        int[] faces = { 4,5,6, 4,6,7, 0,2,1, 0,3,2, 3,7,6, 3,6,2, 0,1,5, 0,5,4, 1,2,6, 1,6,5, 0,4,7, 0,7,3 };
        foreach (var f in faces) t.Add(b + f);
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
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = true;
    }

    static Material Plain(Color colour, float smoothness)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = "village " + colour.ToString() };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        return material;
    }
}
