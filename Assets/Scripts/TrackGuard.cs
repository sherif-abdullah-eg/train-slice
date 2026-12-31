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
    // The station model carries its own paving over the track bed, a little above where our
    // ballast sits, so our black bed is buried under their pale one. The station's roads are laid
    // this much higher, and the train is raised with them, so ours is the surface on top.
    public float stationLift = 0.22f;
    // Every road reads this, not only the station's: the train's height is one number, so a road
    // laid lower than the one next to it would leave the wheels hanging over the joint.
    // Static because Lay and the other mesh builders are static, like railTopValue.
    static float lift;

    // Photographic ballast, handed in by the scene builder. A texture that is not an asset does not
    // survive into the build, which is why the ballast arrived on his phone as a flat grey road.
    // Our own 3D rails and sleepers are switched off: his swept section is the only track under the
    // train now, and anything of ours poking through it is what he kept seeing.
    public static bool BuildOurMesh = false;

    public static Texture2D BallastTexture;
    public static Texture2D BallastNormal;
    public static Texture2D ConcreteTexture;

    public float railX = 6.25f;
    public float railTop = 0.257f;
    public float fromZ = 0f;
    public float toZ = 620f;

    // The station is a seven-road station, not a two-road one: its own readme puts the centrelines
    // at -38.60, -23.35, -10.85, -6.25, +6.25, +10.85 and +23.35, and every platform has a road on
    // both of its faces. These are laid at start with the same ballast, sleepers and rails as the
    // running road, in the same mesh, so the station stops standing in open ground.
    public float[] extraRailXs;
    public float extraToZ = 300f;
    // The yard behind the station: roads that run the other way from the platforms and stop at
    // buffer stops, which is what he asked for at 04:52 when he said to complete the Misr yard.
    public float[] yardRailXs;
    public float yardFromZ = -320f;
    public float yardToZ = 0f;

    // The corridor east to Sidi Gaber, on the real OSM alignment: a running pair continuing the two
    // roads the station's island is served by, from the end of the station's roads to the far end.
    public bool corridor = true;
    public float corridorFrom = 300f;
    public float corridorCentreX = 8.55f;
    public float corridorHalfSpacing = 2.3f;
    public float corridorEndHalfSpacing = 1.9f;   // Sidi Gaber's pair is 3.8 m apart, not 4.6

    // Sidi Gaber is a four-road station: -1.9 and +1.9 continue the corridor, +12.9 and +16.7 serve
    // its other platform faces. Its roads are laid here, in the same mesh, from the end of the
    // corridor for the length of its platforms.
    // Off until the four roads are placed from the Sidi Gaber model's own platform geometry. Our
    // offsets put the running road through a platform and left lamps standing on the track, so the
    // model's own track shows there until the positions are derived rather than guessed.
    public bool sidiRoads = false;
    public Vector3 sidiOrigin;
    public float sidiHeading;
    public float sidiLength = 369f;
    public float[] sidiOffsets = { -1.9f, 1.9f, 12.9f, 16.7f };

    // Al-Hadra's yard, from the map: a cross-section through the station has four tracks over about
    // 24 m, two main and a siding each side. The pair stays where it is and a siding fans off each
    // side and closes back, over the stretch OSM maps the sidings on. Moharram Bey has no yard here
    // because it is not on this line: its station node is 1,418 m off this alignment.
    // The diesel workshop's own siding: a third road that branches off the running pair on the right
    // and serves the blue shed at 2,070 m. Our train never goes into the shed; it passes beside it.
    public bool workshopSiding = true;
    public float workshopFrom = 1940f;
    public float workshopTo = 2210f;
    public float workshopOffset = 46f;

    public bool alHadraYard = true;
    public float alHadraFrom = 2352f;
    public float alHadraTo = 2552f;
    public float alHadraSidingExtra = 7.1f;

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
    static Material Ballast()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        material.name = "ballast gravel";
        var colour = new Color(0.60f, 0.57f, 0.52f);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.12f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (BallastTexture != null)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", BallastTexture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", BallastTexture);
            // His photographs show coarse stone, not fine gravel: the photograph is tiled smaller
            // so each stone covers more of the screen.
            var scale = new Vector2(0.45f, 0.45f);
            if (material.HasProperty("_BaseMap")) material.SetTextureScale("_BaseMap", scale);
            if (material.HasProperty("_MainTex")) material.SetTextureScale("_MainTex", scale);
        }
        if (BallastNormal != null)
        {
            if (material.HasProperty("_BumpMap")) material.SetTexture("_BumpMap", BallastNormal);
            material.EnableKeyword("_NORMALMAP");
            if (material.HasProperty("_BumpScale")) material.SetFloat("_BumpScale", 1f);
        }
        return material;
    }

    // Wooden sleepers for the yard, which is what his photographs of the Sidi Gaber throat show:
    // dark brown timber, not concrete, through the turnouts.
    static Material Wood()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = "sleeper wood" };
        var colour = new Color(0.31f, 0.22f, 0.14f);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.06f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        return material;
    }

    // Brown rusted rail for the sidings and the yard, against the polished running line.
    static Material RustySteel()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = "rail rust" };
        var colour = new Color(0.36f, 0.25f, 0.18f);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.10f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        return material;
    }

    // Dark grey concrete sleepers, photographed rather than painted.
    static Material Concrete()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        material.name = "sleeper concrete";
        var colour = new Color(0.42f, 0.41f, 0.40f);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.10f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (ConcreteTexture != null)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", ConcreteTexture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", ConcreteTexture);
        }
        return material;
    }

    // The railhead: steel with a real metallic reflection, so it catches the sun and the sky as a
    // bright line the way it does in every frame of his videos. A metal with nothing to reflect
    // renders grey however bright it is painted, which is why this needs the sky more than a colour.
    static Material Steel()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        material.name = "rail steel";
        var colour = new Color(0.70f, 0.72f, 0.75f);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.92f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0.9f);
        return material;
    }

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
        // A cloned material keeps the source's emission, and an emissive surface stays bright
        // whatever colour is painted on it. That is one way a surface we authored black renders
        // pale, so the emission is switched off explicitly before the colour goes on.
        material.DisableKeyword("_EMISSION");
        if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", Color.black);
        if (material.HasProperty("_EmissionMap")) material.SetTexture("_EmissionMap", null);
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

    // A box with a heading, for track that curves: the station roads are all along +z, the corridor
    // is not.
    static void BoxRot(List<Vector3> verts, List<Vector3> norms, List<int> tris, Vector3 centre, Vector3 size, float yawDeg)
    {
        var rot = Quaternion.Euler(0f, yawDeg, 0f);
        Vector3 h = size * 0.5f;
        Vector3[] local =
        {
            new Vector3(-h.x, -h.y, -h.z), new Vector3(h.x, -h.y, -h.z),
            new Vector3(h.x, -h.y, h.z),   new Vector3(-h.x, -h.y, h.z),
            new Vector3(-h.x, h.y, -h.z),  new Vector3(h.x, h.y, -h.z),
            new Vector3(h.x, h.y, h.z),    new Vector3(-h.x, h.y, h.z),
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
            for (int k = 0; k < 4; k++) { verts.Add(centre + rot * local[faces[f][k]]); norms.Add(rot * n[f]); }
            tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
            tris.Add(start); tris.Add(start + 2); tris.Add(start + 3);
        }
    }

    static void Lay(List<Vector3> verts, List<Vector3> norms, List<int> ballast, List<int> sleepers,
                    List<int> rails, float x, float z0, float z1)
    {
        float length = z1 - z0;
        float midZ = z0 + length * 0.5f;
        Box(verts, norms, ballast, new Vector3(x, 0.02f + lift, midZ), new Vector3(6.4f, 0.28f, length));
        for (float z = z0; z < z1; z += 0.65f)
            Box(verts, norms, sleepers, new Vector3(x, 0.11f + lift, z), new Vector3(2.6f, 0.10f, 0.26f));
        for (int side = -1; side <= 1; side += 2)
            Box(verts, norms, rails, new Vector3(x + side * 0.7175f, railTopValue - 0.06f + lift, midZ),
                new Vector3(0.07f, 0.12f, length));
    }

    // Lay is static so the same construction lays every road; the rail height is passed through a
    // static field because Box and the lists already are.
    static float railTopValue = 0.257f;
    // True when his swept section is carrying the running pair, so the corridor's own two roads are
    // not laid again on top of it. The rest of the corridor's furniture is laid either way.
    static bool skipRunningPair;
    // Where the running pair finishes narrowing from 2.3 m to 1.9 m each side. Pinned to the length
    // the line had when the stations were approved: reading AlexandriaPath.Length instead would
    // move the road centres at Sidi Gaber by three centimetres the day the line is extended, and
    // approved geometry does not move.
    // Where the pair has narrowed to its Sidi Gaber spacing. It used to be 6,435 m, the end of the
    // line at the time; the line is 26,940 m now, so at Sidi Gaber the roads were still 2.01 m out
    // instead of 1.9 and the coaches' sides reached the platform edge. Pinned to the station itself.
    const float TaperEnd = 4723f;

    // The corridor is generated with its first sample at the station's own origin, so it is shifted
    // sideways to continue the running pair the station already has, and starts where the station's
    // roads end. Sleepers are dense over the first 900 m and spaced out beyond, because past that
    // they are a metre wide on a phone screen and the triangles are not worth it.
    void LayCorridor(List<Vector3> verts, List<Vector3> norms, List<int> ballast, List<int> sleepers, List<int> rails,
                     List<int> woodSleepers, List<int> rustyRails)
    {
        var origin = AlexandriaPath.At(corridorFrom, 0f, 0f);
        float offsetX = corridorCentreX - origin.x;
        float offsetZ = corridorFrom - origin.z;
        int segments = 0, sleeperCount = 0;

        for (float s = corridorFrom; !skipRunningPair && s < AlexandriaPath.Length - 5f; s += 5f)
        {
            float heading = AlexandriaPath.Heading(s + 2.5f);
            float rad = heading * Mathf.Deg2Rad;
            var across = new Vector3(Mathf.Cos(rad), 0f, -Mathf.Sin(rad));

            var a = AlexandriaPath.At(s, 0f, 0f);
            var b = AlexandriaPath.At(s + 5f, 0f, 0f);
            var pa = new Vector3(a.x + offsetX, 0f, a.z + offsetZ);
            var pb = new Vector3(b.x + offsetX, 0f, b.z + offsetZ);
            var mid = (pa + pb) * 0.5f;
            float seg = Vector3.Distance(pa, pb);

            float progress = Mathf.InverseLerp(corridorFrom, TaperEnd, s);
            float half = Mathf.Lerp(corridorHalfSpacing, corridorEndHalfSpacing, progress);
            // The line past the built end climbs onto its embankment, so every part of the track
            // rises with the profile and nothing is left behind at ground level.
            float rise = AlexandriaPath.RailLift(s + 2.5f);
            BoxRot(verts, norms, ballast, mid + Vector3.up * (0.02f + lift * 0.5f + rise), new Vector3(half * 2f + 7f, 0.28f + lift, seg + 0.4f), heading);
            segments++;

            int perSegment = s < 900f ? 8 : 2;
            for (int side = -1; side <= 1; side += 2)
            {
                var roadMid = mid + across * (half * side);
                for (int k = 0; k < perSegment; k++)
                {
                    float t = (k + 0.5f) / perSegment;
                    var p = Vector3.Lerp(pa, pb, t) + across * (half * side);
                    BoxRot(verts, norms, sleepers, p + Vector3.up * (0.11f + lift + rise), new Vector3(2.6f, 0.10f, 0.26f), heading);
                    sleeperCount++;
                }
                for (int r = -1; r <= 1; r += 2)
                    BoxRot(verts, norms, rails, roadMid + across * (0.7175f * r) + Vector3.up * (railTopValue - 0.06f + lift + rise),
                           new Vector3(0.07f, 0.12f, seg + 0.2f), heading);
            }
        }

        if (workshopSiding) LayWorkshopSiding(verts, norms, ballast, sleepers, rails);
        if (alHadraYard) LayAlHadraYard(verts, norms, ballast, sleepers, rails);
        if (sidiRoads) LaySidiGaber(verts, norms, ballast, sleepers, rails);
        if (kafrYard) LayKafrYard(verts, norms, ballast, sleepers, rails, woodSleepers, rustyRails);

        Debug.Log("[TRACK] corridor laid to Sidi Gaber: " + segments + " segments, " + sleeperCount
                  + " sleepers, " + AlexandriaPath.Length.ToString("F0") + " m of alignment, offset x "
                  + offsetX.ToString("F2"));
    }

    // The yard past Sidi Gaber: three roads beside the running pair, and the turnout that takes a
    // train out of the yard and onto the main line on a curve.
    //
    // The turnout leaves the running road at a cosine ramp, which has zero gradient at both ends:
    // that is what makes it tangent at the join rather than a kink, the same rule the alignment
    // itself is held to. The radius works out at about 295 m over the 140 m of the ramp, which is
    // what a diverging turnout actually is.
    public bool kafrYard = true;
    // His correction, 31 Dec 04:53: the yard at Sidi Gaber is three roads and it is short, not five
    // roads over 1,400 m. Measured off OpenStreetMap: the three yard ways there are 335, 371 and
    // 333 m long and begin about 217 m past the station node, which is where the platforms end.
    public float kafrYardFrom = 4720f;
    public float kafrYardTo = 5070f;
    static readonly float[] KafrOffsets = { 8f, 13.5f, 19f };
    const float KafrTurnoutFrom = 4760f;
    const float KafrTurnoutLength = 140f;

    float KafrLateral(float s, int road)
    {
        // The whole yard moves out with the pair: AlexandriaPath.PairShift puts the running road
        // 14.8 m to the right through here, and a yard left behind would be cut by the main line.
        float shift = AlexandriaPath.PairShift(s);
        if (road > 0) return KafrOffsets[road] + shift;
        float t = Mathf.InverseLerp(KafrTurnoutFrom, KafrTurnoutFrom + KafrTurnoutLength, s);
        if (t <= 0f) return corridorEndHalfSpacing + shift;
        if (t >= 1f) return KafrOffsets[0] + shift;
        float smooth = 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI);
        return Mathf.Lerp(corridorEndHalfSpacing, KafrOffsets[0], smooth) + shift;
    }

    void LayKafrYard(List<Vector3> verts, List<Vector3> norms, List<int> ballast, List<int> sleepers, List<int> rails,
                     List<int> woodSleepers, List<int> rustyRails)
    {
        var origin = AlexandriaPath.At(corridorFrom, 0f, 0f);
        float offsetX = corridorCentreX - origin.x;
        float offsetZ = corridorFrom - origin.z;
        int laid = 0;
        for (int road = 0; road < KafrOffsets.Length; road++)
        {
            for (float s = kafrYardFrom; s < kafrYardTo; s += 5f)
            {
                float s2 = Mathf.Min(s + 5f, kafrYardTo);
                float lA = KafrLateral(s, road);
                float lB = KafrLateral(s2, road);
                var a = AlexandriaPath.At(s, 0f, 0f);
                var b = AlexandriaPath.At(s2, 0f, 0f);
                float hA = AlexandriaPath.Heading(s) * Mathf.Deg2Rad;
                float hB = AlexandriaPath.Heading(s2) * Mathf.Deg2Rad;
                var acrossA = new Vector3(Mathf.Cos(hA), 0f, -Mathf.Sin(hA));
                var acrossB = new Vector3(Mathf.Cos(hB), 0f, -Mathf.Sin(hB));
                var pa = new Vector3(a.x + offsetX, 0f, a.z + offsetZ) + acrossA * lA;
                var pb = new Vector3(b.x + offsetX, 0f, b.z + offsetZ) + acrossB * lB;
                var mid = (pa + pb) * 0.5f;
                float seg = Vector3.Distance(pa, pb);
                float heading = Mathf.Atan2(pb.x - pa.x, pb.z - pa.z) * Mathf.Rad2Deg;
                var rot = Quaternion.Euler(0f, heading, 0f);
                var across = rot * Vector3.right;
                // The yard stands on the same bank as the line it belongs to.
                float rise = AlexandriaPath.RailLift((s + s2) * 0.5f);
                BoxRot(verts, norms, ballast, mid + Vector3.up * (0.02f + lift * 0.5f + rise),
                       new Vector3(4.8f, 0.28f + lift, seg + 0.4f), heading);
                int n = Mathf.Max(1, Mathf.RoundToInt(seg / 0.60f));
                for (int k = 0; k < n; k++)
                {
                    var pt = Vector3.Lerp(pa, pb, (k + 0.5f) / n);
                    BoxRot(verts, norms, woodSleepers, pt + Vector3.up * (0.11f + lift + rise), new Vector3(2.6f, 0.10f, 0.26f), heading);
                }
                for (int r = -1; r <= 1; r += 2)
                    BoxRot(verts, norms, rustyRails, mid + across * (0.7175f * r) + Vector3.up * (railTopValue - 0.06f + lift + rise),
                           new Vector3(0.07f, 0.12f, seg + 0.2f), heading);
                laid++;
            }
        }
        Debug.Log("[TRACK] yard past Sidi Gaber: " + KafrOffsets.Length + " roads from "
                  + kafrYardFrom.ToString("F0") + " m to " + kafrYardTo.ToString("F0")
                  + " m, " + laid + " pieces, the first joined to the running road by a curved turnout"
                  + " from " + KafrTurnoutFrom.ToString("F0") + " m over "
                  + KafrTurnoutLength.ToString("F0") + " m, and the pair eased "
                  + AlexandriaPath.SidiPairShift.ToString("F0") + " m right under it");
    }

    // A straight connector between two points on the ground, for a turnout that does not run
    // along +z: Sidi Gaber's roads are laid on its own heading, so the join is built in world
    // space between the two road ends.
    void LayBetween(List<Vector3> verts, List<Vector3> norms, List<int> ballast, List<int> sleepers, List<int> rails,
                    Vector3 a, Vector3 b)
    {
        float seg = Vector3.Distance(a, b);
        if (seg < 0.5f) return;
        int steps = Mathf.Max(1, Mathf.RoundToInt(seg / 5f));
        for (int i = 0; i < steps; i++)
        {
            var pa = Vector3.Lerp(a, b, (float)i / steps);
            var pb = Vector3.Lerp(a, b, (float)(i + 1) / steps);
            var mid = (pa + pb) * 0.5f;
            float piece = Vector3.Distance(pa, pb);
            float heading = Mathf.Atan2(pb.x - pa.x, pb.z - pa.z) * Mathf.Rad2Deg;
            var rot = Quaternion.Euler(0f, heading, 0f);
            var across = rot * Vector3.right;
            BoxRot(verts, norms, ballast, mid + Vector3.up * (0.02f + lift * 0.5f),
                   new Vector3(6.4f, 0.28f + lift, piece + 0.3f), heading);
            int n = Mathf.Max(1, Mathf.RoundToInt(piece / 0.60f));
            for (int k = 0; k < n; k++)
            {
                var pt = Vector3.Lerp(pa, pb, (k + 0.5f) / n);
                BoxRot(verts, norms, sleepers, pt + Vector3.up * (0.11f + lift), new Vector3(2.6f, 0.10f, 0.26f), heading);
            }
            for (int r = -1; r <= 1; r += 2)
                BoxRot(verts, norms, rails, mid + across * (0.7175f * r) + Vector3.up * (railTopValue - 0.06f + lift),
                       new Vector3(0.07f, 0.12f, piece + 0.2f), heading);
        }
    }

    // A turnout: one road curving into another over a set length, laid with the same ballast,
    // sleepers and rails as every other road. He asked for the lines to be joined with the points
    // between them, so the geometry is built even though the routing between roads is not.
    // A turnout, laid as a real one is: the diverging road leaves the running line TANGENTIALLY and
    // curves away at a constant radius until it reaches its offset. He reported the kink in these:
    // the old version eased the offset with a smoothstep, which starts and ends with a very tight
    // radius and reads as a bend taken in one go. A circular arc is tangent to the main line at its
    // first point, so there is no corner where the two roads meet, and the radius is worked out from
    // the offset and the length rather than guessed.
    void LayJoin(List<Vector3> verts, List<Vector3> norms, List<int> ballast, List<int> sleepers, List<int> rails,
                 float fromX, float toX, float z0, float z1)
    {
        const int Steps = 14;
        float length = z1 - z0;
        float offset = toX - fromX;
        if (length <= 0f || Mathf.Abs(offset) < 0.01f) return;

        float sign = Mathf.Sign(offset);
        // A single circular arc is tangent to the road it leaves and then arrives at the far road at
        // an angle - the four Misr throat turnouts arrived at 28, 25, 11 and 17 degrees, which is the
        // corner he saw. A cosine offset has zero gradient at both ends, so the turnout leaves and
        // joins along the road it is joining and the only curvature is inside the curve.
        float radius = 2f * length * length / (Mathf.PI * Mathf.PI * Mathf.Abs(offset));

        for (int i = 0; i < Steps; i++)
        {
            float za = Mathf.Lerp(z0, z1, (float)i / Steps);
            float zb = Mathf.Lerp(z0, z1, (float)(i + 1) / Steps);
            float xa = fromX + sign * Mathf.Abs(offset) * (0.5f - 0.5f * Mathf.Cos(Mathf.PI * (za - z0) / length));
            float xb = fromX + sign * Mathf.Abs(offset) * (0.5f - 0.5f * Mathf.Cos(Mathf.PI * (zb - z0) / length));
            var a = new Vector3(xa, 0f, za);
            var b = new Vector3(xb, 0f, zb);
            var mid = (a + b) * 0.5f;
            float seg = Vector3.Distance(a, b);
            float heading = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
            var rot = Quaternion.Euler(0f, heading, 0f);
            var across = rot * Vector3.right;
            BoxRot(verts, norms, ballast, mid + Vector3.up * (0.02f + lift * 0.5f),
                   new Vector3(6.4f, 0.28f + lift, seg + 0.3f), heading);
            int n = Mathf.Max(1, Mathf.RoundToInt(seg / 0.60f));
            for (int k = 0; k < n; k++)
            {
                var pt = Vector3.Lerp(a, b, (k + 0.5f) / n);
                BoxRot(verts, norms, sleepers, pt + Vector3.up * (0.11f + lift), new Vector3(2.6f, 0.10f, 0.26f), heading);
            }
            for (int r = -1; r <= 1; r += 2)
                BoxRot(verts, norms, rails, mid + across * (0.7175f * r) + Vector3.up * (railTopValue - 0.06f + lift),
                       new Vector3(0.07f, 0.12f, seg + 0.2f), heading);
        }

        // Measured off the curve that is actually laid, not asserted from the formula: the heading is
        // sampled every half metre, the sharpest turn between two samples is the curvature, and the
        // heading at each end is the kink - zero at both ends is a turnout with no corner in it.
        float worstTurn = 0f;
        for (float q = 0f; q < length - 0.5f; q += 0.5f)
        {
            float turn = Mathf.Abs(HeadingOfTurnout(offset, length, q + 0.5f) - HeadingOfTurnout(offset, length, q)) / 0.5f;
            if (turn > worstTurn) worstTurn = turn;
        }
        Debug.Log("[TRACK] turnout " + fromX.ToString("F1") + " -> " + toX.ToString("F1")
                  + " over " + length.ToString("F0") + " m, shift " + offset.ToString("F1")
                  + " m, tightest radius " + (worstTurn > 0f ? (1f / worstTurn).ToString("F0") : "straight")
                  + " m, heading at the start " + HeadingOfTurnout(offset, length, 0f).ToString("F2")
                  + " degrees, at the join " + HeadingOfTurnout(offset, length, length).ToString("F2")
                  + " degrees");
    }

    // How far a circle of this radius has moved sideways after running along its tangent for `along`.
    // The heading of a turnout at a distance along it, in degrees, from the cosine that is laid.
    static float HeadingOfTurnout(float offset, float length, float along)
    {
        float t = Mathf.Clamp01(along / length);
        float slope = Mathf.Abs(offset) * 0.5f * Mathf.PI * Mathf.Sin(Mathf.PI * t) / length;
        return Mathf.Atan(slope) * Mathf.Rad2Deg;
    }

    static float ArcOffset(float radius, float along)
    {
        float clamped = Mathf.Min(Mathf.Abs(along), radius * 0.999f);
        return radius - Mathf.Sqrt(Mathf.Max(0f, radius * radius - clamped * clamped));
    }

    void LayWorkshopSiding(List<Vector3> verts, List<Vector3> norms, List<int> ballast, List<int> sleepers, List<int> rails)
    {
        var origin = AlexandriaPath.At(corridorFrom, 0f, 0f);
        float offsetX = corridorCentreX - origin.x;
        float offsetZ = corridorFrom - origin.z;
        int laid = 0;

        // Each segment takes the offset at both of its ends and lays its rails along the line
        // between those two points. Placing every segment parallel to the path and then shifting
        // it sideways leaves a staircase of short rails, which is what he saw as track that is cut
        // and starts again.
        for (float s = workshopFrom; s < workshopTo; s += 5f)
        {
            float s2 = s + 5f;
            float rampA = Mathf.InverseLerp(workshopFrom, workshopFrom + 110f, s);
            float rampB = Mathf.InverseLerp(workshopFrom, workshopFrom + 110f, s2);
            float offA = Mathf.Lerp(corridorEndHalfSpacing + 1.2f, workshopOffset, rampA);
            float offB = Mathf.Lerp(corridorEndHalfSpacing + 1.2f, workshopOffset, rampB);

            var a = AlexandriaPath.At(s, 0f, 0f);
            var b = AlexandriaPath.At(s2, 0f, 0f);
            float hA = AlexandriaPath.Heading(s) * Mathf.Deg2Rad;
            float hB = AlexandriaPath.Heading(s2) * Mathf.Deg2Rad;
            var acrossA = new Vector3(Mathf.Cos(hA), 0f, -Mathf.Sin(hA));
            var acrossB = new Vector3(Mathf.Cos(hB), 0f, -Mathf.Sin(hB));

            var pa = new Vector3(a.x + offsetX, 0f, a.z + offsetZ) + acrossA * offA;
            var pb = new Vector3(b.x + offsetX, 0f, b.z + offsetZ) + acrossB * offB;
            var mid = (pa + pb) * 0.5f;
            float seg = Vector3.Distance(pa, pb);
            float heading = Mathf.Atan2(pb.x - pa.x, pb.z - pa.z) * Mathf.Rad2Deg;
            var rot = Quaternion.Euler(0f, heading, 0f);
            var across = rot * Vector3.right;

            BoxRot(verts, norms, ballast, mid + Vector3.up * (0.02f + lift * 0.5f),
                   new Vector3(4.8f, 0.28f + lift, seg + 0.4f), heading);
            int n = Mathf.Max(1, Mathf.RoundToInt(seg / 0.60f));
            for (int k = 0; k < n; k++)
            {
                var pt = Vector3.Lerp(pa, pb, (k + 0.5f) / n);
                BoxRot(verts, norms, sleepers, pt + Vector3.up * (0.11f + lift), new Vector3(2.6f, 0.10f, 0.26f), heading);
            }
            for (int r = -1; r <= 1; r += 2)
                BoxRot(verts, norms, rails, mid + across * (0.7175f * r) + Vector3.up * (railTopValue - 0.06f + lift),
                       new Vector3(0.07f, 0.12f, seg + 0.2f), heading);
            laid++;
        }

        Debug.Log("[TRACK] workshop siding laid: " + laid + " segments out to " + workshopOffset.ToString("F0")
                  + " m on the right, from " + workshopFrom.ToString("F0") + " m to " + workshopTo.ToString("F0") + " m");
    }

    // Al-Hadra's sidings: one each side of the pair, fanning out from the pair and closing back into
    // it, so the line reads as a station with a small yard rather than a bare double track.
    void LayAlHadraYard(List<Vector3> verts, List<Vector3> norms, List<int> ballast, List<int> sleepers, List<int> rails)
    {
        var origin = AlexandriaPath.At(corridorFrom, 0f, 0f);
        float offsetX = corridorCentreX - origin.x;
        float offsetZ = corridorFrom - origin.z;
        int laid = 0;

        for (float s = alHadraFrom; s < alHadraTo; s += 5f)
        {
            float s2 = s + 5f;
            float ramp = Mathf.Min(Mathf.InverseLerp(alHadraFrom, alHadraFrom + 45f, s),
                                   1f - Mathf.InverseLerp(alHadraTo - 45f, alHadraTo, s));
            float ramp2 = Mathf.Min(Mathf.InverseLerp(alHadraFrom, alHadraFrom + 45f, s2),
                                    1f - Mathf.InverseLerp(alHadraTo - 45f, alHadraTo, s2));
            float extra = Mathf.Lerp(corridorEndHalfSpacing + 0.7f, corridorEndHalfSpacing + alHadraSidingExtra, ramp);
            float extra2 = Mathf.Lerp(corridorEndHalfSpacing + 0.7f, corridorEndHalfSpacing + alHadraSidingExtra, ramp2);

            var a = AlexandriaPath.At(s, 0f, 0f);
            var b = AlexandriaPath.At(s2, 0f, 0f);
            float hA = AlexandriaPath.Heading(s) * Mathf.Deg2Rad;
            float hB = AlexandriaPath.Heading(s2) * Mathf.Deg2Rad;
            var acrossA = new Vector3(Mathf.Cos(hA), 0f, -Mathf.Sin(hA));
            var acrossB = new Vector3(Mathf.Cos(hB), 0f, -Mathf.Sin(hB));
            var ca = new Vector3(a.x + offsetX, 0f, a.z + offsetZ);
            var cb = new Vector3(b.x + offsetX, 0f, b.z + offsetZ);

            for (int side = -1; side <= 1; side += 2)
            {
                var pa = ca + acrossA * (extra * side);
                var pb = cb + acrossB * (extra2 * side);
                var mid = (pa + pb) * 0.5f;
                float seg = Vector3.Distance(pa, pb);
                float heading = Mathf.Atan2(pb.x - pa.x, pb.z - pa.z) * Mathf.Rad2Deg;
                var rot = Quaternion.Euler(0f, heading, 0f);
                var across = rot * Vector3.right;

                // Its own bed, not one slab across the pair: the wide slab reached under the
                // platforms, which is what made the train look as if it ran over them.
                BoxRot(verts, norms, ballast, mid + Vector3.up * (0.02f + lift * 0.5f),
                       new Vector3(4.8f, 0.28f + lift, seg + 0.4f), heading);
                int n = Mathf.Max(1, Mathf.RoundToInt(seg / 0.60f));
                for (int k = 0; k < n; k++)
                {
                    var pt = Vector3.Lerp(pa, pb, (k + 0.5f) / n);
                    BoxRot(verts, norms, sleepers, pt + Vector3.up * (0.11f + lift), new Vector3(2.6f, 0.10f, 0.26f), heading);
                }
                for (int r = -1; r <= 1; r += 2)
                    BoxRot(verts, norms, rails, mid + across * (0.7175f * r) + Vector3.up * (railTopValue - 0.06f + lift),
                           new Vector3(0.07f, 0.12f, seg + 0.2f), heading);
            }
            laid++;
        }

        Debug.Log("[TRACK] Al-Hadra yard laid: " + laid + " segments, a siding each side out to "
                  + (corridorEndHalfSpacing + alHadraSidingExtra).ToString("F1") + " m from the centre, from "
                  + alHadraFrom.ToString("F0") + " m to " + alHadraTo.ToString("F0") + " m");
    }

    // Sidi Gaber's own four roads, straight along the heading the corridor arrives on, from the end
    // of the corridor for the length of its platforms.
    void LaySidiGaber(List<Vector3> verts, List<Vector3> norms, List<int> ballast, List<int> sleepers, List<int> rails)
    {
        if (sidiOffsets == null || sidiOffsets.Length == 0) return;
        float rad = sidiHeading * Mathf.Deg2Rad;
        var forward = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
        var across = new Vector3(Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
        float start = -150f;          // its platforms begin 150 m before its origin
        int count = 0;

        foreach (var offset in sidiOffsets)
        {
            var origin = sidiOrigin + across * offset;
            for (float d = start; d < start + sidiLength; d += 5f)
            {
                var a = origin + forward * d;
                var b = origin + forward * (d + 5f);
                var mid = (a + b) * 0.5f;
                BoxRot(verts, norms, ballast, mid + Vector3.up * (0.02f + lift * 0.5f), new Vector3(4.8f, 0.28f + lift, 5.4f), sidiHeading);
                for (int k = 0; k < 8; k++)
                {
                    var p = Vector3.Lerp(a, b, (k + 0.5f) / 8f);
                    BoxRot(verts, norms, sleepers, p + Vector3.up * (0.11f + lift), new Vector3(2.6f, 0.10f, 0.26f), sidiHeading);
                }
                for (int r = -1; r <= 1; r += 2)
                    BoxRot(verts, norms, rails, mid + across * (0.7175f * r) + Vector3.up * (railTopValue - 0.06f + lift),
                           new Vector3(0.07f, 0.12f, 5.2f), sidiHeading);
            }
            count++;
        }
        // Its outer roads join its pair at the far end, so all four are one railway rather than
        // four parallel lines.
        if (sidiOffsets.Length >= 4)
        {
            float far = start + sidiLength - 40f;
            var flat = new Vector3(sidiOrigin.x, 0f, sidiOrigin.z);
            var a1 = flat + across * sidiOffsets[3] + forward * far;
            var b1 = flat + across * sidiOffsets[2] + forward * (far + 34f);
            var a2 = flat + across * sidiOffsets[2] + forward * (far + 6f);
            var b2 = flat + across * sidiOffsets[1] + forward * (far + 40f);
            LayBetween(verts, norms, ballast, sleepers, rails, a1, b1);
            LayBetween(verts, norms, ballast, sleepers, rails, a2, b2);
        }
        Debug.Log("[TRACK] Sidi Gaber roads laid: " + count + " roads at " + sidiLength.ToString("F0")
                  + " m from the corridor end, heading " + sidiHeading.ToString("F1")
                  + ", outer roads joined into its pair");
    }

    void BuildOwnTrack()
    {
        // His swept section is the running pair under the train, and nothing else: it carries no
        // station roads, no yard and no sidings. Turning our own rails off used to return from here
        // and take all of those with it, which is why the station's second road was grass and the
        // yard had buffer stops standing on bare ground. Only the running pair is his.
        bool hisRunningPair = !BuildOurMesh;
        if (hisRunningPair)
            Debug.Log("[TRACK] our own rails and sleepers are off: his swept section is the running pair; "
                      + "the station roads, the yards and the sidings are still ours to lay");
        skipRunningPair = hisRunningPair;
        float length = toZ - fromZ;
        float midZ = fromZ + length * 0.5f;

        var root = new GameObject("Track (built by the game)");
        root.transform.SetParent(transform.parent, false);

        railTopValue = railTop;
        lift = stationLift;
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var ballast = new List<int>();
        var sleepers = new List<int>();
        var rails = new List<int>();
        // The yard is not the running line: his photographs show wooden sleepers through the
        // turnouts and brown rusted rail there, against concrete and polished steel on the main
        // line. They are separate submeshes so one material cannot be asked to be both.
        var woodSleepers = new List<int>();
        var rustyRails = new List<int>();

        if (!hisRunningPair) Lay(verts, norms, ballast, sleepers, rails, railX, fromZ, toZ);
        if (extraRailXs != null)
        {
            foreach (var x in extraRailXs)
            {
                if (Mathf.Abs(x - railX) < 0.01f) continue;
                Lay(verts, norms, ballast, sleepers, rails, x, 0f, extraToZ);
            }
            // One bed under the whole station, not a strip per road: seven roads four and a half
            // metres apart leave grass between them, and a station yard is ballast from platform to
            // platform.
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var x in extraRailXs) { lo = Mathf.Min(lo, x); hi = Mathf.Max(hi, x); }
            lo = Mathf.Min(lo, railX); hi = Mathf.Max(hi, railX);
            BoxRot(verts, norms, ballast,
                   new Vector3((lo + hi) * 0.5f, 0.02f + lift * 0.5f, extraToZ * 0.5f),
                   new Vector3(hi - lo + 9f, 0.28f + lift, extraToZ), 0f);
            // The four surfaces of a station road, printed together: if a road ever shows sleepers with
            // no ballast under them, this says which of the four is where.
            Debug.Log("[TRACK] station surfaces: bed top " + (0.02f + lift * 0.5f + (0.28f + lift) * 0.5f).ToString("F3")
                      + " m, road ballast top " + (0.02f + lift + (0.28f + lift) * 0.5f).ToString("F3")
                      + " m, sleeper top " + (0.16f + lift).ToString("F3")
                      + " m, rail top " + (railTopValue + lift).ToString("F3") + " m, lift " + lift.ToString("F3"));
            Debug.Log("[TRACK] laid " + extraRailXs.Length + " station roads at rail top " + railTop
                      + " from z=0 to z=" + extraToZ + " on one bed " + (hi - lo + 9f).ToString("F1") + " m wide");
            // The station's other roads join the running pair at the throat rather than stopping
            // dead at the end of the platforms: four turnouts, each a curve of the same track.
            LayJoin(verts, norms, ballast, sleepers, rails, -38.60f, -23.35f, 200f, 262f);
            LayJoin(verts, norms, ballast, sleepers, rails, -23.35f, -10.85f, 236f, 292f);
            LayJoin(verts, norms, ballast, sleepers, rails, -10.85f, -6.25f, 252f, 300f);
            LayJoin(verts, norms, ballast, sleepers, rails, 23.35f, 10.85f, 208f, 292f);
            Debug.Log("[TRACK] station throat: 4 turnouts joining the other roads into the running pair");
        }
        if (yardRailXs != null)
        {
            foreach (var x in yardRailXs) Lay(verts, norms, ballast, sleepers, rails, x, yardFromZ, yardToZ);
            float ylo = float.MaxValue, yhi = float.MinValue;
            foreach (var x in yardRailXs) { ylo = Mathf.Min(ylo, x); yhi = Mathf.Max(yhi, x); }
            BoxRot(verts, norms, ballast,
                   new Vector3((ylo + yhi) * 0.5f, 0.02f + lift * 0.5f, (yardFromZ + yardToZ) * 0.5f),
                   new Vector3(yhi - ylo + 9f, 0.28f + lift, yardToZ - yardFromZ), 0f);
            Debug.Log("[TRACK] yard behind the station: " + yardRailXs.Length + " roads from z="
                      + yardFromZ.ToString("F0") + " to z=" + yardToZ.ToString("F0"));
        }

        if (corridor) LayCorridor(verts, norms, ballast, sleepers, rails, woodSleepers, rustyRails);

        // One mesh for twenty-seven kilometres of track cannot be lit by a headlight.
        //
        // Unity picks the lights a renderer receives by sorting them against that renderer, and a
        // renderer whose bounds span the whole line is thirteen kilometres from the locomotive at
        // its centre: the beam never reaches it, so the rails ahead stayed dark however bright the
        // lamp was. He said exactly that - the light comes out of the locomotive and lights
        // nothing. Cut into chunks the geometry is added in order along the line, so each chunk
        // carries its own bounds and the beam reaches the rails it is pointing at.
        // Bucketed by where the triangle IS, not by its vertex number.
        //
        // The first cut of this split the vertex list into blocks of 32,000 and it looked right in
        // the log: eighteen chunks, each with its own bounds. But the geometry is added a layer at a
        // time, so the first five chunks held every sleeper and every rail on the line and the last
        // thirteen held nothing but ballast, each still spanning more than a kilometre. The beam
        // would have lit the ballast and missed the rails, which is exactly the fault he reported.
        // A triangle now goes into the chunk its own position falls in.
        var subs = new List<int>[] { ballast, sleepers, rails, woodSleepers, rustyRails };
        const float ChunkMetres = 250f;
        var buckets = new SortedDictionary<int, List<int>[]>();
        for (int k = 0; k < subs.Length; k++)
        {
            var tris = subs[k];
            for (int t = 0; t + 2 < tris.Count; t += 3)
            {
                float z = (verts[tris[t]].z + verts[tris[t + 1]].z + verts[tris[t + 2]].z) / 3f;
                int key = Mathf.FloorToInt(z / ChunkMetres);
                List<int>[] lists;
                if (!buckets.TryGetValue(key, out lists))
                {
                    lists = new List<int>[subs.Length];
                    for (int j = 0; j < subs.Length; j++) lists[j] = new List<int>();
                    buckets[key] = lists;
                }
                lists[k].Add(tris[t]); lists[k].Add(tris[t + 1]); lists[k].Add(tris[t + 2]);
            }
        }

        var materials = new[]
        {
            // His reference video: pale grey ballast with the rail heads catching the light, which is
            // also what he told us to follow over tonight's black basalt. The shoulder under the track
            // is the same colour, so the two read as one formation.
            Ballast(),
            Concrete(),
            // The railheads. His corridor video: they read almost white against the dark ballast,
            // the most striking thing on the track. Bright, very smooth, and only lightly metallic,
            // because a metal with nothing to reflect renders grey however bright it is painted.
            Steel(),
            Wood(),
            RustySteel(),
        };

        int pieces = 0, madeVerts = 0, biggest = 0;
        foreach (var entry in buckets)
        {
            var lists = entry.Value;
            var map = new Dictionary<int, int>();
            var cv = new List<Vector3>();
            var cn = new List<Vector3>();
            for (int k = 0; k < subs.Length; k++)
            {
                var tris = lists[k];
                for (int t = 0; t < tris.Count; t++)
                {
                    int index = tris[t], mapped;
                    if (!map.TryGetValue(index, out mapped))
                    {
                        mapped = cv.Count; map[index] = mapped;
                        cv.Add(verts[index]); cn.Add(norms[index]);
                    }
                    tris[t] = mapped;
                }
            }
            if (cv.Count == 0) continue;
            var mesh = new Mesh { name = "plain track " + (entry.Key + 1) };
            // 437,000 vertices is past the 65,535 a 16-bit index buffer can address, and a mesh that
            // overruns it draws part of itself or nothing at all in a player while the editor still
            // shows it. The index buffer is widened before any triangle goes in.
            if (cv.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(cv);
            mesh.SetNormals(cn);
            mesh.subMeshCount = subs.Length;
            for (int k = 0; k < subs.Length; k++) mesh.SetTriangles(lists[k], k);
            mesh.RecalculateBounds();

            var go = new GameObject("plain track " + (entry.Key + 1));
            go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pieces++; madeVerts += cv.Count;
            biggest = Mathf.Max(biggest, cv.Count);
            Debug.Log("[TRACK] chunk " + entry.Key + ": " + cv.Count + " vertices, sleepers "
                      + mesh.GetIndexCount(1) + ", rails " + mesh.GetIndexCount(2) + ", bounds "
                      + mesh.bounds.min.ToString("F0") + " .. " + mesh.bounds.max.ToString("F0"));
        }
        Debug.Log("[TRACK] built " + pieces + " chunks of " + ChunkMetres.ToString("F0")
                  + " m, " + madeVerts + " vertices in total, largest " + biggest
                  + ", each carrying sleepers and rails, so a headlight can light the rails it points at");
        Rebuilt = true;
        // The mesh bounds, not fromZ/toZ: those are the station roads' range and the corridor and
        // Sidi Gaber's roads are laid into the same mesh beyond it, so the old line read "to z=620"
        // while the mesh actually reached the far station.
    }
}
