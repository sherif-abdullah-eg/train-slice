using UnityEngine;
using System.Collections.Generic;

// The horizon.
//
// Twice these came out as separate tents floating over the ground with sky underneath, which is
// worse than no hills at all. This is one continuous ridge per side instead: a band that starts at
// the ground, rises to a crest that wanders up and down along the line, and comes back down to the
// ground beyond. Because it is one surface with its edges on the ground, it cannot float, and
// because the crest height varies smoothly it does not read as a row of the same hill.
public static class Hills
{
    // Close enough to be lit, far enough to be haze. At 680 to 1500 m they sat past the fog and
    // read as dark cut-outs; at 380 m they loomed over the aerial camera, and the slope facing away
    // from the sun came out near black because there is no light on it but ambient. 560 to 1400 m
    // puts the crest inside the haze where the fog lifts the shaded side on its own, and leaves the
    // sunlit side to carry the shape.
    // He saw the near slope as a flat grey slab lying beside the line, because at a grazing angle a
    // surface that rises 52 m over 260 m reads as flat. Pushed out and lifted: the crest is further
    // off, higher, and the slope climbs faster, so it reads as ground going up rather than a plane
    // edge near the track. The fog takes it from 1,400 m, so it fades rather than stopping.
    // Off by his instruction: Alexandria has no mountains. Read only, so the code below still
    // compiles and one word turns the ridge back on if a line ever needs one.
    static readonly bool Ridges = false;

    const float InnerOffset = 900f;    // where the ridge meets the ground, near side
    const float CrestOffset = 1250f;   // where the top of the ridge runs
    const float OuterOffset = 2100f;   // where it meets the ground again, far side
    const float BaseHeight = 96f;
    const float CrestVariation = 46f;

    public static void Build(Transform parent)
    {
        // He is right and the map is wrong: the Cairo to Alexandria line runs across the delta, and
        // there is no hill of any height anywhere near it. These were put in to hide where the
        // ground plane ends, and they cost more than they were worth - two grey ridges on the
        // horizon of every daylight frame, in a country that is flat.
        if (!Ridges)
        {
            Debug.Log("[HILLS] no ridge built: the delta is flat and he saw the mountains as a fault");
            return;
        }
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var tris = new List<int>();

        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;

        int bands = 0;
        for (int side = -1; side <= 1; side += 2)
        {
            int start = verts.Count;
            int stations = 0;
            for (float s = -200f; s <= AlexandriaPath.Length + 400f; s += 40f)
            {
                float clamped = Mathf.Clamp(s, 0f, AlexandriaPath.Length - 1f);
                var p = AlexandriaPath.At(clamped, 0f, 0f);
                float rad = AlexandriaPath.Heading(clamped) * Mathf.Deg2Rad;
                var across = new Vector3(Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
                var at = new Vector3(p.x + offsetX, -0.56f, p.z + offsetZ);

                // The crest wanders: two slow waves that do not divide into each other.
                float crest = BaseHeight
                              + CrestVariation * Mathf.Sin(s / 690f)
                              + 0.5f * CrestVariation * Mathf.Sin(s / 233f + 1.3f);

                verts.Add(at + across * (InnerOffset * side));
                verts.Add(at + across * (CrestOffset * side) + Vector3.up * crest);
                verts.Add(at + across * (OuterOffset * side));
                for (int k = 0; k < 3; k++) norms.Add(Vector3.up);
                stations++;
            }

            for (int i = 0; i < stations - 1; i++)
            {
                int a = start + i * 3;
                int b = a + 3;
                // Near slope.
                tris.Add(a); tris.Add(b); tris.Add(b + 1);
                tris.Add(a); tris.Add(b + 1); tris.Add(a + 1);
                // Far slope.
                tris.Add(a + 1); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(a + 1); tris.Add(b + 2); tris.Add(a + 2);
            }
            bands++;
        }

        var mesh = new Mesh { name = "horizon ridge" };
        if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var go = new GameObject("horizon ridge");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
                // The same dry delta as the ground, a shade deeper so the ridge reads as distance rather
        // than as a green wall. A dark green here was what made them look like paper.
        renderer.sharedMaterial = Colour(new Color(0.40f, 0.37f, 0.29f));
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Debug.Log("[HILLS] one continuous ridge each side: ground at " + InnerOffset.ToString("F0")
                  + " m, crest at " + CrestOffset.ToString("F0") + " m standing "
                  + BaseHeight.ToString("F0") + " to " + (BaseHeight + CrestVariation * 1.5f).ToString("F0")
                  + " m, back to ground at " + OuterOffset.ToString("F0") + " m");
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
        // A little of the colour comes from the surface itself, so the slope facing away from the
        // sun is a shaded hill rather than a black wedge. Nothing else in the scene is emissive.
        material.EnableKeyword("_EMISSION");
        if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", colour * 0.22f);
        return material;
    }
}
