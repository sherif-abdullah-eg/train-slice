using UnityEngine;
using System.Collections.Generic;

// The formation the line stands on, and the green either side of it.
//
// He said the track should stand above the ground the way it does in his reference video: a raised
// ballast shoulder with a visible edge, grass falling away from it, not track laid flush into a flat
// plane. That is a large part of why his reference reads as a railway from a low camera and ours read
// as a strip painted on the ground, so the corridor gets a proper cross section instead of a ribbon:
//
//   grass ......... shoulder toe ..... ballast top ..... shoulder toe ..... grass
//   -0.56 at 20 m    -0.56 at 4.5 m      +0.28 at 3.2 m
//
// Two meshes come out of it, one grey for the shoulder and one green for the verge, because a single
// mesh with two materials would need a submesh split for no gain. Both follow the alignment, so the
// shoulder curves with the line.
public static class Verges
{
    const float GrassHeight = -0.56f;   // just above the site ground plane
    const float TopHeight = 0.28f;      // a shade under the ballast top, so the ballast wins the depth test
    const float TopHalf = 3.2f;         // half the ballast top, where the shoulder starts to fall
    const float EdgeHalf = 3.5f;        // the last of the ballast, where the grass begins
    const float ToeHalf = 4.5f;         // the bottom of the embankment slope
    const float OuterHalf = 20f;        // how far the green runs

    // Photographic surfaces, handed in by the scene builder.
    public static Texture2D GrassTexture;
    public static Texture2D BallastTexture;

    public static void Build(Transform parent)
    {
        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;

        var skirtV = new List<Vector3>();   // the ballast shoulder, grey
        var skirtN = new List<Vector3>();
        var skirtU = new List<Vector2>();
        var skirtT = new List<int>();

        var grassV = new List<Vector3>();   // the verge, green
        var grassN = new List<Vector3>();
        var grassU = new List<Vector2>();
        var grassT = new List<int>();

        // Two metres, and the cross section taken at each end of the piece rather than once for the
        // piece. With one heading per five metre section every edge was a straight chord, so the
        // wide formation came out as a chain of facets that ran straight under a curving track - the
        // thing he pointed at: the raised bed has to follow the curve the way the rails do.
        const float Step = 2f;
        int samples = 0;
        for (float s = 0f; s < AlexandriaPath.Length; s += Step)
        {
            float s2 = Mathf.Min(s + Step, AlexandriaPath.Length);
            var a = AlexandriaPath.At(s, 0f, 0f);
            var b = AlexandriaPath.At(s2, 0f, 0f);
            var pa = new Vector3(a.x + offsetX, 0f, a.z + offsetZ);
            var pb = new Vector3(b.x + offsetX, 0f, b.z + offsetZ);

            float radA = AlexandriaPath.Heading(s) * Mathf.Deg2Rad;
            float radB = AlexandriaPath.Heading(s2) * Mathf.Deg2Rad;
            var acrossA = new Vector3(Mathf.Cos(radA), 0f, -Mathf.Sin(radA));
            var acrossB = new Vector3(Mathf.Cos(radB), 0f, -Mathf.Sin(radB));

            // Each end carries its own cross section, so the strip turns with the curve instead of
            // stepping round it. Four points a side: the outer green, the toe of the embankment, the
            // edge of the ballast, and the ballast top.
            var left = Section(pa, acrossA, -1f);
            var right = Section(pb, acrossB, -1f);
            var leftF = Section(pa, acrossA, 1f);
            var rightF = Section(pb, acrossB, 1f);

            float v0 = s / 3f, v1 = s2 / 3f;
            // The embankment the track stands on is grassed, up to the ballast edge: he asked for the
            // raised part to carry grass, and a bare grey slab is what it looked like before.
            //
            // Except under the station. The verge runs the whole length of the corridor at 3.5 to 20 m
            // either side, which takes it straight under Sidi Gaber's platforms, and it came up in the
            // aerial frame as dark green patches lying across the platform deck. Hiding the corridor
            // verges removed them, so the deck does not close over it: the grass has to stop at the
            // station instead. The shoulder stays, so the formation is still there under the track.
            bool underStation = s > 4300f && s < 4700f;
            if (!underStation)
            {
                Quad(grassV, grassN, grassU, grassT, left[0], right[0], right[1], left[1], -OuterHalf / 3f, -ToeHalf / 3f, v0, v1);
                Quad(grassV, grassN, grassU, grassT, left[1], right[1], right[2], left[2], -ToeHalf / 3f, -EdgeHalf / 3f, v0, v1);
            }
            // A narrow edge of ballast on the very top, so the gravel still has an edge of its own.
            Quad(skirtV, skirtN, skirtU, skirtT, left[2], right[2], right[3], left[3], -EdgeHalf / 1.6f, -TopHalf / 1.6f, v0, v1);
            Quad(skirtV, skirtN, skirtU, skirtT, leftF[0], rightF[0], rightF[1], leftF[1], TopHalf / 1.6f, EdgeHalf / 1.6f, v0, v1);
            if (!underStation)
            {
                Quad(grassV, grassN, grassU, grassT, leftF[1], rightF[1], rightF[2], leftF[2], EdgeHalf / 3f, ToeHalf / 3f, v0, v1);
                Quad(grassV, grassN, grassU, grassT, leftF[2], rightF[2], rightF[3], leftF[3], ToeHalf / 3f, OuterHalf / 3f, v0, v1);
            }
            samples++;
        }

        Make(parent, "formation shoulder", skirtV, skirtN, skirtU, skirtT, Ballast());
        Make(parent, "corridor verges", grassV, grassN, grassU, grassT, Grass());
        Weeds(parent);

        Debug.Log("[VERGE] formation laid: " + samples + " sections, ballast shoulder from "
                  + (TopHalf * 2f).ToString("F1") + " m to " + (ToeHalf * 2f).ToString("F1")
                  + " m across at " + (TopHeight - GrassHeight).ToString("F2")
                  + " m above the grass, green out to " + (OuterHalf * 2f).ToString("F0")
                  + " m, from 0 to " + AlexandriaPath.Length.ToString("F0") + " m");
    }

    // The dry tufts the photographs are full of: sparse, thin, standing out of the sand rather than
    // a surface. Two crossed blades each, a hand's height, one every few metres along the verge and
    // a few of them right on the ballast edge. About 5,700 of them over the loaded line, 23,000
    // triangles, which is nothing beside the track mesh.
    static void Weeds(Transform parent)
    {
        var v = new List<Vector3>();
        var n = new List<Vector3>();
        var uv = new List<Vector2>();
        var t = new List<int>();
        var rng = new System.Random(20261230);
        int tufts = 0;
        for (float s = 2f; s < AlexandriaPath.Length - 2f; s += 2.5f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                if (rng.NextDouble() > 0.55) continue;
                float lateral = (float)(EdgeHalf - 0.4 + rng.NextDouble() * (OuterHalf - EdgeHalf + 0.6));
                var p = AlexandriaPath.At(s + (float)(rng.NextDouble() * 2.4 - 1.2), lateral * side, 0f);
                float height = 0.22f + (float)rng.NextDouble() * 0.30f;
                float width = 0.16f + (float)rng.NextDouble() * 0.14f;
                float yaw = (float)(rng.NextDouble() * 180.0);
                for (int blade = 0; blade < 2; blade++)
                {
                    var rot = Quaternion.Euler(0f, yaw + blade * 90f, 0f);
                    var a = rot * new Vector3(-width * 0.5f, 0f, 0f);
                    var b = rot * new Vector3(width * 0.5f, 0f, 0f);
                    Blade(v, n, uv, t, p + a, p + b, height);
                }
                tufts++;
            }
        }
        if (tufts == 0) return;
        Make(parent, "verge weeds", v, n, uv, t, WeedsMaterial());
        Debug.Log("[VERGE] " + tufts + " dry tufts along the verges, two blades each, " + (tufts * 4) + " triangles");
    }

    static void Blade(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                      Vector3 a, Vector3 b, float height)
    {
        int i = v.Count;
        var up = Vector3.up * height;
        v.Add(a); v.Add(b); v.Add(b + up); v.Add(a + up);
        for (int k = 0; k < 4; k++) n.Add(Vector3.up);
        uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(1f, 0f));
        uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(0f, 1f));
        t.Add(i); t.Add(i + 1); t.Add(i + 2);
        t.Add(i); t.Add(i + 2); t.Add(i + 3);
        t.Add(i + 2); t.Add(i + 1); t.Add(i);
        t.Add(i + 3); t.Add(i + 2); t.Add(i);
    }

    // One side's cross section, from the outer green in to the ballast top.
    static Vector3[] Section(Vector3 p, Vector3 across, float side)
    {
        return new[]
        {
            p + across * (side * OuterHalf) + Vector3.up * GrassHeight,
            p + across * (side * ToeHalf) + Vector3.up * GrassHeight,
            p + across * (side * EdgeHalf) + Vector3.up * (TopHeight - 0.02f),
            p + across * (side * TopHalf) + Vector3.up * TopHeight,
        };
    }

    // Two triangles for a quad given in order round its edge. The winding is the one the corridor
    // has always used, so the surface faces up.
    static void Quad(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris,
                     Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                     float uA, float uB, float vA, float vB)
    {
        int i0 = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
        var n = Vector3.Cross(b - a, d - a).normalized;
        if (n.y < 0f) n = -n;
        for (int k = 0; k < 4; k++) norms.Add(n);
        uvs.Add(new Vector2(uA, vA)); uvs.Add(new Vector2(uA, vB));
        uvs.Add(new Vector2(uB, vB)); uvs.Add(new Vector2(uB, vA));
        tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
        tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 3);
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

    static Material Ballast()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        // Pale grey, as his reference video has it. His earlier voice note asked for black basalt and
        // the video says otherwise; he has since said to do everything like the video, so the video
        // wins. Kept a little under the paper colour because the device renders brighter.
        var colour = new Color(0.62f, 0.59f, 0.54f);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.08f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (BallastTexture != null)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", BallastTexture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", BallastTexture);
        }
        return material;
    }

    // A tiled texture drawn here rather than loaded: fine per-pixel variation plus short darker
    // strokes, which at four metres a tile reads as gravel or as grass depending on the tint. It is
    // generated once at build time and lives in the scene, so the build carries no new art file.
    static Texture2D Speckle(int seed, float baseLevel, float spread, float strokeChance)
    {
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true);
        var random = new System.Random(seed);
        var pixels = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float level = baseLevel + (float)random.NextDouble() * spread;
                if (random.NextDouble() < strokeChance) level *= 0.72f;
                byte b = (byte)(Mathf.Clamp01(level) * 255f);
                pixels[y * n + x] = new Color32(b, b, b, 255);
            }
        }
        tex.SetPixels32(pixels);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;
        tex.Apply(true);
        return tex;
    }

    // Dry straw colour, no texture: a tuft is four triangles and a photograph on it would cost more
    // than it shows.
    static Material WeedsMaterial()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = "verge weeds dry" };
        var colour = new Color(0.50f, 0.47f, 0.30f);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.02f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        return material;
    }

    static Material Grass()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        // Dry, not lush. The ground around the corridor is now a baked dry grass-and-dirt tile, and
        // against it a saturated green verge read as a painted ribbon laid across the landscape, the
        // same cartoon signal he named. This tint pulls the blue out of his grass photograph and
        // warms it, so the verge sits in the same dry delta as the field it runs through.
        // His photographs of the Sidi Gaber to Kafr El-Dauwar line settle it: the ground beside the
        // rails is bare sandy earth with sparse dry tufts, not a green verge. The photograph is kept
        // but tinted well down and brown, so the strip reads as the same dust as the field instead
        // of a green ribbon along the corridor.
        var colour = new Color(0.58f, 0.53f, 0.42f);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.05f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (GrassTexture != null)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", GrassTexture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", GrassTexture);
        }
        return material;
    }
}
