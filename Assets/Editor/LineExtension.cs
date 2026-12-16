using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// The line north out of Ramses toward Shubra El Kheima.
//
// Everything is generated along one distance parameter, s, measured in metres from the
// north end of the Ramses platforms. The alignment is a real railway alignment: a table of
// curvature segments integrated into a path, so the line curves instead of running straight,
// and every lineside feature is placed by its distance along that path. Changing Length, the
// curve table, or the station position moves the whole line without rebuilding anything.
//
// The alignment is the real one, from OpenStreetMap: 7,663 m from Ramses to Shubra El
// Kheima, sampled into OsmPath.cs. The grade comes from SRTM. Both are data, not guesses.
public static class LineExtension
{
    public const float Length = 7663f;        // Ramses to Shubra El Kheima, from the OSM alignment

    // Build scope: a short stretch can be built and captured on its own, so the camera and the
    // track are always in the same picture. SCOPE_START/SCOPE_END come from the build script;
    // with them unset the whole corridor is built as before.
    static float EnvFloat(string name, float fallback)
    {
        var raw = System.Environment.GetEnvironmentVariable(name);
        float v;
        return !string.IsNullOrEmpty(raw) && float.TryParse(raw, System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out v) ? v : fallback;
    }
    public static readonly float ScopeStart = EnvFloat("SCOPE_START", 0f);
    public static readonly float ScopeEnd = EnvFloat("SCOPE_END", 0f);
    public static float LoopStart { get { return ScopeEnd > ScopeStart ? ScopeStart : 0f; } }
    public static float LoopEnd { get { return ScopeEnd > ScopeStart ? ScopeEnd : Length + Overrun; } }
    public const float Overrun = 220f;        // built past Shubra so the cut is not visible
    public const float StationEndZ = 100f;    // where the Ramses tracks stop today
    public const float RunSpacing = 4.2f;     // double-track spacing once out of the throat
    public const float ThroatLength = 260f;   // distance over which the pair converges
    public const float ShubraStart = 6600f;   // start of the Shubra El Kheima platforms
    public const float ShubraEnd = 6900f;     // end of the Shubra El Kheima platforms
    public const float BallastHalf = 6.6f;
    public const float Gauge = 1.435f;
    const float Step = 5f;

    // Gentle curves, as a real suburban alignment has. Positive radius curves right.
    static readonly float[,] Curves =
    {
        { 340f,  560f,  1600f },
        { 980f,  520f, -2200f },
        { 3200f, 500f,  2500f },
        { 4300f, 400f, -1400f },
        { 5250f, 600f,  2000f },
        { 5900f, 460f, -1800f },
    };

    static float[] px, pz, ph;
    static float MinY;
    static int Count => px.Length;

    public static float PairCentreX => (SceneBuilder.TrackX(3) + SceneBuilder.TrackX(4)) * 0.5f;

    static void BuildPath()
    {
        int n = Mathf.CeilToInt((Length + Overrun) / Step) + 2;
        px = new float[n]; pz = new float[n]; ph = new float[n];
        // The alignment is the real one, sampled from OpenStreetMap, anchored at the Ramses end
        // so the station block and the corridor share a frame.
        for (int i = 0; i < n; i++)
        {
            float tx, tz, th;
            OsmPath.Sample(i * Step, out tx, out tz, out th);
            px[i] = PairCentreX + tx;
            pz[i] = StationEndZ + tz;
            ph[i] = th;
            float elev = OsmPath.Elevation(i * Step);
            if (elev < MinY) MinY = elev;
        }
    }

    static float Curvature(float s)
    {
        for (int i = 0; i < Curves.GetLength(0); i++)
        {
            float start = Curves[i, 0], len = Curves[i, 1], radius = Curves[i, 2];
            if (s >= start && s < start + len) return 1f / radius;
        }
        return 0f;
    }

    static int Index(float s)
    {
        int i = Mathf.Clamp(Mathf.FloorToInt(s / Step), 0, Count - 1);
        return i;
    }

    // The path table is built on first use, so the render pass can ask for a position
    // in a fresh editor process without re-running the scene build.
    static void EnsurePath() { if (px == null) BuildPath(); }

    public static float X(float s) { EnsurePath(); int i = Index(s); return px[i]; }
    public static float Z(float s) { EnsurePath(); int i = Index(s); return pz[i]; }
    public static float Heading(float s) { EnsurePath(); int i = Index(s); return ph[i]; }
    public static float Y(float s) { return OsmPath.Elevation(Mathf.Clamp(s, 0f, Length + Overrun)); }
    public static float HeadingDeg(float s) => Heading(s) * Mathf.Rad2Deg;

    static float Spacing(float s)
    {
        float t = Mathf.Clamp01(s / ThroatLength);
        t = t * t * (3f - 2f * t);
        return Mathf.Lerp(SceneBuilder.IslandTrackSpacing, RunSpacing, t);
    }

    // side -1 is the western road (southbound, Egyptian trains run on the left),
    // side +1 is the eastern road (northbound toward Shubra).
    // The centreline between the two roads, for a camera that has to show both tracks.
    public static Vector3 OnCentreline(float s, float height)
    {
        return new Vector3(X(s), height + Y(s), Z(s));
    }

    public static Vector3 PointOnLine(float s, int side, float height)
    {
        float half = Spacing(s) * 0.5f * side;
        float h = Heading(s);
        return new Vector3(X(s) + Mathf.Cos(h) * half, height + Y(s), Z(s) - Mathf.Sin(h) * half);
    }

    // Accumulates boxes into one mesh so seven kilometres of sleepers is a handful of
    // draw calls instead of tens of thousands of GameObjects.
    class Mesher
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> tris = new List<int>();

        public void Box(Vector3 centre, float yawDegrees, Vector3 size, Vector2 uvScale)
        {
            var rot = Quaternion.Euler(0f, yawDegrees, 0f);
            for (int axis = 0; axis < 3; axis++)
            {
                int b = (axis + 1) % 3, c = (axis + 2) % 3;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int start = verts.Count;
                    Vector2[] quad = { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
                    foreach (var q in quad)
                    {
                        var p = Vector3.zero;
                        p[axis] = sign * size[axis] * 0.5f;
                        p[b] = (q.x - 0.5f) * size[b];
                        p[c] = (q.y - 0.5f) * size[c];
                        verts.Add(centre + rot * p);
                        uvs.Add(new Vector2(q.x * uvScale.x, q.y * uvScale.y));
                    }
                    if (sign > 0)
                    {
                        tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
                        tris.Add(start); tris.Add(start + 2); tris.Add(start + 3);
                    }
                    else
                    {
                        tris.Add(start); tris.Add(start + 2); tris.Add(start + 1);
                        tris.Add(start); tris.Add(start + 3); tris.Add(start + 2);
                    }
                }
            }
        }

        // A single quad, both windings, for surfaces a box cannot make: the sloped shoulder
        // of the ballast bed, for example.
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uvScale)
        {
            int start = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(uvScale.x, 0f));
            uvs.Add(new Vector2(uvScale.x, uvScale.y));
            uvs.Add(new Vector2(0f, uvScale.y));
            tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
            tris.Add(start); tris.Add(start + 2); tris.Add(start + 3);
            tris.Add(start); tris.Add(start + 2); tris.Add(start + 1);
            tris.Add(start); tris.Add(start + 3); tris.Add(start + 2);
        }

        public void Sphere(Vector3 centre, float radius)
        {
            const int rings = 6, segments = 10;
            for (int r = 0; r < rings; r++)
            {
                float p0 = Mathf.PI * r / rings, p1 = Mathf.PI * (r + 1) / rings;
                for (int c = 0; c < segments; c++)
                {
                    float t0 = 2f * Mathf.PI * c / segments, t1 = 2f * Mathf.PI * (c + 1) / segments;
                    Vector3 a = SpherePoint(centre, radius, p0, t0), b = SpherePoint(centre, radius, p0, t1);
                    Vector3 cc = SpherePoint(centre, radius, p1, t1), d = SpherePoint(centre, radius, p1, t0);
                    int s0 = verts.Count;
                    verts.Add(a); verts.Add(b); verts.Add(cc); verts.Add(d);
                    uvs.Add(new Vector2(c / (float)segments, 1f - r / (float)rings));
                    uvs.Add(new Vector2((c + 1) / (float)segments, 1f - r / (float)rings));
                    uvs.Add(new Vector2((c + 1) / (float)segments, 1f - (r + 1) / (float)rings));
                    uvs.Add(new Vector2(c / (float)segments, 1f - (r + 1) / (float)rings));
                    var n = Vector3.Cross(b - a, cc - a);
                    bool outward = Vector3.Dot(n, (a + cc) * 0.5f - centre) > 0f;
                    if (outward)
                    {
                        tris.Add(s0); tris.Add(s0 + 1); tris.Add(s0 + 2);
                        tris.Add(s0); tris.Add(s0 + 2); tris.Add(s0 + 3);
                    }
                    else
                    {
                        tris.Add(s0); tris.Add(s0 + 2); tris.Add(s0 + 1);
                        tris.Add(s0); tris.Add(s0 + 3); tris.Add(s0 + 2);
                    }
                }
            }
        }

        static Vector3 SpherePoint(Vector3 centre, float radius, float phi, float theta)
        {
            return centre + new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta)) * radius;
        }

        public GameObject Commit(string name, string material, Vector2 tiling, Transform parent)
        {
            var mesh = new Mesh();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/Scenes/" + name + ".asset");
            AssetDatabase.CreateAsset(mesh, path);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialLibrary.Get(material, tiling);
            Debug.Log("[SCENE] mesh " + name + ": " + verts.Count + " verts, y " + mesh.bounds.min.y.ToString("0.0") + ".." + mesh.bounds.max.y.ToString("0.0"));
            return go;
        }
    }

    static readonly float[] Crossings = { 780f, 1980f, 3180f, 4560f, 5720f };

    public static void Build()
    {
        BuildPath();
        var root = new GameObject("Line north to Shubra El Kheima");
        LogTrackGeometry();
        BuildGround(root.transform);
        BuildBallast(root.transform);
        for (int side = -1; side <= 1; side += 2) BuildTrack(root.transform, side);
        BuildRealTrack(root.transform);
        BuildCableTrough(root.transform);
        BuildBoundaryWall(root.transform);
        BuildYardFan(root.transform);
        BuildBufferStops(root.transform);
        BuildSignals(root.transform);
        BuildKilometrePosts(root.transform);
        BuildCrossings(root.transform);
        BuildOverbridges(root.transform);
        BuildSoundBarriers(root.transform);
        BuildTracksideIndustry(root.transform);
        BuildLitter(root.transform);
        BuildRamsesYard(root.transform);
        BuildMaterialStacks(root.transform);
        BuildWaterCrossing(root.transform);
        BuildMosque(root.transform);
        BuildTreeBelt(root.transform);
        BuildTrackKit(root.transform);
        BuildCorridorTurnout(root.transform);
        BuildSideRoads(root.transform);
        BuildDieselDepot(root.transform);
        BuildStationCity(root.transform);
        BuildStationPlaza(root.transform);
        BuildThroatPointwork(root.transform);
        BuildCanal(root.transform);
        BuildTracksideBuildings(root.transform);
        BuildBackdropCity(root.transform);
        BuildTracksideYards(root.transform);
        BuildOuterPlatforms(root.transform);
        BuildShubraStation(root.transform);
        Debug.Log("[SCENE] north extension: " + Length + " m, " + Crossings.Length + " level crossings, Shubra platforms at " + ShubraStart + "-" + ShubraEnd);
    }

    // Measures the two running lines instead of assuming they are parallel: separation and
    // heading at intervals, plus the worst deviation from the nominal spacing.
    static void LogTrackGeometry()
    {
        float minSep = 1e9f, maxSep = -1e9f, worstHeading = 0f;
        for (float s = 0f; s <= Length; s += 50f)
        {
            var a = PointOnLine(s, -1, 0f);
            var b = PointOnLine(s, 1, 0f);
            float sep = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
            if (s > ThroatLength)
            {
                minSep = Mathf.Min(minSep, sep);
                maxSep = Mathf.Max(maxSep, sep);
            }
            if (s > 0f && s < ThroatLength)
            {
                var a2 = PointOnLine(s + 5f, -1, 0f);
                var b2 = PointOnLine(s + 5f, 1, 0f);
                float ha = Mathf.Atan2(a2.x - a.x, a2.z - a.z) * Mathf.Rad2Deg;
                float hb = Mathf.Atan2(b2.x - b.x, b2.z - b.z) * Mathf.Rad2Deg;
                worstHeading = Mathf.Max(worstHeading, Mathf.Abs(Mathf.DeltaAngle(ha, hb)));
            }
            if (Mathf.Abs(s % 500f) < 0.01f)
                Debug.Log("[SCENE] geometry s=" + s.ToString("0") + ": separation " + sep.ToString("0.000") +
                          " m, centreline heading " + HeadingDeg(s).ToString("0.0") + " deg");
        }
        Debug.Log("[SCENE] geometry beyond the throat: separation " + minSep.ToString("0.000") + ".." + maxSep.ToString("0.000") +
                  " m (nominal " + RunSpacing.ToString("0.000") + "), worst heading difference in the throat " +
                  worstHeading.ToString("0.00") + " deg");
    }

    // The ground follows the line's own grade instead of sitting on one flat plane.
    // A single plane at the lowest elevation buried the track where the corridor is high
    // and left it floating where the corridor is low, so it is built as a graded ribbon.
    static void BuildGround(Transform parent)
    {
        EnsurePath();
        var ground = new Mesher();
        for (float s = LoopStart - 120f; s < LoopEnd + 120f; s += 20f)
        {
            float mid = s + 10f;
            var p = PointOnLine(mid, 1, -1.55f);
            // boxes overlap slightly along the run so curves never open a seam
            ground.Box(p, HeadingDeg(mid), new Vector3(700f, 0.30f, 21.5f), new Vector2(350f, 11f));
        }
        ground.Commit("Extension ground", "Ground", new Vector2(1f, 1f), parent);

        // a distant plain well below the corridor, so the horizon never shows a hard edge
        var far = GameObject.CreatePrimitive(PrimitiveType.Plane);
        far.name = "Far ground";
        far.transform.SetParent(parent, false);
        far.transform.position = new Vector3(X(Length * 0.5f), MinY - 22f, Z(Length * 0.5f));
        far.transform.localScale = new Vector3(6000f, 1f, 6000f);
        far.GetComponent<Renderer>().sharedMaterial = MaterialLibrary.Get("Ground", new Vector2(960f, 960f));
        Object.DestroyImmediate(far.GetComponent<Collider>());
        Debug.Log("[SCENE] ground ribbon follows the grade from y " + Y(0f).ToString("0.0") + " to y " + Y(Length).ToString("0.0"));
    }

    // The bed the track sits on: a raised crown with a stepped shoulder falling to the
    // ground on both sides, darker at the toe where it meets the soil.
    static void BuildBallast(Transform parent)
    {
        const float crownY = 0.34f;
        var formation = new Mesher();
        for (int side = -1; side <= 1; side += 2)
        {
            var crown = new Mesher();
            var shoulder = new Mesher();
            var slope = new Mesher();
            var weeds = new Mesher();
            int seed = 41;
            for (float s = LoopStart; s < LoopEnd; s += Step)
            {
                float mid = s + Step * 0.5f;
                if (OnWaterBridge(mid)) continue;
                float yaw = HeadingDeg(mid);
                // A narrow bed on a shoulder, the way the reference looks: ballast reaches
                // about 4.3 m each side of the two roads, then the shoulder falls away to the
                // ground. The old rings ran to 7.4 m each side and read as a sand road.
                // One bed per road: 3.5 m across the top, half a metre of shoulder past the
                // sleeper ends, then 1:1.5 slopes down to the ground.
                float[] ringWidth = { 3.5f, 4.5f };
                float[] ringDrop = { 0.00f, 0.04f };
                for (int i = 0; i < ringWidth.Length; i++)
                {
                    var p = PointOnLine(mid, side, crownY - ringDrop[i] - 0.04f);
                    var mesh = i < 2 ? crown : shoulder;
                    mesh.Box(p, yaw, new Vector3(ringWidth[i], 0.08f, Step + 0.5f), new Vector2(ringWidth[i] * 0.7f, (Step + 0.5f) * 0.7f));
                }
                // the shoulder falls away as a real sloped face to the ground, not as a
                // staircase of flat slabs, which is what read as a paved apron
                {
                    float sB = mid + Step * 0.5f;
                    var across = new Vector3(Mathf.Cos(Heading(mid)), 0f, -Mathf.Sin(Heading(mid)));
                    var acrossB = new Vector3(Mathf.Cos(Heading(sB)), 0f, -Mathf.Sin(Heading(sB)));
                    var topA = PointOnLine(mid, side, crownY - 0.10f) + across * (2.25f * side);
                    var topB = PointOnLine(sB, side, crownY - 0.10f) + acrossB * (2.25f * side);
                    var botA = PointOnLine(mid, side, -1.45f) + across * (4.10f * side);
                    var botB = PointOnLine(sB, side, -1.45f) + acrossB * (4.10f * side);
                    slope.Quad(topA, topB, botB, botA, new Vector2(1.5f, 1.5f));
                    shoulder.Box(PointOnLine(mid, side, crownY - 0.10f) + across * (2.30f * side), yaw,
                        new Vector3(0.12f, 0.10f, Step + 0.5f), Vector2.one);
                }
                // a wide formation strip that follows the grade, so the ground under the
                // corridor rises and falls with the line instead of sitting on one plane
                if (side < 0)
                {
                    var form = PointOnLine(mid, 1, -0.40f);
                    formation.Box(form, yaw, new Vector3(5.0f, 0.24f, Step + 0.6f), new Vector2(2f, 2f));
                    if (mid < 10f)
                    {
                        Debug.Log("[SCENE] ballast top y " + PointOnLine(mid, side, 0.31f).y.ToString("0.00") +
                                  ", formation top y " + (form.y + 0.12f).ToString("0.00") + " at s=" + mid.ToString("0"));
                    }
                }

                // no weed boxes: at this size they read as stray sleepers lying on the shoulder
            }
            string tag = side < 0 ? "west" : "east";
            crown.Commit("Ballast crown " + tag, "Ballast", new Vector2(1f, 1.6f), parent);
            shoulder.Commit("Ballast shoulder " + tag, "BallastEdge", new Vector2(1f, 1.6f), parent);
            slope.Commit("Ballast slope " + tag, "Ground", new Vector2(1f, 1f), parent);
        }
        formation.Commit("Formation ground", "BareGround", new Vector2(11f, 11f), parent);
    }

    // Sleepers at 0.6 m centres, square to the rail and bedded into the ballast, and rails
    // built as a real profile: rusty foot and web under a polished running surface.
    // Chainages where the camera actually resolves rail detail: base plates, bolts, the rail
    // section. Real modules go here and nowhere else, because they are 434 triangles a metre.
    static readonly float[] DetailWindows = { 185f, 640f, 700f, 2450f, 6470f, 6660f };

    static bool InDetailWindow(float s)
    {
        for (int i = 0; i < DetailWindows.Length; i++)
        {
            if (s >= DetailWindows[i] - 16f && s <= DetailWindows[i] + 152f) return true;
        }
        return false;
    }

    // Places the CC0 railway-track module (vinish.dev, CC BY 4.0) along the detail windows.
    // Its rail head sits 0.40 m above its origin, ours at 0.548 m, so it is lifted by the
    // difference; its own ballast then sits inside ours and never shows.
    static void BuildRealTrack(Transform parent)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/rail_straight.fbx");
        if (asset == null)
        {
            Debug.Log("[SCENE] real track module missing at Assets/Models/rail_straight.fbx");
            return;
        }
        var root = new GameObject("Real track modules");
        root.transform.SetParent(parent, false);
        int placed = 0;
        for (int side = -1; side <= 1; side += 2)
        {
            for (int w = 0; w < DetailWindows.Length; w++)
            {
                for (float s = DetailWindows[w] - 8f; s < DetailWindows[w] + 144f; s += 8f)
                {
                    var go = (GameObject)Object.Instantiate(asset);
                    go.transform.SetParent(root.transform, false);
                    go.transform.localPosition = PointOnLine(s + 4f, side, 0.148f);
                    go.transform.localRotation = Quaternion.Euler(0f, HeadingDeg(s + 4f), 0f);
                    placed++;
                }
            }
        }
        Debug.Log("[SCENE] real track modules placed: " + placed);
    }

    // A free CC0 railway track module kit (concrete straight, PCC parts) placed beside the
    // corridor for comparison: its ballast, sleepers, fastenings and rails are separate
    // meshes with their own PBR maps, which is what makes them read as separate things.
    static void BuildTrackKit(Transform parent)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/trackkit/track_kit.obj");
        if (asset == null)
        {
            Debug.Log("[SCENE] track kit missing at Assets/Models/trackkit/track_kit.obj");
            return;
        }
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var baseColor = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/trackkit/kit_basecolor.png");
        var normalMap = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/trackkit/kit_normal.png");
        Material Kit(string name, float metallic, float smooth)
        {
            var m = new Material(lit);
            m.name = name;
            if (baseColor != null) { m.SetTexture("_BaseMap", baseColor); m.SetTexture("_MainTex", baseColor); }
            if (normalMap != null)
            {
                m.SetTexture("_BumpMap", normalMap);
                m.SetFloat("_BumpScale", 1f);
                m.EnableKeyword("_NORMALMAP");
            }
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smooth);
            return m;
        }
        var kitBallast = Kit("KitBallast", 0.0f, 0.25f);
        var kitRail = Kit("KitRail", 0.75f, 0.55f);
        var kitSleeper = Kit("KitSleeper", 0.05f, 0.30f);

        var root = new GameObject("Track kit comparison");
        root.transform.SetParent(parent, false);
        int placed = 0;
        for (float s = 2990f; s < 3230f; s += 10f)
        {
            var go = (GameObject)Object.Instantiate(asset);
            go.name = "Track kit module";
            go.transform.SetParent(root.transform, false);
            var across = new Vector3(Mathf.Cos(Heading(s + 5f)), 0f, -Mathf.Sin(Heading(s + 5f)));
            var p = PointOnLine(s + 5f, -1, -1.30f) + across * -5.6f;
            go.transform.position = p;
            // the module runs along its own local X, our corridor runs along local Z
            go.transform.rotation = Quaternion.Euler(0f, HeadingDeg(s + 5f) - 90f, 0f);
            var mr = go.GetComponentInChildren<MeshRenderer>();
            if (mr != null)
            {
                var mats = new Material[mr.sharedMaterials.Length];
                var order = new[] { "kit_ballast", "kit_rail", "kit_sleeper" };
                for (int i = 0; i < mats.Length; i++)
                {
                    string n = i < order.Length ? order[i] : "kit_ballast";
                    mats[i] = n == "kit_rail" ? kitRail : (n == "kit_sleeper" ? kitSleeper : kitBallast);
                }
                mr.sharedMaterials = mats;
            }
            placed++;
        }
        Debug.Log("[SCENE] track kit modules placed: " + placed);
    }

    // A turnout on the running line: a diverging road that leaves the eastern road on a smooth
    // S-curve, with point blades at the toe, a frog and check rails where the rails cross, and
    // sleepers following the curve. The reference picture is a junction, so this has to read as
    // one: shallow divergence, continuous rails, and a visible crossing.
    static void BuildCorridorTurnout(Transform parent)
    {
        var root = new GameObject("Corridor turnout");
        root.transform.SetParent(parent, false);
        var rust = new Mesher();
        var head = new Mesher();
        var blades = new Mesher();
        var timbers = new Mesher();
        const float railFoot = 0.38f;
        const float s0 = 3068f;
        const float run = 33f;
        const float throwWidth = RunSpacing;
        const float gauge = 1.435f;

        System.Func<float, Vector3> road = t =>
        {
            float s = s0 + t * run;
            float off = throwWidth * (3f * t * t - 2f * t * t * t);
            var across = new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s)));
            return PointOnLine(s, 1, 0f) + across * off;
        };

        const int steps = 132;
        for (int i = 0; i < steps; i++)
        {
            float t0 = i / (float)steps, t1 = (i + 1) / (float)steps;
            var a = road(t0);
            var b = road(t1);
            var delta = b - a;
            float len = delta.magnitude;
            float yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
            var right = new Vector3(Mathf.Cos(yaw * Mathf.Deg2Rad), 0f, -Mathf.Sin(yaw * Mathf.Deg2Rad));
            var mid = (a + b) * 0.5f;
            for (int rail = -1; rail <= 1; rail += 2)
            {
                var c = mid + right * (gauge * 0.5f * rail);
                rust.Box(c + Vector3.up * (railFoot + 0.013f), yaw, new Vector3(0.16f, 0.026f, len + 0.02f), new Vector2(1f, 4f));
                rust.Box(c + Vector3.up * (railFoot + 0.074f), yaw, new Vector3(0.030f, 0.096f, len + 0.02f), new Vector2(1f, 4f));
                head.Box(c + Vector3.up * (railFoot + 0.145f), yaw, new Vector3(0.076f, 0.046f, len + 0.02f), new Vector2(1f, 4f));
            }
        }

        float sleepers = run / 0.62f;
        for (int i = 0; i <= (int)sleepers; i++)
        {
            float t = i / sleepers;
            var a = road(Mathf.Max(0f, t - 0.002f));
            var b = road(Mathf.Min(1f, t + 0.002f));
            float yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
            var c = road(t);
            float w = t > 0.28f && t < 0.5f ? 4.6f : 2.6f;
            timbers.Box(c + Vector3.up * 0.40f, yaw, new Vector3(w, 0.20f, 0.26f), Vector2.one);
        }

        for (int rail = -1; rail <= 1; rail += 2)
        {
            for (int i = 0; i < 18; i++)
            {
                float t0 = i / 18f * 0.24f, t1 = (i + 1) / 18f * 0.24f;
                var a = road(t0);
                var b = road(t1);
                float yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
                var right = new Vector3(Mathf.Cos(yaw * Mathf.Deg2Rad), 0f, -Mathf.Sin(yaw * Mathf.Deg2Rad));
                var c = (a + b) * 0.5f + right * (gauge * 0.5f * rail);
                float taper = 1f - i / 18f;
                blades.Box(c + Vector3.up * (railFoot + 0.11f), yaw, new Vector3(0.05f * taper + 0.012f, 0.14f, (b - a).magnitude + 0.02f), Vector2.one);
            }
        }

        var frogAt = road(0.34f);
        var frogYaw = HeadingDeg(s0 + 0.34f * run);
        blades.Box(frogAt + Vector3.up * (railFoot + 0.055f), frogYaw, new Vector3(0.36f, 0.11f, 2.2f), Vector2.one);
        for (int side = -1; side <= 1; side += 2)
        {
            var across = new Vector3(Mathf.Cos(frogYaw * Mathf.Deg2Rad), 0f, -Mathf.Sin(frogYaw * Mathf.Deg2Rad));
            rust.Box(frogAt + across * (0.86f * side) + Vector3.up * (railFoot + 0.10f), frogYaw,
                new Vector3(0.07f, 0.10f, 5.0f), new Vector2(1f, 2f));
        }

        rust.Commit("Corridor turnout web", "RailRust", new Vector2(1f, 60f), root.transform);
        head.Commit("Corridor turnout head", "RailHead", new Vector2(1f, 60f), root.transform);
        blades.Commit("Corridor turnout blades and frog", "RailRust", new Vector2(1f, 4f), root.transform);
        timbers.Commit("Corridor turnout sleepers", "SleeperConcrete", new Vector2(1f, 1f), root.transform);
        Debug.Log("[SCENE] corridor turnout at " + s0 + " m: " + run + " m S-curve to " + throwWidth + " m offset, blades, frog and check rails");
    }

    static void BuildTrack(Transform parent, int side)
    {
        const float ballastTop = 0.34f;
        const float sleeperDepth = 0.24f;
        const float sleeperTop = ballastTop + 0.07f;
        float sleeperCentre = sleeperTop - sleeperDepth * 0.5f;
        float railFoot = sleeperTop;

        var concrete = new Mesher();
        var timber = new Mesher();
        var weathered = new Mesher();
        int seed = 17;
        for (float s = LoopStart; s < LoopEnd; s += 0.62f)
        {
            if (OnWaterBridge(s) || InDetailWindow(s)) continue;
            seed = seed * 1103515245 + 12345;
            var p = PointOnLine(s, side, sleeperCentre);
            var size = new Vector3(2.6f, sleeperDepth, 0.28f);
            int tone = Mathf.Abs(seed >> 9) % 11;
            var mesh = tone == 0 ? timber : (tone < 3 ? weathered : concrete);
            mesh.Box(p, HeadingDeg(s), size, new Vector2(1f, 1f));
        }
        string tag = side < 0 ? "west" : "east";
        concrete.Commit("Sleepers concrete " + tag, "SleeperConcrete", new Vector2(1f, 1f), parent);
        weathered.Commit("Sleepers weathered " + tag, "SleeperTimber", new Vector2(1f, 1f), parent);
        timber.Commit("Sleepers timber " + tag, "Timber", new Vector2(1f, 1f), parent);

        float halfRail = Gauge * 0.5f;
        var rust = new Mesher();
        var head = new Mesher();
        const float railStep = 10f;
        for (float s = LoopStart; s < LoopEnd; s += railStep)
        {
            if (OnWaterBridge(s + railStep * 0.5f) || InDetailWindow(s + railStep * 0.5f)) continue;
            float mid = s + railStep * 0.5f;
            float h = Heading(mid);
            float yaw = h * Mathf.Rad2Deg;
            var right = new Vector3(Mathf.Cos(h), 0f, -Mathf.Sin(h));
            var centre = new Vector3(X(mid), 0f + Y(mid), Z(mid)) + right * (Spacing(mid) * 0.5f * side);
            for (int rail = -1; rail <= 1; rail += 2)
            {
                var line = centre + right * (halfRail * rail);
                // foot
                rust.Box(line + Vector3.up * (railFoot + 0.013f), yaw, new Vector3(0.16f, 0.026f, railStep + 0.3f), new Vector2(1f, 4f));
                // web
                rust.Box(line + Vector3.up * (railFoot + 0.026f + 0.048f), yaw, new Vector3(0.030f, 0.096f, railStep + 0.3f), new Vector2(1f, 4f));
                // head, polished by the wheels
                head.Box(line + Vector3.up * (railFoot + 0.026f + 0.096f + 0.023f), yaw, new Vector3(0.076f, 0.046f, railStep + 0.3f), new Vector2(1f, 4f));
            }
        }
        rust.Commit("Rails web " + tag, "RailRust", new Vector2(1f, 60f), parent);
        head.Commit("Rails head " + tag, "RailHead", new Vector2(1f, 60f), parent);
    }

    static void BuildCableTrough(Transform parent)
    {
        var m = new Mesher();
        for (float s = LoopStart; s < LoopEnd; s += Step)
        {
            var p = PointOnLine(s, 1, 0.18f) + new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s))) * 5.4f;
            m.Box(p, HeadingDeg(s), new Vector3(0.5f, 0.36f, Step + 0.4f), new Vector2(1f, 2f));
        }
        m.Commit("Cable trough", "Concrete", new Vector2(1f, 4f), parent);
    }

    static bool NearCrossing(float s)
    {
        foreach (float c in Crossings) if (Mathf.Abs(s - c) < 12f) return true;
        return false;
    }

    static void BuildBoundaryWall(Transform parent)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            var m = new Mesher();
            for (float s = LoopStart; s < LoopEnd; s += 10f)
            {
                if (NearCrossing(s) || InSoundBarrier(s)) continue;
                if (s % 210f < 26f) continue;
                var p = PointOnLine(s, side, 1.3f) + new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s))) * (9.4f * side);
                m.Box(p, HeadingDeg(s), new Vector3(0.32f, 2.6f, 10.2f), new Vector2(2f, 1f));
                if (Mathf.Abs(s % 40f) < 0.1f)
                    m.Box(p + Vector3.up * 0.16f, HeadingDeg(s), new Vector3(0.5f, 2.8f, 0.5f), Vector2.one);
            }
            m.Commit("Boundary wall " + (side < 0 ? "west" : "east"), "CreamWall", new Vector2(4f, 1f), parent);
        }
    }

    static void BuildBufferStops(Transform parent)
    {
        var root = new GameObject("Buffer stops");
        root.transform.SetParent(parent, false);
        for (int t = 0; t < SceneBuilder.TrackCount; t++)
        {
            if (t == 3 || t == 4 || t == 0 || t == 1 || t == 5 || t == 6) continue;
            float x = SceneBuilder.TrackX(t);
            SceneBuilder.Box("Buffer stop", new Vector3(x, 0.9f, StationEndZ - 6f), new Vector3(3.2f, 1.1f, 1.4f),
                "Concrete", Vector2.one, root.transform);
            SceneBuilder.Box("Buffer beam", new Vector3(x, 1.5f, StationEndZ - 5.4f), new Vector3(3.0f, 0.5f, 0.35f),
                "Hazard", new Vector2(4f, 1f), root.transform);
        }
    }

    static void BuildSignals(Transform parent)
    {
        var root = new GameObject("Signals");
        root.transform.SetParent(parent, false);
        var red = Lens("Red", new Color(0.95f, 0.12f, 0.10f));
        var amber = Lens("Amber", new Color(1f, 0.62f, 0.08f));
        var green = Lens("Green", new Color(0.18f, 0.92f, 0.38f));
        float[] at = { 70f, 760f, 1560f, 2460f, 3360f, 4360f, 5360f, 6280f };
        for (int i = 0; i < at.Length; i++)
        {
            float s = at[i];
            int side = i % 2 == 0 ? 1 : -1;
            var basePos = PointOnLine(s, side, 0f) + new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s))) * (6.4f * side);
            SceneBuilder.Box("Signal post", basePos + Vector3.up * 2.4f, new Vector3(0.2f, 4.8f, 0.2f), "RailSteel",
                Vector2.one, root.transform);
            var head = basePos + Vector3.up * 4.3f;
            SceneBuilder.Box("Signal head", head, new Vector3(0.5f, 1.5f, 0.3f), "RailSteel", Vector2.one, root.transform);
            float facing = HeadingDeg(s) + 180f;
            var rot = Quaternion.Euler(0f, facing, 0f);
            for (int l = 0; l < 3; l++)
            {
                var lens = GameObject.CreatePrimitive(PrimitiveType.Cube);
                lens.name = "Signal lens";
                lens.transform.SetParent(root.transform, false);
                lens.transform.position = head + new Vector3(0f, 0.48f - l * 0.48f, 0f) + rot * Vector3.forward * 0.17f;
                lens.transform.rotation = rot;
                lens.transform.localScale = new Vector3(0.26f, 0.26f, 0.06f);
                lens.GetComponent<Renderer>().sharedMaterial = l == 2 ? green : (l == 1 ? amber : red);
                Object.DestroyImmediate(lens.GetComponent<Collider>());
            }
            SceneBuilder.Box("Relay cabinet", basePos + Vector3.up * 0.8f + new Vector3(0f, 0f, -1.6f),
                new Vector3(0.9f, 1.6f, 0.6f), "Concrete", Vector2.one, root.transform);
        }
    }

    static void BuildKilometrePosts(Transform parent)
    {
        var m = new Mesher();
        for (float s = 500f; s < Length; s += 500f)
        {
            var p = PointOnLine(s, -1, 0.5f) + new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s))) * -6.9f;
            m.Box(p, HeadingDeg(s), new Vector3(0.24f, 1.0f, 0.08f), Vector2.one);
        }
        m.Commit("Kilometre posts", "CreamWall", Vector2.one, parent);
    }

    static void BuildCrossings(Transform parent)
    {
        var root = new GameObject("Level crossings");
        root.transform.SetParent(parent, false);
        var asphalt = Surface("Asphalt", new Color(0.19f, 0.19f, 0.20f), 0.18f);
        foreach (float s in Crossings)
        {
            float yaw = HeadingDeg(s);
            var rot = Quaternion.Euler(0f, yaw, 0f);
            var centre = new Vector3(X(s), 0.34f + Y(s), Z(s));
            var road = GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.name = "Crossing road";
            road.transform.SetParent(root.transform, false);
            road.transform.position = centre;
            road.transform.rotation = rot;
            road.transform.localScale = new Vector3(52f, 0.12f, 9f);
            road.GetComponent<Renderer>().sharedMaterial = asphalt;
            Object.DestroyImmediate(road.GetComponent<Collider>());

            for (int side = -1; side <= 1; side += 2)
            {
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    var post = centre + rot * new Vector3(4.6f * side, 0f, 5.4f * dir);
                    SceneBuilder.Box("Crossing post", post + Vector3.up * 1.1f, new Vector3(0.18f, 2.2f, 0.18f),
                        "RailSteel", Vector2.one, root.transform);
                    SceneBuilder.Box("Crossing boom", post + Vector3.up * 2.0f, new Vector3(4.2f, 0.16f, 0.16f),
                        "Hazard", new Vector2(4f, 1f), root.transform);
                }
                SceneBuilder.Box("Crossing lamp", centre + rot * new Vector3(6.0f * side, 0f, 0f) + Vector3.up * 2.6f,
                    new Vector3(0.4f, 0.4f, 0.4f), "LampGlow", Vector2.one, root.transform);
            }
            var hut = centre + rot * new Vector3(9.5f, 0f, 6.5f);
            SceneBuilder.Box("Crossing hut", hut + Vector3.up * 1.4f, new Vector3(2.6f, 2.8f, 2.4f), "CreamWall",
                new Vector2(2f, 1f), root.transform);
            SceneBuilder.Box("Crossing hut roof", hut + Vector3.up * 2.9f, new Vector3(3.0f, 0.2f, 2.8f), "Concrete",
                Vector2.one, root.transform);
        }
    }

    static void BuildCanal(Transform parent)
    {
        var root = new GameObject("Canal");
        root.transform.SetParent(parent, false);
        var water = Surface("CanalWater", new Color(0.16f, 0.29f, 0.28f), 0.82f);
        for (float s = 2150f; s < 3650f; s += Step)
        {
            var p = new Vector3(X(s), -0.55f + Y(s), Z(s)) + new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s))) * -34f;
            var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name = "Canal water";
            strip.transform.SetParent(root.transform, false);
            strip.transform.position = p;
            strip.transform.rotation = Quaternion.Euler(0f, HeadingDeg(s), 0f);
            strip.transform.localScale = new Vector3(42f, 0.1f, Step + 0.5f);
            strip.GetComponent<Renderer>().sharedMaterial = water;
            Object.DestroyImmediate(strip.GetComponent<Collider>());

            var bank = new Vector3(X(s), 0.35f + Y(s), Z(s)) + new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s))) * -11.5f;
            SceneBuilder.Box("Canal bank", bank, new Vector3(2.4f, 0.8f, Step + 0.4f), "Concrete", Vector2.one, root.transform);
        }
    }

    static readonly float[,] BarrierRanges = { { 1250f, 2150f }, { 4250f, 4950f } };

    static bool InSoundBarrier(float s)
    {
        for (int i = 0; i < BarrierRanges.GetLength(0); i++)
            if (s >= BarrierRanges[i, 0] && s < BarrierRanges[i, 1]) return true;
        return false;
    }

    // Concrete sound-barrier panels with the tapered cap seen along the real corridor.
    static void BuildSoundBarriers(Transform parent)
    {
        var root = new GameObject("Sound barriers");
        root.transform.SetParent(parent, false);
        var m = new Mesher();
        for (int side = -1; side <= 1; side += 2)
        {
            for (float s = LoopStart; s < LoopEnd; s += 4f)
            {
                if (!InSoundBarrier(s) || NearCrossing(s)) continue;
                var across = new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s)));
                var p = PointOnLine(s, side, 1.45f) + across * (9.4f * side);
                m.Box(p, HeadingDeg(s), new Vector3(0.26f, 2.9f, 3.9f), new Vector2(1f, 1f));
                m.Box(p + Vector3.up * 1.5f, HeadingDeg(s), new Vector3(0.34f, 0.22f, 4.1f), Vector2.one);
            }
        }
        m.Commit("Sound barrier panels", "PanelConcrete", new Vector2(2f, 1f), parent);
    }

    static void BuildOverbridges(Transform parent)
    {
        var root = new GameObject("Road overbridges");
        root.transform.SetParent(parent, false);
        foreach (float s in new float[] { 430f, 3900f })
        {
            var rot = Quaternion.Euler(0f, HeadingDeg(s), 0f);
            var across = new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s)));
            var centre = new Vector3(X(s), 7.0f + Y(s), Z(s));
            var deck = SceneBuilder.Box("Overbridge deck", centre, new Vector3(30f, 1.1f, 9f), "Concrete",
                new Vector2(6f, 2f), root.transform);
            deck.transform.rotation = rot;
            for (int side = -1; side <= 1; side += 2)
            {
                var parapet = SceneBuilder.Box("Overbridge parapet", centre + Vector3.up * 0.85f + rot * new Vector3(0f, 0f, side * 4.3f),
                    new Vector3(30f, 1.1f, 0.4f), "PanelConcrete", Vector2.one, root.transform);
                parapet.transform.rotation = rot;
                var pier = SceneBuilder.Box("Overbridge pier", centre + across * (11f * side) + Vector3.down * 3.7f,
                    new Vector3(2.2f, 4.6f, 8.4f), "Concrete", Vector2.one, root.transform);
                pier.transform.rotation = rot;
            }
        }
    }

    // A blue-roofed workshop and a green construction fence, as in the leaving-Cairo footage.
    static void BuildTracksideIndustry(Transform parent)
    {
        var root = new GameObject("Trackside industry");
        root.transform.SetParent(parent, false);
        float s = 270f;
        var across = new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s)));
        var basePos = new Vector3(X(s), 0f + Y(s), Z(s)) + across * -26f;
        SceneBuilder.Box("Industrial shed", basePos + Vector3.up * 6f, new Vector3(22f, 12f, 44f), "CreamWall",
            new Vector2(6f, 3f), root.transform);
        var roof = SceneBuilder.Box("Industrial shed roof", basePos + Vector3.up * 12.4f, new Vector3(24f, 0.5f, 46f),
            "RoofBlue", new Vector2(8f, 8f), root.transform);
        roof.transform.rotation = Quaternion.Euler(0f, HeadingDeg(s), 0f);

        var m = new Mesher();
        for (float f = 150f; f < 330f; f += 3f)
        {
            var acrossF = new Vector3(Mathf.Cos(Heading(f)), 0f, -Mathf.Sin(Heading(f)));
            var p = PointOnLine(f, -1, 1.15f) + acrossF * -11.5f;
            m.Box(p, HeadingDeg(f), new Vector3(0.08f, 2.3f, 2.9f), Vector2.one);
        }
        m.Commit("Construction fence", "FenceGreen", new Vector2(1f, 1f), parent);
    }

    static bool NearLandmark(float s)
    {
        if (s < 340f) return true;                  // open forecourt in front of Ramses
        if (s > 240f && s < 840f) return true;
        if (s > 4520f && s < 4980f) return true;
        if (s > 6420f && s < 7000f) return true;
        return false;
    }

    // Continuous urban frontage: ragged rooflines, real windows and balconies on the face
    // that looks at the track, rooftop tanks, and clear ground held around the landmarks.
    // A second and a third row of blocks behind the trackside frontage, so the corridor
    // does not end at the boundary wall with bare ground behind it.
    static void BuildBackdropCity(Transform parent)
    {
        var root = new GameObject("Backdrop city");
        root.transform.SetParent(parent, false);
        var walls = new Mesher();
        var wallsPale = new Mesher();
        var wallsDark = new Mesher();
        int seed = 907;
        for (float s0 = LoopStart; s0 < LoopEnd; s0 += 42f)
        {
            if (s0 > 4520f && s0 < 4980f) continue;   // keep the water crossing open
            for (int side = -1; side <= 1; side += 2)
            {
                for (int row = 0; row < 2; row++)
                {
                    seed = seed * 1103515245 + 12345;
                    if (Mathf.Abs(seed >> 17) % 5 == 0) continue;
                    float off = (58f + row * 46f + (Mathf.Abs(seed >> 8) % 100) * 0.5f) * side;
                    float s = s0 + (Mathf.Abs(seed >> 12) % 100) * 0.2f;
                    float h = 9f + Mathf.Abs(seed >> 4) % 16;
                    float w = 14f + Mathf.Abs(seed >> 6) % 14;
                    float d = 12f + Mathf.Abs(seed >> 10) % 10;
                    float yaw = HeadingDeg(s) + 90f;
                    var across = new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s)));
                    var p = new Vector3(X(s), h * 0.5f + Y(s), Z(s)) + across * off;
                    int tint = Mathf.Abs(seed >> 14) % 3;
                    var mesh = tint == 0 ? walls : (tint == 1 ? wallsPale : wallsDark);
                    mesh.Box(p, yaw, new Vector3(w, h, d), new Vector2(4f, 5f));
                }
            }
        }
        walls.Commit("Backdrop blocks", "BrickWall", new Vector2(2f, 2f), root.transform);
        wallsPale.Commit("Backdrop blocks pale", "BrickPale", new Vector2(2f, 2f), root.transform);
        wallsDark.Commit("Backdrop blocks dark", "Concrete", new Vector2(2f, 2f), root.transform);
        Debug.Log("[SCENE] backdrop city behind both sides of the corridor");
    }

    // Low yards, workshops and yard walls just behind the boundary wall, so the strip
    // between the wall and the first row of blocks is not bare ground.
    static void BuildTracksideYards(Transform parent)
    {
        var root = new GameObject("Trackside yards");
        root.transform.SetParent(parent, false);
        var sheds = new Mesher();
        var roofs = new Mesher();
        var wallsLow = new Mesher();
        int seed = 613;
        for (float s0 = LoopStart; s0 < LoopEnd; s0 += 58f)
        {
            if (NearCrossing(s0) || NearLandmark(s0)) continue;
            for (int side = -1; side <= 1; side += 2)
            {
                seed = seed * 1103515245 + 12345;
                if (Mathf.Abs(seed >> 11) % 3 == 0) continue;
                float s = s0 + (Mathf.Abs(seed >> 7) % 100) * 0.12f;
                float off = (19.5f + (Mathf.Abs(seed >> 9) % 100) * 0.045f) * side;
                float h = 2.6f + Mathf.Abs(seed >> 5) % 3;
                float w = 7f + Mathf.Abs(seed >> 13) % 9;
                float d = 5f + Mathf.Abs(seed >> 3) % 6;
                float yaw = HeadingDeg(s) + 90f;
                var across = new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s)));
                var p = new Vector3(X(s), h * 0.5f + Y(s), Z(s)) + across * off;
                sheds.Box(p, yaw, new Vector3(w, h, d), new Vector2(2f, 2f));
                roofs.Box(p + Vector3.up * (h * 0.5f + 0.12f), yaw, new Vector3(w + 0.5f, 0.22f, d + 0.5f), new Vector2(2f, 2f));
                wallsLow.Box(p + across * (3.5f * side), yaw, new Vector3(0.3f, 1.6f, d + 6f), Vector2.one);
            }
        }
        sheds.Commit("Yard sheds", "Concrete", new Vector2(2f, 2f), root.transform);
        roofs.Commit("Yard shed roofs", "RoofBlue", new Vector2(2f, 2f), root.transform);
        wallsLow.Commit("Yard walls", "BrickPale", new Vector2(1f, 1f), root.transform);
        Debug.Log("[SCENE] trackside yards behind the wall on both sides");
    }

    static void BuildTracksideBuildings(Transform parent)
    {
        var root = new GameObject("Trackside buildings");
        root.transform.SetParent(parent, false);
        var walls = new Mesher();
        var wallsPale = new Mesher();
        var wallsDark = new Mesher();
        var glass = new Mesher();
        var tanks = new Mesher();
        var shutters = new Mesher();
        int seed = 11;
        for (float s0 = LoopStart; s0 < LoopEnd; s0 += 34f)
        {
            if (NearCrossing(s0) || NearLandmark(s0)) continue;
            for (int side = -1; side <= 1; side += 2)
            {
                seed = seed * 1103515245 + 12345;
                int count = 1 + Mathf.Abs(seed >> 9) % 2;
                for (int k = 0; k < count; k++)
                {
                    seed = seed * 1103515245 + 12345;
                    float s = s0 + k * 15f + (Mathf.Abs(seed >> 16) % 100) * 0.1f;
                    float off = (27f + (Mathf.Abs(seed >> 8) % 100) * 0.36f) * side;
                    float h = 7f + Mathf.Abs(seed >> 12) % 19;
                    float w = 9f + Mathf.Abs(seed >> 3) % 15;
                    float d = 8f + Mathf.Abs(seed >> 5) % 12;
                    float yaw = HeadingDeg(s) + 90f;
                    var rot = Quaternion.Euler(0f, yaw, 0f);
                    var across = new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s)));
                    var p = new Vector3(X(s), h * 0.5f + Y(s), Z(s)) + across * off;
                    int tint = Mathf.Abs(seed >> 11) % 3;
                    var wallMesh = tint == 0 ? walls : (tint == 1 ? wallsPale : wallsDark);
                    wallMesh.Box(p, yaw, new Vector3(w, h, d), new Vector2(4f, 5f));
                    tanks.Box(p + Vector3.up * (h * 0.5f + 1.4f) + rot * new Vector3(-w * 0.18f, 0f, d * 0.2f), yaw,
                        new Vector3(2.6f, 2.8f, 2.2f), Vector2.one);
                    if (Mathf.Abs(seed >> 6) % 2 == 0)
                        tanks.Box(p + Vector3.up * (h * 0.5f + 0.9f) + rot * new Vector3(w * 0.3f, 0f, -d * 0.25f), yaw,
                            new Vector3(0.9f, 1.6f, 0.9f), Vector2.one);

                    float face = -side;
                    var faceCentre = p + rot * new Vector3(0f, 0f, face * (d * 0.5f + 0.06f));
                    for (int floor = 0; floor < 7; floor++)
                    {
                        float y = 2.6f + floor * 2.9f;
                        if (y > h - 1.8f) break;
                        int bays = 3 + Mathf.Abs(seed >> (floor + 2)) % 3;
                        for (int bay = 0; bay < bays; bay++)
                        {
                            float fx = (bay + 0.5f) / bays - 0.5f;
                            var wp = faceCentre + rot * new Vector3(fx * w * 0.86f, y - h * 0.5f, 0f);
                            glass.Box(wp, yaw, new Vector3(0.95f, 1.35f, 0.09f), Vector2.one);
                        }
                        if (floor % 2 == 1 && Mathf.Abs(seed >> (floor + 7)) % 3 != 0)
                        {
                            var bp = faceCentre + rot * new Vector3(0f, y - h * 0.5f - 0.55f, face * 0.35f);
                            tanks.Box(bp, yaw, new Vector3(w * 0.72f, 0.14f, 0.7f), Vector2.one);
                        }
                    }
                    shutters.Box(p + Vector3.down * (h * 0.5f - 1.7f) + rot * new Vector3(0f, 0f, face * (d * 0.5f + 0.08f)), yaw,
                        new Vector3(w * 0.78f, 3.4f, 0.1f), Vector2.one);
                    tanks.Box(p + Vector3.up * (h * 0.5f + 0.6f) + rot * new Vector3(w * 0.2f, 0f, d * 0.15f), yaw,
                        new Vector3(1.5f, 1.2f, 1.5f), Vector2.one);
                    tanks.Box(p + Vector3.up * (h * 0.5f + 0.5f) + rot * new Vector3(-w * 0.22f, 0f, -d * 0.12f), yaw,
                        new Vector3(1.1f, 1.0f, 1.8f), Vector2.one);
                }
            }
        }
        walls.Commit("Brick blocks", "BrickWall", new Vector2(4f, 5f), parent);
        wallsPale.Commit("Brick blocks pale", "BrickPale", new Vector2(4f, 5f), parent);
        wallsDark.Commit("Brick blocks dark", "BrickDark", new Vector2(4f, 5f), parent);
        glass.Commit("Windows", "DarkGlass", Vector2.one, parent);
        tanks.Commit("Balconies and tanks", "Concrete", Vector2.one, parent);
        shutters.Commit("Shopfront shutters", "RailSteel", Vector2.one, parent);
        Debug.Log("[SCENE] urban frontage: windows, balconies, clear ground held around the landmarks");
    }

    // Litter along the ballast shoulders, as in the footage: the corridor is never clean.
    static void BuildLitter(Transform parent)
    {
        var m = new Mesher();
        int seed = 5;
        for (float s = 40f; s < Length; s += 7f)
        {
            seed = seed * 1103515245 + 12345;
            int n = 1 + Mathf.Abs(seed >> 7) % 3;
            for (int i = 0; i < n; i++)
            {
                seed = seed * 1103515245 + 12345;
                float off = ((Mathf.Abs(seed >> 9) % 100) / 100f - 0.5f) * 17f;
                float along = s + (Mathf.Abs(seed >> 3) % 100) * 0.06f;
                var across = new Vector3(Mathf.Cos(Heading(along)), 0f, -Mathf.Sin(Heading(along)));
                var p = new Vector3(X(along), 0.2f + Y(along), Z(along)) + across * off;
                float w = 0.16f + (Mathf.Abs(seed >> 5) % 100) * 0.004f;
                m.Box(p, HeadingDeg(along) + Mathf.Abs(seed) % 90, new Vector3(w, 0.06f, w * 1.4f), Vector2.one);
            }
        }
        m.Commit("Lineside litter", "CreamWall", Vector2.one, parent);
    }

    // Dense pointwork in the platform area, as in the footage shot leaving the platforms.
    // Crossovers between adjacent platform roads: shallow divergence, point blades at the
    // toe, a frog where the rails cross and check rails either side of it.
    static void BuildThroatPointwork(Transform parent)
    {
        var root = new GameObject("Ramses throat pointwork");
        root.transform.SetParent(parent, false);
        var rust = new Mesher();
        var head = new Mesher();
        var blades = new Mesher();
        var timbers = new Mesher();
        const float railFoot = 0.38f;
        int[] pairs = { 0, 2, 4 };
        foreach (int i in pairs)
        {
            float x1 = SceneBuilder.TrackX(i), x2 = SceneBuilder.TrackX(i + 1);
            for (int dir = 0; dir < 2; dir++)
            {
                float z1 = dir == 0 ? 34f : 128f;
                const float run = 62f;
                var a = new Vector3(x1, 0f, z1);
                var b = new Vector3(x2, 0f, z1 + run);
                var delta = b - a;
                float yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                float len = delta.magnitude;
                var right = new Vector3(Mathf.Cos(yaw * Mathf.Deg2Rad), 0f, -Mathf.Sin(yaw * Mathf.Deg2Rad));

                for (int rail = -1; rail <= 1; rail += 2)
                {
                    var from = a + right * (Gauge * 0.5f * rail);
                    var to = b + right * (Gauge * 0.5f * rail);
                    var mid = (from + to) * 0.5f;
                    rust.Box(mid + Vector3.up * (railFoot + 0.013f), yaw, new Vector3(0.16f, 0.026f, len), new Vector2(1f, 4f));
                    rust.Box(mid + Vector3.up * (railFoot + 0.074f), yaw, new Vector3(0.030f, 0.096f, len), new Vector2(1f, 4f));
                    head.Box(mid + Vector3.up * (railFoot + 0.145f), yaw, new Vector3(0.076f, 0.046f, len), new Vector2(1f, 4f));

                    // point blade: a thin taper at the toe of the diverging road
                    var bladeBase = from + (to - from).normalized * 4.5f;
                    blades.Box(bladeBase + Vector3.up * (railFoot + 0.10f), yaw, new Vector3(0.045f, 0.13f, 9f), new Vector2(1f, 2f));
                }

                // frog: a block where the two roads cross, about two thirds along
                var cross = Vector3.Lerp(a, b, 0.62f) + Vector3.up * (railFoot + 0.05f);
                blades.Box(cross, yaw, new Vector3(0.42f, 0.10f, 2.6f), Vector2.one);
                // check rails beside the frog
                for (int side = -1; side <= 1; side += 2)
                {
                    var check = Vector3.Lerp(a, b, 0.62f) + right * (0.95f * side) + Vector3.up * (railFoot + 0.10f);
                    rust.Box(check, yaw, new Vector3(0.07f, 0.10f, 5.5f), new Vector2(1f, 2f));
                }

                // sleepers along the turnout, on the bisector
                for (float t = 0f; t <= 1f; t += 0.6f / len)
                {
                    var c = Vector3.Lerp(a, b, t);
                    timbers.Box(c + Vector3.up * 0.28f, yaw, new Vector3(2.9f, 0.20f, 0.26f), new Vector2(1f, 1f));
                }
            }
        }
        rust.Commit("Turnout web", "RailRust", new Vector2(1f, 60f), root.transform);
        head.Commit("Turnout head", "RailHead", new Vector2(1f, 60f), root.transform);
        blades.Commit("Turnout blades and frogs", "RailRust", new Vector2(1f, 4f), root.transform);
        timbers.Commit("Turnout sleepers", "SleeperConcrete", new Vector2(1f, 1f), root.transform);
        Debug.Log("[SCENE] throat pointwork: shallow crossovers with blades, frogs and check rails");
    }

    static void BuildShubraStation(Transform parent)
    {
        var root = new GameObject("Shubra El Kheima");
        root.transform.SetParent(parent, false);
        float mid = (ShubraStart + ShubraEnd) * 0.5f;
        float yaw = HeadingDeg(mid);
        var rot = Quaternion.Euler(0f, yaw, 0f);
        float length = ShubraEnd - ShubraStart;
        var across = new Vector3(Mathf.Cos(Heading(mid)), 0f, -Mathf.Sin(Heading(mid)));

        for (int side = -1; side <= 1; side += 2)
        {
            var centre = PointOnLine(mid, side, 0f) + across * (3.9f * side);
            SceneBuilder.Box("Shubra platform", centre + Vector3.up * 0.55f, new Vector3(3.2f, 1.1f, length), "Concrete",
                new Vector2(2f, 20f), root.transform);
            SceneBuilder.Box("Platform edge line", centre + Vector3.up * 1.11f + across * (-1.45f * side),
                new Vector3(0.16f, 0.03f, length), "YellowSteel", new Vector2(1f, 20f), root.transform);
            SceneBuilder.Box("Platform fascia", centre + Vector3.up * 0.5f + across * (1.62f * side),
                new Vector3(0.14f, 1.0f, length), "Concrete", new Vector2(1f, 20f), root.transform);

            float canopyStart = mid - 100f, canopyEnd = mid + 100f;
            var canopyCentre = PointOnLine(mid, side, 0f) + across * (3.4f * side);
            SceneBuilder.Box("Canopy roof", canopyCentre + Vector3.up * 4.6f, new Vector3(4.8f, 0.18f, canopyEnd - canopyStart),
                "YellowSteel", new Vector2(2f, 20f), root.transform);
            for (float s = canopyStart; s <= canopyEnd; s += 12f)
            {
                var post = PointOnLine(s, side, 0f) + across * (4.9f * side);
                SceneBuilder.Box("Canopy post", post + Vector3.up * 2.3f, new Vector3(0.22f, 4.6f, 0.22f), "RailSteel",
                    Vector2.one, root.transform);
                SceneBuilder.Box("Canopy beam", post + Vector3.up * 4.4f, new Vector3(1.4f, 0.16f, 0.16f), "RailSteel",
                    Vector2.one, root.transform);
            }

            for (int end = 0; end < 2; end++)
            {
                float s = end == 0 ? canopyStart + 8f : canopyEnd - 8f;
                var post = PointOnLine(s, side, 0f) + across * (4.2f * side);
                SceneBuilder.Box("Name board", post + Vector3.up * 2.6f, new Vector3(0.12f, 1.0f, 3.6f), "CreamWall",
                    Vector2.one, root.transform);
                SceneBuilder.Box("Name board band", post + Vector3.up * 2.95f, new Vector3(0.15f, 0.3f, 3.6f), "BlueEnamel",
                    Vector2.one, root.transform);
                SceneBuilder.Box("Board post", post + Vector3.up * 1.1f, new Vector3(0.16f, 2.2f, 0.16f), "RailSteel",
                    Vector2.one, root.transform);
            }
        }

        var bridgeCentre = new Vector3(X(mid), 6.2f + Y(mid), Z(mid));
        var deck = SceneBuilder.Box("Footbridge deck", bridgeCentre, new Vector3(17f, 0.3f, 1.2f), "Concrete", Vector2.one, root.transform);
        deck.transform.rotation = rot;
        for (int side = -1; side <= 1; side += 2)
        {
            SceneBuilder.Box("Footbridge stairs", bridgeCentre + across * (8.2f * side) + Vector3.up * -2.0f,
                new Vector3(3.2f, 4.4f, 1.6f), "Concrete", Vector2.one, root.transform);
            SceneBuilder.Box("Footbridge column", bridgeCentre + across * (4.2f * side) + Vector3.up * -2.9f,
                new Vector3(0.5f, 2.2f, 0.5f), "Concrete", Vector2.one, root.transform);
        }

        var building = PointOnLine(mid + 40f, 1, 0f) + across * 15f;
        SceneBuilder.Box("Shubra station building", building + Vector3.up * 4f, new Vector3(9f, 8f, 34f), "CreamWall",
            new Vector2(6f, 3f), root.transform);
        SceneBuilder.Box("Station entrance canopy", building + Vector3.up * 3.2f + across * -5.5f, new Vector3(3.5f, 0.2f, 20f),
            "Concrete", Vector2.one, root.transform);
        Debug.Log("[SCENE] Shubra El Kheima: platforms " + ShubraStart + "-" + ShubraEnd + ", canopy, name boards, footbridge");
    }

    // Ramses: the uncovered platforms that sit outside the trainshed on the Delta side.
    // Four islands on their own roads, open to the sky, with light flat canopies, a footbridge
    // and stairs, so the group reads as a separate part of the station rather than more shed.
    public const float YardStartX = 37f;
    const float YardPairSpacing = 4.6f;

    static void BuildOuterPlatforms(Transform parent)
    {
        var root = new GameObject("Ramses uncovered platforms");
        root.transform.SetParent(parent, false);
        float yardWidth = 2f * (SceneBuilder.IslandTrackSpacing + YardPairSpacing) - YardPairSpacing + 4f;
        SceneBuilder.Box("Outer yard ballast", new Vector3(YardStartX + yardWidth * 0.5f - 1f, 0.15f, 0f),
            new Vector3(yardWidth, 0.3f, 200f), "Ballast", new Vector2(6f, 40f), root.transform);

        for (int p = 0; p < 2; p++)
        {
            float left = YardStartX + p * (SceneBuilder.IslandTrackSpacing + YardPairSpacing);
            float right = left + SceneBuilder.IslandTrackSpacing;
            float centre = (left + right) * 0.5f;
            YardTrack(root.transform, left);
            YardTrack(root.transform, right);

            SceneBuilder.Box("Outer platform", new Vector3(centre, 0.5f, -10f), new Vector3(3.4f, 1.0f, 160f),
                "Concrete", new Vector2(2f, 40f), root.transform);
            for (int edge = -1; edge <= 1; edge += 2)
                SceneBuilder.Box("Outer platform edge", new Vector3(centre + edge * 1.66f, 1.01f, -10f),
                    new Vector3(0.12f, 0.03f, 160f), "YellowSteel", new Vector2(1f, 40f), root.transform);

            // A light flat canopy over the middle of the platform, not the shed's arched roof.
            SceneBuilder.Box("Outer canopy", new Vector3(centre, 4.2f, -10f), new Vector3(4.6f, 0.14f, 70f),
                "CreamWall", new Vector2(4f, 20f), root.transform);
            for (float z = -45f; z <= 25f; z += 10f)
            {
                SceneBuilder.Box("Outer canopy post", new Vector3(centre - 1.9f, 2.6f, z), new Vector3(0.18f, 4.2f, 0.18f),
                    "RailSteel", Vector2.one, root.transform);
                SceneBuilder.Box("Outer canopy post", new Vector3(centre + 1.9f, 2.6f, z), new Vector3(0.18f, 4.2f, 0.18f),
                    "RailSteel", Vector2.one, root.transform);
            }
            for (float z = -80f; z <= 60f; z += 35f)
            {
                SceneBuilder.Box("Outer lamp post", new Vector3(centre + 1.2f, 2.2f, z), new Vector3(0.1f, 4.4f, 0.1f),
                    "RailSteel", Vector2.one, root.transform);
                SceneBuilder.Box("Outer lamp head", new Vector3(centre + 1.2f, 4.45f, z), new Vector3(0.5f, 0.14f, 0.28f),
                    "LampGlow", Vector2.one, root.transform);
            }
            // Steps down to the concourse at the south end of each platform.
            var steps = SceneBuilder.Box("Outer platform steps", new Vector3(centre, 0.5f, -96f),
                new Vector3(2.4f, 0.2f, 8f), "Concrete", Vector2.one, root.transform);
            steps.transform.rotation = Quaternion.Euler(-7f, 0f, 0f);
        }

        // Footbridge over the whole group, with a stair down to each platform and one
        // back toward the trainshed.
        float bridgeY = 6.1f;
        float bridgeEnd = YardStartX + 2f * (SceneBuilder.IslandTrackSpacing + YardPairSpacing) - YardPairSpacing;
        SceneBuilder.Box("Outer footbridge deck", new Vector3((YardStartX + bridgeEnd) * 0.5f, bridgeY, -45f),
            new Vector3(bridgeEnd - YardStartX + 6f, 0.3f, 2.4f), "Concrete", new Vector2(8f, 1f), root.transform);
        for (int pier = 0; pier < 2; pier++)
        {
            float x = YardStartX + 3f + pier * (YardPairSpacing + SceneBuilder.IslandTrackSpacing);
            SceneBuilder.Box("Outer footbridge pier", new Vector3(x, bridgeY * 0.5f, -45f),
                new Vector3(0.55f, bridgeY, 0.55f), "Concrete", Vector2.one, root.transform);
        }
        for (int p = 0; p < 2; p++)
        {
            float centre = YardStartX + p * (SceneBuilder.IslandTrackSpacing + YardPairSpacing) + SceneBuilder.IslandTrackSpacing * 0.5f;
            var stair = SceneBuilder.Box("Footbridge stair", new Vector3(centre, 3.6f, -50f),
                new Vector3(1.5f, 0.22f, 7.5f), "Concrete", Vector2.one, root.transform);
            stair.transform.rotation = Quaternion.Euler(-33f, 0f, 0f);
        }
        var link = SceneBuilder.Box("Footbridge stair to shed", new Vector3(YardStartX - 1.5f, 3.6f, -45f),
            new Vector3(1.6f, 0.22f, 6f), "Concrete", Vector2.one, root.transform);
        link.transform.rotation = Quaternion.Euler(0f, 0f, 33f);

        SceneBuilder.Box("Outer yard boundary wall", new Vector3(bridgeEnd + 4.5f, 1.4f, 0f),
            new Vector3(0.4f, 2.8f, 200f), "CreamWall", new Vector2(1f, 20f), root.transform);
        Debug.Log("[SCENE] Ramses uncovered platforms: 2 islands, 4 roads, footbridge at z=-45");
    }

    static void YardTrack(Transform parent, float x)
    {
        var sleepers = new Mesher();
        for (float z = -100f; z <= 100f; z += 1.3f)
            sleepers.Box(new Vector3(x, 0.33f, z), 0f, new Vector3(2.6f, 0.18f, 0.26f), Vector2.one);
        sleepers.Commit("Outer sleepers", "Concrete", Vector2.one, parent);

        float halfRail = (Gauge + 0.08f) / 2f;
        var rails = new Mesher();
        rails.Box(new Vector3(x - halfRail, 0.51f, 0f), 0f, new Vector3(0.08f, 0.17f, 200f), new Vector2(1f, 60f));
        rails.Box(new Vector3(x + halfRail, 0.51f, 0f), 0f, new Vector3(0.08f, 0.17f, 200f), new Vector2(1f, 60f));
        rails.Commit("Outer rails", "RailSteel", new Vector2(1f, 60f), parent);

        SceneBuilder.Box("Outer buffer stop", new Vector3(x, 0.9f, 96f), new Vector3(3.2f, 1.1f, 1.4f), "Concrete",
            Vector2.one, parent);
        SceneBuilder.Box("Outer buffer beam", new Vector3(x, 1.5f, 96.6f), new Vector3(3.0f, 0.5f, 0.35f), "Hazard",
            new Vector2(4f, 1f), parent);
    }

    // --- landmarks taken from the satellite captures, south to north -------------------

    static bool OnWaterBridge(float s) => s > 4610f && s < 4900f;

    // The big yard immediately north of Ramses: parallel storage roads, a long curved-roof
    // workshop and wagons standing beside it.
    static void BuildRamsesYard(Transform parent)
    {
        var root = new GameObject("Ramses yard and workshop");
        root.transform.SetParent(parent, false);
        float s = 430f;
        var across = new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s)));
        var basePos = new Vector3(X(s), 0f + Y(s), Z(s)) + across * -46f;

        var hall = SceneBuilder.Box("Yard workshop", basePos + Vector3.up * 4.5f, new Vector3(20f, 9f, 92f),
            "CreamWall", new Vector2(8f, 3f), root.transform);
        hall.transform.rotation = Quaternion.Euler(0f, HeadingDeg(s), 0f);
        var vault = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        vault.name = "Yard workshop curved roof";
        vault.transform.SetParent(root.transform, false);
        vault.transform.position = basePos + Vector3.up * 9f;
        vault.transform.rotation = Quaternion.Euler(0f, HeadingDeg(s), 90f);
        vault.transform.localScale = new Vector3(10.2f, 46f, 10.2f);
        vault.GetComponent<Renderer>().sharedMaterial = MaterialLibrary.Get("RoofBlue", new Vector2(6f, 6f));
        Object.DestroyImmediate(vault.GetComponent<Collider>());

        var m = new Mesher();
        var wagons = new Mesher();
        for (int k = 0; k < 5; k++)
        {
            float off = -14f - k * 5.2f;
            var p = new Vector3(X(s), 0.16f + Y(s), Z(s)) + across * off;
            m.Box(p, HeadingDeg(s), new Vector3(4.2f, 0.32f, 320f), new Vector2(2f, 20f));
            for (int w = 0; w < 5; w++)
            {
                float along = s - 140f + w * 62f + k * 7f;
                var wp = new Vector3(X(along), 1.9f + Y(along), Z(along)) + across * off;
                wagons.Box(wp, HeadingDeg(along), new Vector3(3.0f, 3.2f, 13f), new Vector2(1f, 2f));
            }
        }
        m.Commit("Yard storage roads", "Ballast", new Vector2(2f, 20f), parent);
        wagons.Commit("Stored wagons", "BrickWall", new Vector2(2f, 2f), parent);
        Debug.Log("[SCENE] Ramses yard: workshop, 5 storage roads, stored wagons");
    }

    // Stacked track panels and materials beside the running lines.
    static void BuildMaterialStacks(Transform parent)
    {
        var m = new Mesher();
        int seed = 23;
        for (float s = 3450f; s < 4350f; s += 22f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                seed = seed * 1103515245 + 12345;
                if (Mathf.Abs(seed >> 9) % 3 == 0) continue;
                var across = new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s)));
                var p = new Vector3(X(s), 0f + Y(s), Z(s)) + across * (11.5f * side);
                for (int layer = 0; layer < 3; layer++)
                    m.Box(p + Vector3.up * (0.25f + layer * 0.3f), HeadingDeg(s) + 90f,
                        new Vector3(9f, 0.26f, 1.6f), new Vector2(1f, 4f));
            }
        }
        m.Commit("Track panel stacks", "RailSteel", new Vector2(1f, 8f), parent);
    }

    // The water crossing at Rod El Farag: the line goes over a waterway on a bridge, with a
    // road bridge alongside and the embankments falling away on both sides.
    static void BuildWaterCrossing(Transform parent)
    {
        var root = new GameObject("Rod El Farag water crossing");
        root.transform.SetParent(parent, false);
        float mid = 4755f;
        var rot = Quaternion.Euler(0f, HeadingDeg(mid) + 18f, 0f);
        var across = new Vector3(Mathf.Cos(Heading(mid)), 0f, -Mathf.Sin(Heading(mid)));

        var water = Surface("CanalWater", new Color(0.16f, 0.29f, 0.28f), 0.82f);
        var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
        strip.name = "Waterway";
        strip.transform.SetParent(root.transform, false);
        strip.transform.position = new Vector3(X(mid), -1.1f + Y(mid), Z(mid));
        strip.transform.rotation = rot;
        strip.transform.localScale = new Vector3(420f, 0.2f, 78f);
        strip.GetComponent<Renderer>().sharedMaterial = water;
        Object.DestroyImmediate(strip.GetComponent<Collider>());

        // Deck under the tracks, abutments at each end, parapets, and a pier either side.
        for (int side = -1; side <= 1; side += 2)
        {
            var abut = SceneBuilder.Box("Bridge abutment", new Vector3(X(mid + side * 145f), 1.6f, Z(mid + side * 145f)),
                new Vector3(15f, 3.2f, 6f), "Concrete", Vector2.one, root.transform);
            abut.transform.rotation = Quaternion.Euler(0f, HeadingDeg(mid), 0f);
        }
        for (float s = 4630f; s < 4890f; s += 20f)
        {
            var deck = SceneBuilder.Box("Bridge deck", new Vector3(X(s), 0.05f + Y(s), Z(s)), new Vector3(14f, 0.9f, 20.4f),
                "Concrete", new Vector2(4f, 2f), root.transform);
            deck.transform.rotation = Quaternion.Euler(0f, HeadingDeg(s), 0f);
            for (int side = -1; side <= 1; side += 2)
            {
                var par = SceneBuilder.Box("Bridge parapet", new Vector3(X(s), 1.1f + Y(s), Z(s)) + across * (6.6f * side),
                    new Vector3(0.4f, 1.3f, 20.4f), "PanelConcrete", Vector2.one, root.transform);
                par.transform.rotation = Quaternion.Euler(0f, HeadingDeg(s), 0f);
            }
        }
        for (int side = -1; side <= 1; side += 2)
        {
            var pier = SceneBuilder.Box("Bridge pier", new Vector3(X(mid), 0.4f + Y(mid), Z(mid)) + across * (18f * side),
                new Vector3(4f, 3.0f, 6f), "Concrete", Vector2.one, root.transform);
            pier.transform.rotation = rot;
        }

        // The road bridge alongside, parallel to the rail bridge.
        var road = SceneBuilder.Box("Road bridge deck", new Vector3(X(mid), 2.2f + Y(mid), Z(mid)) + across * -34f,
            new Vector3(15f, 0.8f, 96f), "Concrete", new Vector2(4f, 4f), root.transform);
        road.transform.rotation = rot;
        for (int side = -1; side <= 1; side += 2)
        {
            var par = SceneBuilder.Box("Road bridge parapet", new Vector3(X(mid), 3.0f + Y(mid), Z(mid)) + across * (-34f + 7.6f * side),
                new Vector3(0.4f, 1.2f, 96f), "PanelConcrete", Vector2.one, root.transform);
            par.transform.rotation = rot;
        }
        Debug.Log("[SCENE] Rod El Farag water crossing: rail bridge, road bridge, waterway");
    }

    static void BuildMosque(Transform parent)
    {
        var root = new GameObject("Mosque");
        root.transform.SetParent(parent, false);
        float s = 5850f;
        var across = new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s)));
        var p = new Vector3(X(s), 0f + Y(s), Z(s)) + across * -24f;
        SceneBuilder.Box("Mosque hall", p + Vector3.up * 4f, new Vector3(14f, 8f, 18f), "CreamWall", new Vector2(4f, 2f), root.transform);
        var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dome.name = "Mosque dome";
        dome.transform.SetParent(root.transform, false);
        dome.transform.position = p + Vector3.up * 9.4f;
        dome.transform.localScale = new Vector3(11f, 7f, 11f);
        dome.GetComponent<Renderer>().sharedMaterial = MaterialLibrary.Get("CreamWall", new Vector2(4f, 2f));
        Object.DestroyImmediate(dome.GetComponent<Collider>());
        SceneBuilder.Box("Minaret", p + Vector3.up * 11f + across * 9f, new Vector3(2.4f, 22f, 2.4f), "CreamWall",
            Vector2.one, root.transform);
        var cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        cap.name = "Minaret cap";
        cap.transform.SetParent(root.transform, false);
        cap.transform.position = p + Vector3.up * 22.6f + across * 9f;
        cap.transform.localScale = new Vector3(2.8f, 3.4f, 2.8f);
        cap.GetComponent<Renderer>().sharedMaterial = MaterialLibrary.Get("CreamWall", new Vector2(4f, 2f));
        Object.DestroyImmediate(cap.GetComponent<Collider>());
    }

    // A tree belt along the boundary wall, as the satellite captures show.
    // Trees are built here as meshes rather than imported: a trunk and branches carrying the
    // photographed bark, and a canopy of a few thousand small opaque leaf quads spread through
    // a shell. Many small quads read as a mass. A few large ones read as cards hanging in air,
    // which is what the imported model did.
    static Mesh BuildTreeMesh(int seed, float height, float crownRadius, int quads)
    {
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var bark = new List<int>();
        var leaf = new List<int>();
        var rnd = new System.Random(seed);

        const int seg = 8;
        float trunkTop = height * 0.50f;
        for (int i = 0; i < seg; i++)
        {
            float a0 = Mathf.PI * 2f * i / seg, a1 = Mathf.PI * 2f * (i + 1) / seg;
            const float r0 = 0.20f, r1 = 0.12f;
            int s0 = verts.Count;
            verts.Add(new Vector3(Mathf.Cos(a0) * r0, 0f, Mathf.Sin(a0) * r0));
            verts.Add(new Vector3(Mathf.Cos(a1) * r0, 0f, Mathf.Sin(a1) * r0));
            verts.Add(new Vector3(Mathf.Cos(a1) * r1, trunkTop, Mathf.Sin(a1) * r1));
            verts.Add(new Vector3(Mathf.Cos(a0) * r1, trunkTop, Mathf.Sin(a0) * r1));
            uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(1f, 1f)); uvs.Add(new Vector2(0f, 1f));
            bark.Add(s0); bark.Add(s0 + 1); bark.Add(s0 + 2);
            bark.Add(s0); bark.Add(s0 + 2); bark.Add(s0 + 3);
        }

        for (int b = 0; b < 4; b++)
        {
            float a = Mathf.PI * 2f * b / 4f + (float)rnd.NextDouble() * 0.5f;
            var dir = new Vector3(Mathf.Cos(a), 0.55f, Mathf.Sin(a)).normalized;
            var start = new Vector3(0f, trunkTop - 0.3f, 0f);
            var side = Vector3.Cross(dir, Vector3.up).normalized * 0.09f;
            var end = start + dir * (crownRadius * 0.85f);
            int s0 = verts.Count;
            verts.Add(start - side); verts.Add(start + side);
            verts.Add(end + side * 0.5f); verts.Add(end - side * 0.5f);
            uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(1f, 1f)); uvs.Add(new Vector2(0f, 1f));
            bark.Add(s0); bark.Add(s0 + 1); bark.Add(s0 + 2);
            bark.Add(s0); bark.Add(s0 + 2); bark.Add(s0 + 3);
        }

        var centre = new Vector3(0f, height * 0.70f, 0f);
        int leafStart = verts.Count;
        for (int q = 0; q < quads; q++)
        {
            float u = (float)rnd.NextDouble() * Mathf.PI * 2f;
            float v = Mathf.Acos((float)rnd.NextDouble() * 2f - 1f);
            float rr = 0.62f + 0.38f * Mathf.Sqrt((float)rnd.NextDouble());
            // a few low-frequency lobes, so a crown is a lumpy mass rather than a ball
            rr *= 1f + 0.16f * Mathf.Sin(3f * u + seed * 0.7f) * Mathf.Sin(2f * v);
            var p = centre + new Vector3(
                crownRadius * rr * Mathf.Sin(v) * Mathf.Cos(u),
                crownRadius * 0.80f * rr * Mathf.Cos(v),
                crownRadius * rr * Mathf.Sin(v) * Mathf.Sin(u));

            float size = 0.035f + 0.030f * (float)rnd.NextDouble();
            var n = new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f,
                (float)rnd.NextDouble() - 0.5f).normalized;
            var t1 = Vector3.Cross(n, Vector3.up);
            if (t1.sqrMagnitude < 0.01f) t1 = Vector3.right;
            t1.Normalize();
            var t2 = Vector3.Cross(n, t1);

            float ux = Mathf.Floor((float)rnd.NextDouble() * 4f) * 0.25f;
            float uy = Mathf.Floor((float)rnd.NextDouble() * 4f) * 0.25f;
            int s0 = verts.Count;
            verts.Add(p - t1 * size - t2 * size);
            verts.Add(p + t1 * size - t2 * size);
            verts.Add(p + t1 * size + t2 * size);
            verts.Add(p - t1 * size + t2 * size);
            uvs.Add(new Vector2(ux, uy)); uvs.Add(new Vector2(ux + 0.25f, uy));
            uvs.Add(new Vector2(ux + 0.25f, uy + 0.25f)); uvs.Add(new Vector2(ux, uy + 0.25f));
            leaf.Add(s0); leaf.Add(s0 + 1); leaf.Add(s0 + 2);
            leaf.Add(s0); leaf.Add(s0 + 2); leaf.Add(s0 + 3);
            leaf.Add(s0); leaf.Add(s0 + 2); leaf.Add(s0 + 1);
            leaf.Add(s0); leaf.Add(s0 + 3); leaf.Add(s0 + 2);
        }

        var mesh = new Mesh();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(bark, 0);
        mesh.SetTriangles(leaf, 1);
        mesh.RecalculateNormals();
        // Canopy cards are lit as one rounded mass: each leaf vertex takes the direction from
        // the crown centre, so the crown shades like a sphere instead of each card being
        // half-lit and half-black depending on which way it happened to be turned.
        var normals = mesh.normals;
        for (int i = leafStart; i < verts.Count; i++)
        {
            var dir = verts[i] - centre;
            normals[i] = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.up;
        }
        mesh.normals = normals;
        mesh.RecalculateBounds();
        return mesh;
    }

    static void BuildTreeBelt(Transform parent)
    {
        var leafTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/tex/leaves.png");
        var barkTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/tex/bark.png");
        if (leafTex == null || barkTex == null)
        {
            Debug.Log("[SCENE] tree textures missing at Assets/Models/tex");
            return;
        }
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var barkMat = new Material(lit);
        barkMat.SetTexture("_BaseMap", barkTex);
        barkMat.SetTexture("_MainTex", barkTex);
        barkMat.SetFloat("_Smoothness", 0.12f);
        barkMat.enableInstancing = true;

        var leafMats = new Material[3];
        var tints = new[] { new Color(0.80f, 0.88f, 0.48f), new Color(0.62f, 0.74f, 0.40f), new Color(0.92f, 0.94f, 0.55f) };
        for (int i = 0; i < 3; i++)
        {
            var m = new Material(lit);
            m.SetTexture("_BaseMap", leafTex);
            m.SetTexture("_MainTex", leafTex);
            m.color = tints[i];
            m.SetFloat("_Smoothness", 0.10f);
            m.enableInstancing = true;
            leafMats[i] = m;
        }

        var variants = new Mesh[3];
        for (int i = 0; i < 3; i++)
            variants[i] = BuildTreeMesh(91 + i * 17, 8.5f + i * 0.9f, 2.5f + i * 0.25f, 9000);
        Debug.Log("[SCENE] tree meshes: " + variants[0].vertexCount + " verts each, 9000 leaf quads");

        var root = new GameObject("Tree belt");
        root.transform.SetParent(parent, false);
        int placed = 0;
        int seed = 31;
        for (float s = LoopStart + 6f; s < LoopEnd; s += 13f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                seed = seed * 1103515245 + 12345;
                if (Mathf.Abs(seed >> 7) % 5 == 0) continue;
                float along = s + (Mathf.Abs(seed >> 9) % 100) * 0.08f;
                var across = new Vector3(Mathf.Cos(Heading(along)), 0f, -Mathf.Sin(Heading(along)));
                float treeOff = 11.5f + (Mathf.Abs(seed >> 11) % 100) * 0.055f;
                var basePos = new Vector3(X(along), Y(along), Z(along)) + across * (treeOff * side);
                int clump = 2 + Mathf.Abs(seed >> 13) % 3;
                for (int k = 0; k < clump; k++)
                {
                    seed = seed * 1103515245 + 12345;
                    float jitterAlong = k == 0 ? 0f : (Mathf.Abs(seed >> 3) % 100) * 0.06f - 3f;
                    float jitterAcross = k == 0 ? 0f : (Mathf.Abs(seed >> 7) % 100) * 0.05f - 2.5f;
                    var spot = basePos + across * jitterAcross + Vector3.forward * jitterAlong;

                    int v = Mathf.Abs(seed >> 15) % 3;
                    var go = new GameObject("Tree");
                    go.transform.SetParent(root.transform, false);
                    go.transform.position = spot;
                    float scale = 0.50f + (Mathf.Abs(seed >> 5) % 90) * 0.011f;
                    go.transform.localScale = new Vector3(scale, scale * (0.70f + (Mathf.Abs(seed >> 11) % 50) * 0.010f), scale * (0.85f + (Mathf.Abs(seed >> 19) % 30) * 0.010f));
                    go.transform.rotation = Quaternion.Euler(0f, Mathf.Abs(seed >> 17) % 360, 0f);
                    go.AddComponent<MeshFilter>().sharedMesh = variants[v];
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterials = new Material[] { barkMat, leafMats[v] };
                    placed++;
                }
            }
        }
        Debug.Log("[SCENE] real trees placed: " + placed);
    }

    // The street that runs alongside the corridor in the gap behind the boundary wall.
    static void BuildSideRoads(Transform parent)
    {
        var root = new GameObject("Lineside streets");
        root.transform.SetParent(parent, false);
        for (int side = -1; side <= 1; side += 2)
        {
            var road = new Mesher();
            var kerb = new Mesher();
            for (float s = LoopStart; s < LoopEnd; s += 10f)
            {
                float mid = s + 5f;
                var across = new Vector3(Mathf.Cos(Heading(mid)), 0f, -Mathf.Sin(Heading(mid)));
                var p = new Vector3(X(mid), 0.02f + Y(mid), Z(mid)) + across * (18f * side);
                road.Box(p, HeadingDeg(mid), new Vector3(7.4f, 0.1f, 10.4f), new Vector2(2f, 2f));
                kerb.Box(p + across * (3.9f), HeadingDeg(mid), new Vector3(0.4f, 0.22f, 10.4f), Vector2.one);
                kerb.Box(p - across * (3.9f), HeadingDeg(mid), new Vector3(0.4f, 0.22f, 10.4f), Vector2.one);
            }
            road.Commit("Side road " + (side < 0 ? "west" : "east"), "Asphalt", new Vector2(2f, 2f), root.transform);
            kerb.Commit("Kerb " + (side < 0 ? "west" : "east"), "PanelConcrete", Vector2.one, root.transform);
        }

        // Parked cars and street lights.
        var silver = new Mesher();
        var red = new Mesher();
        var cream = new Mesher();
        var lights = new Mesher();
        var heads = new Mesher();
        int seed = 71;
        for (float s = 30f; s < Length; s += 17f)
        {
            seed = seed * 1103515245 + 12345;
            if (Mathf.Abs(seed >> 9) % 3 == 0) continue;
            int side = Mathf.Abs(seed >> 4) % 2 == 0 ? -1 : 1;
            var across = new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s)));
            var p = new Vector3(X(s), 0.6f + Y(s), Z(s)) + across * ((16.4f + (Mathf.Abs(seed >> 12) % 100) * 0.02f) * side);
            int tone = Mathf.Abs(seed >> 6) % 3;
            var car = tone == 0 ? silver : (tone == 1 ? red : cream);
            car.Box(p, HeadingDeg(s) + 90f, new Vector3(1.8f, 1.2f, 4.3f), Vector2.one);
            car.Box(p + Vector3.up * 0.75f, HeadingDeg(s) + 90f, new Vector3(1.65f, 0.7f, 2.4f), Vector2.one);
            if (Mathf.Abs(seed >> 8) % 2 == 0)
            {
                var lp = new Vector3(X(s), 0f + Y(s), Z(s)) + across * (22.5f * side);
                lights.Box(lp + Vector3.up * 3.4f, 0f, new Vector3(0.16f, 6.8f, 0.16f), Vector2.one);
                heads.Box(lp + Vector3.up * 6.9f, 0f, new Vector3(0.7f, 0.18f, 0.34f), Vector2.one);
            }
        }
        silver.Commit("Parked cars silver", "TrainSilver", Vector2.one, root.transform);
        red.Commit("Parked cars red", "TrainRed", Vector2.one, root.transform);
        cream.Commit("Parked cars cream", "CreamWall", Vector2.one, root.transform);
        lights.Commit("Street light columns", "PostGrey", Vector2.one, root.transform);
        heads.Commit("Street light heads", "LampGlow", Vector2.one, root.transform);
    }

    // The diesel depot that belongs with the big yard: maintenance shed, dead traction and
    // coaching stock outside, fuel and sanding points, workshop clutter, a turntable.
    static void BuildDieselDepot(Transform parent)
    {
        var root = new GameObject("Diesel depot");
        root.transform.SetParent(parent, false);
        float s = 560f;
        var across = new Vector3(Mathf.Cos(Heading(s)), 0f, -Mathf.Sin(Heading(s)));
        var centre = new Vector3(X(s), 0f + Y(s), Z(s)) + across * -78f;
        var rot = Quaternion.Euler(0f, HeadingDeg(s), 0f);

        var shed = SceneBuilder.Box("Maintenance shed", centre + Vector3.up * 5.5f, new Vector3(24f, 11f, 104f),
            "CreamWall", new Vector2(10f, 3f), root.transform);
        shed.transform.rotation = rot;
        for (int wall = -1; wall <= 1; wall += 2)
        {
            var side = SceneBuilder.Box("Shed side wall", centre + Vector3.up * 5.5f + across * (12f * wall),
                new Vector3(0.6f, 11f, 104f), "CreamWall", new Vector2(10f, 3f), root.transform);
            side.transform.rotation = rot;
        }
        var roof = SceneBuilder.Box("Shed roof", centre + Vector3.up * 11.2f, new Vector3(26f, 0.5f, 106f),
            "RoofBlue", new Vector2(8f, 8f), root.transform);
        roof.transform.rotation = rot;

        // Inspection pits inside the shed, read as dark strips in the floor.
        var pits = new Mesher();
        for (int k = 0; k < 3; k++)
            pits.Box(centre + Vector3.up * 0.06f + across * (k * 6f - 6f), HeadingDeg(s), new Vector3(1.4f, 0.08f, 80f), Vector2.one);
        pits.Commit("Inspection pits", "DarkGlass", Vector2.one, root.transform);

        // Dead traction and coaching stock standing outside the shed.
        var deadRed = new Mesher();
        var deadSilver = new Mesher();
        for (int k = 0; k < 3; k++)
        {
            var p = new Vector3(X(s + 70f + k * 26f), 2.1f, Z(s + 70f + k * 26f)) + across * -78f;
            deadRed.Box(p, HeadingDeg(s), new Vector3(3.1f, 3.6f, 18f), new Vector2(2f, 4f));
        }
        for (int k = 0; k < 2; k++)
        {
            var p = new Vector3(X(s - 40f - k * 30f), 2.2f, Z(s - 40f - k * 30f)) + across * -78f;
            deadSilver.Box(p, HeadingDeg(s), new Vector3(3.0f, 3.4f, 24f), new Vector2(2f, 5f));
        }
        deadRed.Commit("Dead locomotives", "TrainRed", new Vector2(2f, 4f), root.transform);
        deadSilver.Commit("Dead coaches", "TrainSilver", new Vector2(2f, 4f), root.transform);

        // Fuel and sanding points, and clutter.
        for (int k = 0; k < 2; k++)
        {
            var p = centre + across * (22f) + Vector3.up * 2.6f + new Vector3(0f, 0f, k * 12f);
            SceneBuilder.Box("Fuel tank", p, new Vector3(3.2f, 5.2f, 3.2f), "CreamWall", Vector2.one, root.transform);
            SceneBuilder.Box("Fuel point canopy", p + Vector3.up * 3.4f, new Vector3(6f, 0.3f, 8f), "RoofBlue",
                Vector2.one, root.transform);
        }
        var clutter = new Mesher();
        int seed = 97;
        for (int k = 0; k < 40; k++)
        {
            seed = seed * 1103515245 + 12345;
            float along = s - 120f + (Mathf.Abs(seed >> 9) % 100) * 2.4f;
            float off = -40f - (Mathf.Abs(seed >> 5) % 100) * 0.35f;
            var p = new Vector3(X(along), 0.4f + Y(along), Z(along)) + across * off;
            clutter.Box(p, HeadingDeg(along) + Mathf.Abs(seed) % 90,
                new Vector3(1.2f + Mathf.Abs(seed >> 3) % 3, 0.8f + Mathf.Abs(seed >> 7) % 2, 1.6f), Vector2.one);
        }
        clutter.Commit("Workshop clutter", "Timber", Vector2.one, root.transform);

        // Turntable pit and bridge.
        var pit = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pit.name = "Turntable pit";
        pit.transform.SetParent(root.transform, false);
        pit.transform.position = centre + across * 34f + Vector3.up * 0.05f;
        pit.transform.localScale = new Vector3(30f, 0.12f, 30f);
        pit.GetComponent<Renderer>().sharedMaterial = MaterialLibrary.Get("Concrete", Vector2.one);
        Object.DestroyImmediate(pit.GetComponent<Collider>());
        var bridge = SceneBuilder.Box("Turntable bridge", centre + across * 34f + Vector3.up * 0.5f,
            new Vector3(3.2f, 0.6f, 26f), "RailSteel", Vector2.one, root.transform);
        bridge.transform.rotation = rot;
        Debug.Log("[SCENE] diesel depot: shed with pits, dead traction, fuel points, turntable");
    }

    // The throat: the station roads fan out of Ramses and merge into the two running lines,
    // which is what makes the corridor read as a railway rather than as parallel tracks.
    static void BuildYardFan(Transform parent)
    {
        var root = new GameObject("Ramses throat fan");
        root.transform.SetParent(parent, false);
        SceneBuilder.Box("Fan ballast", new Vector3(0f, 0.14f, 210f), new Vector3(66f, 0.28f, 232f),
            "Ballast", new Vector2(8f, 8f), root.transform);

        var rails = new Mesher();
        var sleepers = new Mesher();
        const float merge = 230f;
        int[] roads = { 0, 1, 5, 6 };
        foreach (int road in roads)
        {
            int side = road < 3 ? -1 : 1;
            float startX = SceneBuilder.TrackX(road);
            float targetX = PointOnLine(merge, side, 0f).x;
            for (float z = 100f; z < 100f + merge; z += 1.3f)
            {
                float t = Mathf.Clamp01((z - 100f) / merge);
                float tt = t * t * (3f - 2f * t);
                float x = Mathf.Lerp(startX, targetX, tt);
                float dx = (Mathf.Lerp(startX, targetX, ((t + 0.01f) * (t + 0.01f) * (3f - 2f * (t + 0.01f))) ) - x) / (merge * 0.01f);
                float yaw = Mathf.Atan2(dx, 1f) * Mathf.Rad2Deg;
                sleepers.Box(new Vector3(x, 0.33f, z), yaw, new Vector3(2.6f, 0.18f, 0.26f), Vector2.one);
                if (Mathf.Abs(z % 4f) < 0.65f)
                {
                    var right = new Vector3(Mathf.Cos(yaw * Mathf.Deg2Rad), 0f, -Mathf.Sin(yaw * Mathf.Deg2Rad));
                    rails.Box(new Vector3(x, 0.51f, z) - right * 0.7175f, yaw, new Vector3(0.08f, 0.17f, 4.2f), new Vector2(1f, 4f));
                    rails.Box(new Vector3(x, 0.51f, z) + right * 0.7175f, yaw, new Vector3(0.08f, 0.17f, 4.2f), new Vector2(1f, 4f));
                }
            }
        }
        rails.Commit("Fan rails", "RailSteel", new Vector2(1f, 60f), root.transform);
        sleepers.Commit("Fan sleepers", "Concrete", Vector2.one, root.transform);
        Debug.Log("[SCENE] yard fan: 7 roads merging into the two running lines over 230 m");
    }

    // Bakes a ride path along the line onto the camera so the build can be watched while it moves.
    public static void BakeRide(GameObject cameraGo)
    {
        if (cameraGo == null)
        {
            Debug.LogWarning("[SCENE] no camera to bake the ride onto");
            return;
        }
        var ride = cameraGo.AddComponent<CabRide>();
        var points = new List<Vector3>();
        for (float s = -80f; s < Length; s += 8f) points.Add(PointOnLine(s, 1, 0f));
        ride.waypoints = points.ToArray();
        ride.metresPerSecond = 16f;
        ride.height = 3.4f;
        Debug.Log("[SCENE] cab ride baked with " + points.Count + " waypoints along the line");
    }

    // Central Cairo around the station: mid-rise blocks tight to the forecourt and along the
    // approach, shops at street level, tanks and aerials on the roofs. The forecourt and the
    // throat themselves stay open.
    static void BuildStationCity(Transform parent)
    {
        var root = new GameObject("Ramses city blocks");
        root.transform.SetParent(parent, false);
        var walls = new Mesher();
        var pale = new Mesher();
        var dark = new Mesher();
        var glass = new Mesher();
        var tanks = new Mesher();
        var shutters = new Mesher();
        int seed = 131;
        for (int row = 0; row < 5; row++)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (50f + row * 27f);
                if (side < 0 && row < 3) continue;
                for (float z = -280f; z <= 60f; z += 32f)
                {
                    seed = seed * 1103515245 + 12345;
                    if (Mathf.Abs(seed >> 9) % 5 == 0) continue;
                    float w = 18f + Mathf.Abs(seed >> 3) % 12;
                    float d = 16f + Mathf.Abs(seed >> 5) % 12;
                    float h = 11f + Mathf.Abs(seed >> 12) % 15;
                    float zz = z + (Mathf.Abs(seed >> 16) % 100) * 0.06f;
                    var p = new Vector3(x, h * 0.5f, zz);
                    int tone = Mathf.Abs(seed >> 11) % 3;
                    var mesh = tone == 0 ? walls : (tone == 1 ? pale : dark);
                    mesh.Box(p, 0f, new Vector3(w, h, d), new Vector2(4f, 5f));
                    for (int floor = 0; floor < 6; floor++)
                    {
                        float y = 2.6f + floor * 2.9f;
                        if (y > h - 1.8f) break;
                        int bays = 3 + Mathf.Abs(seed >> (floor + 2)) % 3;
                        for (int bay = 0; bay < bays; bay++)
                        {
                            float fx = (bay + 0.5f) / bays - 0.5f;
                            glass.Box(p + new Vector3(fx * w * 0.86f, y - h * 0.5f, -(d * 0.5f + 0.06f)), 0f,
                                new Vector3(0.95f, 1.35f, 0.09f), Vector2.one);
                            glass.Box(p + new Vector3(fx * w * 0.86f, y - h * 0.5f, d * 0.5f + 0.06f), 0f,
                                new Vector3(0.95f, 1.35f, 0.09f), Vector2.one);
                        }
                    }
                    shutters.Box(p + new Vector3(0f, -(h * 0.5f - 1.7f), -(d * 0.5f + 0.08f)), 0f,
                        new Vector3(w * 0.8f, 3.4f, 0.1f), Vector2.one);
                    tanks.Box(p + Vector3.up * (h * 0.5f + 0.7f) + new Vector3(w * 0.2f, 0f, d * 0.18f), 0f,
                        new Vector3(1.6f, 1.3f, 1.6f), Vector2.one);
                    tanks.Box(p + Vector3.up * (h * 0.5f + 2.4f) + new Vector3(-w * 0.22f, 0f, -d * 0.1f), 0f,
                        new Vector3(0.16f, 3.4f, 0.16f), Vector2.one);
                }
            }
        }
        for (float x = -150f; x <= 150f; x += 30f)
        {
            for (int row = 0; row < 3; row++)
            {
                seed = seed * 1103515245 + 12345;
                float z = -140f - row * 34f;
                float w = 20f + Mathf.Abs(seed >> 3) % 12;
                float d = 18f + Mathf.Abs(seed >> 5) % 10;
                float h = 12f + Mathf.Abs(seed >> 12) % 14;
                walls.Box(new Vector3(x, h * 0.5f, z), 0f, new Vector3(w, h, d), new Vector2(4f, 5f));
                tanks.Box(new Vector3(x, h + 0.7f, z), 0f, new Vector3(1.5f, 1.2f, 1.5f), Vector2.one);
            }
        }
        walls.Commit("City blocks", "BrickWall", new Vector2(4f, 5f), parent);
        pale.Commit("City blocks pale", "BrickPale", new Vector2(4f, 5f), parent);
        dark.Commit("City blocks dark", "BrickDark", new Vector2(4f, 5f), parent);
        glass.Commit("City windows", "DarkGlass", Vector2.one, parent);
        tanks.Commit("City roof clutter", "Concrete", Vector2.one, parent);
        shutters.Commit("City shopfronts", "RailSteel", Vector2.one, parent);
        Debug.Log("[SCENE] city blocks around the station: five rows each side plus the mass behind");
    }

    // The open plaza on the west side of Ramses, with bus ranks and a car park along its edges,
    // and Ramses Square with its roundabout to the south-west.
    static void BuildStationPlaza(Transform parent)
    {
        var root = new GameObject("Ramses plaza and square");
        root.transform.SetParent(parent, false);
        var asphalt = MaterialLibrary.Get("Asphalt", new Vector2(6f, 6f));
        var paving = MaterialLibrary.Get("PlatformPaver", new Vector2(8f, 8f));

        var plaza = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plaza.name = "Station plaza";
        plaza.transform.SetParent(root.transform, false);
        plaza.transform.position = new Vector3(-96f, 0.03f, 20f);
        plaza.transform.localScale = new Vector3(96f, 0.08f, 190f);
        plaza.GetComponent<Renderer>().sharedMaterial = paving;
        Object.DestroyImmediate(plaza.GetComponent<Collider>());

        // Bus ranks along the outer edge of the plaza, nose to tail.
        var buses = new Mesher();
        for (int k = 0; k < 14; k++)
        {
            float z = -60f + k * 9.5f;
            buses.Box(new Vector3(-136f, 1.5f, z), 0f, new Vector3(2.6f, 3.0f, 11f), Vector2.one);
        }
        buses.Commit("Buses on the plaza", "CreamWall", Vector2.one, root.transform);

        // Car park rows in the middle of the plaza.
        var cars = new Mesher();
        for (int row = 0; row < 3; row++)
        {
            for (int k = 0; k < 12; k++)
            {
                float z = -30f + k * 5.6f;
                cars.Box(new Vector3(-108f + row * 9f, 0.6f, z), 90f, new Vector3(1.8f, 1.2f, 4.3f), Vector2.one);
            }
        }
        cars.Commit("Cars in the plaza", "TrainSilver", Vector2.one, root.transform);

        // The square and its roundabout, south-west of the station.
        var square = GameObject.CreatePrimitive(PrimitiveType.Cube);
        square.name = "Ramses square";
        square.transform.SetParent(root.transform, false);
        square.transform.position = new Vector3(-120f, 0.03f, -190f);
        square.transform.localScale = new Vector3(150f, 0.08f, 120f);
        square.GetComponent<Renderer>().sharedMaterial = asphalt;
        Object.DestroyImmediate(square.GetComponent<Collider>());

        var island = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        island.name = "Roundabout island";
        island.transform.SetParent(root.transform, false);
        island.transform.position = new Vector3(-120f, 0.35f, -200f);
        island.transform.localScale = new Vector3(26f, 0.35f, 26f);
        island.GetComponent<Renderer>().sharedMaterial = MaterialLibrary.Get("TreeLeaf", new Vector2(2f, 2f));
        Object.DestroyImmediate(island.GetComponent<Collider>());

        var traffic = new Mesher();
        int seed = 211;
        for (int k = 0; k < 40; k++)
        {
            seed = seed * 1103515245 + 12345;
            float angle = (Mathf.Abs(seed >> 9) % 1000) / 1000f * Mathf.PI * 2f;
            float radius = 20f + Mathf.Abs(seed >> 5) % 30;
            var p = new Vector3(-120f + Mathf.Cos(angle) * radius, 0.6f, -200f + Mathf.Sin(angle) * radius * 0.7f);
            traffic.Box(p, angle * Mathf.Rad2Deg + 90f, new Vector3(1.8f, 1.2f, 4.3f), Vector2.one);
        }
        traffic.Commit("Traffic on the square", "BrickWall", Vector2.one, root.transform);
        Debug.Log("[SCENE] plaza with bus ranks and car park, Ramses square with its roundabout");
    }

    static Material Lens(string name, Color colour) => Surface("Signal" + name, colour, 0.6f, true);

    static Material Surface(string name, Color colour, float smoothness, bool emissive = false)
    {
        string path = "Assets/Materials/Line" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", colour);
        mat.color = colour;
        mat.SetFloat("_Smoothness", smoothness);
        if (emissive)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", colour * 3f);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
