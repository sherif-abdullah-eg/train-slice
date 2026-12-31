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
    // Measured off his photograph rather than guessed: the two rails sit at 0.2402 and 0.5025 of the
    // image width, so 1.435 m of gauge spans 0.2623 of the picture, which makes the picture 5.47 m
    // across; one sleeper pitch is 288.5 px, which is 0.77 m. His pixels are not touched. The sweep
    // is only placed at the scale they were photographed at, so the painted rails land under our
    // wheels instead of somewhere beside them.
    const float ImageWidth = 5.47f;
    const float RailMidU = 0.3714f;              // halfway between the two rails in the picture
    const float UFrom = 0.10f, UTo = 0.75f;      // the strip swept: both rails, the sleepers, the bed
    const float RepeatLength = ImageWidth;       // one picture height of line per repeat
    const float HalfWidth = (UTo - UFrom) * ImageWidth * 0.5f;              // 1.78 m
    const float LateralShift = (0.5f - (RailMidU - UFrom) / (UTo - UFrom)) * (UTo - UFrom) * ImageWidth;

    static float offsetX, offsetZ;

    // Where the pair sits at a chainage: the station's straight roads up to 300 m, the alignment
    // beyond it, both at rail height.
    static Vector3 CentreAt(float s)
    {
        if (s <= 300f) return new Vector3(8.55f, RailTop - 0.02f, s);
        var a = AlexandriaPath.At(s, 0f, 0f);
        // Past Sidi Gaber the line climbs onto its bank, and his swept section climbs with it.
        return new Vector3(a.x + offsetX, RailTop - 0.02f + AlexandriaPath.RailLift(s), a.z + offsetZ);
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
            // The pair eases across to the right-hand platforms at Sidi Gaber and back: see
            // AlexandriaPath.PairShift. The train takes the same offset, so the two stay together.
            float shiftA = AlexandriaPath.PairShift(s), shiftB = AlexandriaPath.PairShift(s2);
            var pa = CentreAt(s) + acrossA * (roadOffset + LateralShift + shiftA);
            var pb = CentreAt(s2) + acrossB * (roadOffset + LateralShift + shiftB);

            int i0 = verts.Count;
            verts.Add(pa - acrossA * HalfWidth);
            verts.Add(pa + acrossA * HalfWidth);
            verts.Add(pb + acrossB * HalfWidth);
            verts.Add(pb - acrossB * HalfWidth);
            for (int k = 0; k < 4; k++) norms.Add(Vector3.up);
            uvs.Add(new Vector2(UFrom, s / RepeatLength));
            uvs.Add(new Vector2(UTo, s / RepeatLength));
            uvs.Add(new Vector2(UTo, s2 / RepeatLength));
            uvs.Add(new Vector2(UFrom, s2 / RepeatLength));
            // Seen from above, 0-1-2 runs left to right to far right: counter-clockwise, which
            // Unity culls. The whole sweep was facing the ground, which is why the line read as a
            // smooth pale band with no rails on it: that band was the ballast shoulder underneath,
            // and his photograph was never on screen. 0-2-1 is the same quad wound to face up.
            tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 1);
            tris.Add(i0); tris.Add(i0 + 3); tris.Add(i0 + 2);
            sections++;
        }

        // Cut into chunks by where each quad is, for the same reason the track mesh was: a renderer
        // only receives the lights near its own bounds, and this strip ran the whole 27 km, so a
        // headlight could not light the rails it was pointing at however bright the lamp was. It is
        // the running pair he sees the beam on, so this is the mesh that had to be cut.
        const float ChunkMetres = 250f;
        var buckets = new SortedDictionary<int, List<int>>();
        for (int t = 0; t + 5 < tris.Count; t += 6)
        {
            int i0 = tris[t];
            float z = (verts[i0].z + verts[i0 + 1].z + verts[i0 + 2].z + verts[i0 + 3].z) * 0.25f;
            int key = Mathf.FloorToInt(z / ChunkMetres);
            List<int> list;
            if (!buckets.TryGetValue(key, out list)) { list = new List<int>(); buckets[key] = list; }
            for (int k = 0; k < 6; k++) list.Add(tris[t + k]);
        }

        var material = Material();
        int pieces = 0;
        foreach (var entry in buckets)
        {
            var map = new Dictionary<int, int>();
            var cv = new List<Vector3>();
            var cn = new List<Vector3>();
            var cu = new List<Vector2>();
            var ct = new List<int>();
            foreach (int index in entry.Value)
            {
                int mapped;
                if (!map.TryGetValue(index, out mapped))
                {
                    mapped = cv.Count; map[index] = mapped;
                    cv.Add(verts[index]); cn.Add(norms[index]); cu.Add(uvs[index]);
                }
                ct.Add(mapped);
            }
            if (cv.Count == 0) continue;
            var mesh = new Mesh { name = "his track " + (entry.Key + 1) };
            if (cv.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(cv);
            mesh.SetNormals(cn);
            mesh.SetUVs(0, cu);
            mesh.SetTriangles(ct, 0);
            mesh.RecalculateBounds();

            var go = new GameObject("his track " + (entry.Key + 1));
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pieces++;
        }

        Debug.Log("[HISTRACK] his section swept over " + sections + " sections in " + pieces
                  + " chunks of " + ChunkMetres.ToString("F0") + " m, "
                  + (HalfWidth * 2f).ToString("F2") + " m wide, from " + from.ToString("F0")
                  + " to " + to.ToString("F0") + " m, at rail height " + RailTop.ToString("F2")
                  + ", so a headlight can light the rails it points at");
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
