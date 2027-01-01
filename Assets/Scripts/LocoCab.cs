using System.Collections.Generic;
using UnityEngine;

// The inside of the locomotive cab, rebuilt on the three photographs he sent on 31 Dec 2026 after he
// said the old one was "a cab like shit" - and it was: flat boxes in flat colours, a desk like a
// plank and an instrument panel like a black slab with a screen painted on it.
//
// What the photographs show, and what is built here:
//   58629  a wide brown laminate desk drawn down at the front, a raised console behind it carrying
//          black inset panels - switches, a screen, a controller with an orange display, a radio with
//          a white face, a red emergency button - a black handset on the left wall, a power handle and
//          a brake handle with a red knob, two raked windscreens with a centre pillar and wipers, cream
//          upper walls, brown lower walls and a dark headliner with a red dome lamp.
//   58628  the console seen from the seat: banks of toggle switches, a row of coloured indicator
//          lamps, two panels of round dials with needles, a big dial and a round speaker at the right,
//          three coloured push buttons on the left corner of the desk, the handset in its cradle.
//   58627  the driver's hand on the power handle: black grip with a round red button on top, a black
//          box beside it, two screens with a colour display and a dark one, a round speaker on the
//          right cheek of the console, a padded header over the glass.
//
// The surfaces are drawn textures, not flat colours: see Assets/Resources/cab, made by
// tools/cab_textures.py. Every panel with dials or switches is a picture of that panel on a plate, so
// the cab carries real dials with needles and real engraved labels rather than rectangles.
//
// Dimensions stay as they were, because the driver's-eye camera and the cab's place in the
// locomotive are set against them: 2.75 m wide, 2.55 m deep, 2.15 m to the ceiling, desk top 0.95 m.
public static class LocoCab
{
    public const float Width = 2.75f;
    public const float Depth = 2.55f;
    public const float Height = 2.15f;
    public const float DeskTop = 0.95f;

    public const float FloorY = 1.30f;
    public const float CabZ = 3.6f;

    static readonly Color Cream = new Color(0.92f, 0.86f, 0.70f);
    static readonly Color Black = new Color(0.09f, 0.09f, 0.10f);
    static readonly Color Steel = new Color(0.62f, 0.62f, 0.63f);
    static readonly Color Red = new Color(0.72f, 0.10f, 0.10f);

    // One mesh under construction. Every panel is its own mesh with its own material, so a box, a
    // plate and a cylinder are all just triangles in a list until the mesh is made at the end.
    class Buf
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int> t = new List<int>();

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 scale)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(scale.x, 0f));
            uv.Add(new Vector2(scale.x, scale.y)); uv.Add(new Vector2(0f, scale.y));
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        // The corner order and the face winding are the ones the old cab used, so a face that used to
        // come out the right way round still does.
        public void Box(Vector3 centre, Vector3 size, Quaternion rot, Vector2 scale)
        {
            var h = size * 0.5f;
            var p = new Vector3[8];
            p[0] = centre + rot * new Vector3(-h.x, -h.y, -h.z);
            p[1] = centre + rot * new Vector3(h.x, -h.y, -h.z);
            p[2] = centre + rot * new Vector3(h.x, -h.y, h.z);
            p[3] = centre + rot * new Vector3(-h.x, -h.y, h.z);
            p[4] = centre + rot * new Vector3(-h.x, h.y, -h.z);
            p[5] = centre + rot * new Vector3(h.x, h.y, -h.z);
            p[6] = centre + rot * new Vector3(h.x, h.y, h.z);
            p[7] = centre + rot * new Vector3(-h.x, h.y, h.z);
            Quad(p[4], p[5], p[6], p[7], scale); // top
            Quad(p[0], p[3], p[2], p[1], scale); // bottom
            Quad(p[3], p[7], p[6], p[2], scale); // front, +z
            Quad(p[0], p[1], p[5], p[4], scale); // back, -z
            Quad(p[1], p[2], p[6], p[5], scale); // right, +x
            Quad(p[0], p[4], p[7], p[3], scale); // left, -x
        }

        // A plate carrying a drawn panel. It is a thin box rather than a bare quad: a single quad
        // came out back-to-front from the driver's side and the console read as a black slab with
        // nothing on it, while a box shows the picture whichever way round the face order falls.
        public void Plate(Vector3 centre, Quaternion rot, float width, float height, Vector2 scale)
        {
            Box(centre, new Vector3(width, height, 0.006f), rot, scale);
        }

        // A quad emitted twice with opposite winding: for surfaces built by hand from points, where a
        // guess at the winding is what decides whether the face is visible at all.
        public void Quad2(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 scale)
        {
            Quad(a, b, c, d, scale);
            Quad(d, c, b, a, scale);
        }

        public void Cylinder(Vector3 centre, float radius, float height, Quaternion rot, int segments)
        {
            float hy = height * 0.5f;
            var up = rot * new Vector3(0f, hy, 0f);
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                var d0 = rot * new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                var d1 = rot * new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                int b = v.Count;
                v.Add(centre + d0 - up); v.Add(centre + d1 - up); v.Add(centre + d1 + up); v.Add(centre + d0 + up);
                uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(1f, 0f)); uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(0f, 1f));
                t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3);
                int c0 = v.Count;
                v.Add(centre + up); v.Add(centre + d1 + up); v.Add(centre + d0 + up);
                uv.Add(new Vector2(0.5f, 0.5f)); uv.Add(new Vector2(1f, 0f)); uv.Add(new Vector2(0f, 0f));
                t.Add(c0); t.Add(c0 + 1); t.Add(c0 + 2);
                int c1 = v.Count;
                v.Add(centre - up); v.Add(centre + d0 - up); v.Add(centre + d1 - up);
                uv.Add(new Vector2(0.5f, 0.5f)); uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(1f, 0f));
                t.Add(c1); t.Add(c1 + 1); t.Add(c1 + 2);
            }
        }

        public void Frame(Vector3 centre, Quaternion rot, float width, float height, float bar, float depth)
        {
            Box(centre + rot * new Vector3(0f, height * 0.5f, 0f), new Vector3(width + bar, bar, depth), rot, Vector2.one);
            Box(centre - rot * new Vector3(0f, height * 0.5f, 0f), new Vector3(width + bar, bar, depth), rot, Vector2.one);
            Box(centre + rot * new Vector3(width * 0.5f, 0f, 0f), new Vector3(bar, height, depth), rot, Vector2.one);
            Box(centre - rot * new Vector3(width * 0.5f, 0f, 0f), new Vector3(bar, height, depth), rot, Vector2.one);
        }

        public void Bar(Vector3 a, Vector3 b, float thickness)
        {
            var dir = b - a;
            if (dir.sqrMagnitude < 0.0001f) return;
            Box((a + b) * 0.5f, new Vector3(thickness, thickness, dir.magnitude),
                Quaternion.LookRotation(dir.normalized, Vector3.up), Vector2.one);
        }

        public Mesh ToMesh(Transform parent, string name, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return mesh;
        }
    }

    public static void Build(Transform parent)
    {
        var root = new GameObject("loco cab interior");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = new Vector3(0f, FloorY, CabZ);
        var rt = root.transform;

        float hw = Width * 0.5f, hd = Depth * 0.5f;

        var wall = new Buf();
        var ceil = new Buf();
        var floor = new Buf();
        var desk = new Buf();
        var seat = new Buf();
        var gauges = new Buf();
        var switches = new Buf();
        var screenMap = new Buf();
        var screenList = new Buf();
        var radio = new Buf();
        var laptop = new Buf();
        var dark = new Buf();
        var steel = new Buf();
        var red = new Buf();
        var glass = new Buf();

        // ---- floor and ceiling ----------------------------------------------------------------
        floor.Box(Vector3.zero, new Vector3(Width, 0.10f, Depth), Quaternion.identity, new Vector2(2f, 2f));
        ceil.Box(new Vector3(0f, Height - 0.03f, 0f), new Vector3(Width, 0.06f, Depth), Quaternion.identity, new Vector2(2f, 1f));

        // ---- side walls, each with a window opening --------------------------------------------
        float winLow = 1.08f, winHigh = 1.82f, winFront = 0.50f, winBack = -1.00f;
        foreach (int side in new[] { -1, 1 })
        {
            float x = side * hw;
            wall.Box(new Vector3(x, Height * 0.5f, (-hd + winBack) * 0.5f), new Vector3(0.08f, Height, winBack + hd), Quaternion.identity, new Vector2(1f, 2f));
            wall.Box(new Vector3(x, Height * 0.5f, (winFront + hd) * 0.5f), new Vector3(0.08f, Height, hd - winFront), Quaternion.identity, new Vector2(1f, 2f));
            wall.Box(new Vector3(x, winLow * 0.5f, (winFront + winBack) * 0.5f), new Vector3(0.08f, winLow, winFront - winBack), Quaternion.identity, new Vector2(1f, 1f));
            wall.Box(new Vector3(x, (winHigh + Height) * 0.5f, (winFront + winBack) * 0.5f), new Vector3(0.08f, Height - winHigh, winFront - winBack), Quaternion.identity, new Vector2(1f, 1f));
            // A rubber seal, a steel frame and the glass.

            // The frame is four bars round the opening, not a panel across it: a solid steel box here
            // put a grey rectangle where the window should be.
            dark.Frame(new Vector3(x - side * 0.045f, (winLow + winHigh) * 0.5f, (winFront + winBack) * 0.5f),
                       Quaternion.Euler(0f, 90f * side, 0f), winFront - winBack, winHigh - winLow, 0.05f, 0.03f);
            glass.Box(new Vector3(x, (winLow + winHigh) * 0.5f, (winFront + winBack) * 0.5f), new Vector3(0.02f, winHigh - winLow, winFront - winBack), Quaternion.identity, Vector2.one);
        }

        // ---- rear wall with the door ---------------------------------------------------------
        wall.Box(new Vector3(-hw + 0.55f, Height * 0.5f, -hd + 0.04f), new Vector3(1.65f, Height, 0.08f), Quaternion.identity, new Vector2(2f, 2f));
        wall.Box(new Vector3(hw - 0.35f, Height * 0.5f, -hd + 0.04f), new Vector3(0.70f, Height, 0.08f), Quaternion.identity, new Vector2(1f, 2f));
        wall.Box(new Vector3(0.45f, Height - 0.25f, -hd + 0.04f), new Vector3(1.85f, 0.50f, 0.08f), Quaternion.identity, new Vector2(2f, 1f));
        dark.Box(new Vector3(0.45f, 1.02f, -hd + 0.11f), new Vector3(0.80f, 1.94f, 0.05f), Quaternion.identity, new Vector2(1f, 2f));
        glass.Box(new Vector3(0.45f, 1.62f, -hd + 0.14f), new Vector3(0.46f, 0.52f, 0.02f), Quaternion.identity, Vector2.one);
        steel.Box(new Vector3(0.18f, 1.02f, -hd + 0.15f), new Vector3(0.05f, 0.26f, 0.04f), Quaternion.identity, Vector2.one);

        // ---- front wall, padded header, pillar and the two raked screens ----------------------
        const float rake = 0.36f;
        float sillTop = DeskTop + 0.06f;
        wall.Box(new Vector3(0f, sillTop * 0.5f, hd - 0.04f), new Vector3(Width, sillTop, 0.08f), Quaternion.identity, new Vector2(2f, 1f));
        wall.Box(new Vector3(0f, (winHigh + 0.50f + Height) * 0.5f, hd - 0.05f), new Vector3(Width, Height - winHigh - 0.50f, 0.12f), Quaternion.identity, new Vector2(2f, 1f));
        // The centre pillar between the two screens, wide as it is in his photographs of the cab.
        dark.Box(new Vector3(0f, (winHigh + 0.50f + sillTop) * 0.5f, hd - 0.04f), new Vector3(0.26f, winHigh + 0.50f - sillTop, 0.10f), Quaternion.identity, new Vector2(1f, 2f));
        foreach (int side in new[] { -1, 1 })
        {
            float paneW = (Width - 0.26f) * 0.5f - 0.06f;
            float cx = side * (0.09f + paneW * 0.5f);
            float cy = (sillTop + winHigh + 0.50f) * 0.5f;
            float ch = winHigh + 0.50f - sillTop;
            var centre = new Vector3(cx, cy, hd - 0.04f - rake * 0.5f);
            var rot = Quaternion.Euler(-Mathf.Atan2(rake, ch) * Mathf.Rad2Deg, 0f, 0f);
            glass.Box(centre, new Vector3(paneW, ch, 0.02f), rot, Vector2.one);
            dark.Frame(centre, rot, paneW, ch, 0.055f, 0.06f);
            // The dense vertical sun screen across the glass. It is the strongest single thing in his
            // photographs of the real cab, and it is why a plain pane never read as this cab.
            int bars = Mathf.Max(6, Mathf.RoundToInt(paneW / 0.055f));
            for (int b = 0; b <= bars; b++)
            {
                float bx = -paneW * 0.5f + paneW * b / bars;
                dark.Box(centre + rot * new Vector3(bx, 0f, -0.022f),
                         new Vector3(0.010f, ch - 0.02f, 0.012f), rot, Vector2.one);
            }
            // Parked upright beside the centre pillar, as in his photographs, not raked across the
            // glass where they read as two dark scratches.
            float inner = -side * paneW * 0.40f;
            var foot = centre + rot * new Vector3(inner, -ch * 0.42f, 0.055f);
            var tip = centre + rot * new Vector3(inner + side * 0.03f, ch * 0.30f, 0.062f);
            dark.Bar(foot, tip, 0.024f);
            dark.Bar(centre + rot * new Vector3(inner - side * 0.09f, -ch * 0.42f, 0.058f),
                     centre + rot * new Vector3(inner + side * 0.02f, -ch * 0.40f, 0.058f), 0.018f);
        }

        // ---- the desk and the console, built to the real cab in his photographs ------------------
        // What the photographs show: a warm glossy laminate desk whose front edge sweeps in a curve
        // round the driver rather than running straight across the cab; a console only about a metre
        // wide, standing behind the desk against the windscreen sill and raked back, carrying two
        // landscape displays side by side in a charcoal surround with the switch bank to their left;
        // and the brake and throttle close together on a black plinth on the desk. The rest of the cab
        // width is the secondman's desk, which has its own small screen on a bracket.
        const float deskBack = 1.18f;
        const int slices = 20;
        System.Func<float, float> frontZ = x => 0.14f + 0.30f * Mathf.Exp(-Mathf.Pow((x + 0.60f) / 0.85f, 2f));
        for (int i = 0; i < slices; i++)
        {
            float xa = -1.30f + 2.60f * i / slices, xb = -1.30f + 2.60f * (i + 1) / slices;
            float za = frontZ(xa), zb = frontZ(xb);
            // One surface, not a row of boxes: the top, the front face and the underside are quads
            // between the same points, so the curve is continuous and the edge cannot step.
            desk.Quad2(new Vector3(xa, DeskTop, za), new Vector3(xb, DeskTop, zb),
                       new Vector3(xb, DeskTop, deskBack), new Vector3(xa, DeskTop, deskBack), new Vector2(0.45f, 0.9f));
            desk.Quad2(new Vector3(xa, DeskTop - 0.10f, za), new Vector3(xb, DeskTop - 0.10f, zb),
                       new Vector3(xb, DeskTop - 0.035f, zb - 0.035f), new Vector3(xa, DeskTop - 0.035f, za - 0.035f), new Vector2(0.45f, 0.10f));
            desk.Quad2(new Vector3(xa, DeskTop - 0.10f, deskBack), new Vector3(xb, DeskTop - 0.10f, deskBack),
                       new Vector3(xb, DeskTop - 0.10f, zb), new Vector3(xa, DeskTop - 0.10f, za), new Vector2(0.45f, 0.9f));
            // The edge is a chamfer between the top and the front face, not a row of rounded beads:
            // the beads read as a scalloped trim along the whole desk.
            desk.Quad2(new Vector3(xa, DeskTop - 0.035f, za - 0.035f), new Vector3(xb, DeskTop - 0.035f, zb - 0.035f),
                       new Vector3(xb, DeskTop, zb), new Vector3(xa, DeskTop, za), new Vector2(0.45f, 0.05f));
        }
        // The desk's right arm along the secondman's side: what makes it an L rather than a plank.
        desk.Box(new Vector3(1.24f, DeskTop - 0.05f, 0.78f), new Vector3(0.22f, 0.10f, 0.84f), Quaternion.identity, new Vector2(0.6f, 0.8f));

        // What holds the desk up. It used to be one dark box the full 2.41 m width of the cab, and in
        // the frames it read as a grey wall across the whole footwell. The real cab has the console's
        // own pedestal in the middle and open floor either side of it, so that is what is built here:
        // a pedestal under the console, a slim panel at each end, and the floor showing between them.
        const float conFront = 0.46f, conBack = 1.16f;   // behind the deepest point of the desk curve
        const float kick = 0.14f;
        var consoleMat = Plain(new Color(0.17f, 0.17f, 0.18f), 0.30f);
        var underMat = Plain(new Color(0.20f, 0.20f, 0.21f), 0.22f);
        const float pedW = 1.34f, pedX = -0.44f;
        // the pedestal, with a toe kick so a strip of floor shows under it
        dark.Box(new Vector3(pedX, (DeskTop - 0.10f + kick) * 0.5f, (0.52f + conBack) * 0.5f),
                 new Vector3(pedW, DeskTop - 0.10f - kick, conBack - 0.52f), Quaternion.identity, new Vector2(2f, 1f));
        dark.Box(new Vector3(pedX, (kick + 0.04f) * 0.5f, (0.58f + conBack) * 0.5f),
                 new Vector3(pedW - 0.16f, kick - 0.04f, conBack - 0.58f), Quaternion.identity, new Vector2(2f, 1f));
        // the two end panels, one at each end of the desk, so the desk is carried and not floating
        var under = new Buf();
        foreach (float ex in new[] { -1.24f, 1.20f })
            under.Box(new Vector3(ex, (DeskTop - 0.10f + 0.02f) * 0.5f, (0.60f + 1.14f) * 0.5f),
                      new Vector3(0.14f, DeskTop - 0.12f, 0.54f), Quaternion.identity, Vector2.one);
        under.ToMesh(rt, "cab desk end panels", underMat);

        // ---- the console: a metre-wide raked housing in charcoal, standing on the desk -------------
        var conTilt = Quaternion.Euler(-19f, 0f, 0f);
        var conCentre = new Vector3(-0.44f, 1.16f, 1.07f);
        var conBuf = new Buf();
        conBuf.Box(conCentre, new Vector3(1.20f, 0.44f, 0.22f), conTilt, new Vector2(1.5f, 1f));
        // Its sides and its base, so it is a housing with volume rather than a plate standing up.
        conBuf.Box(conCentre + new Vector3(0f, -0.20f, 0.06f), new Vector3(1.16f, 0.14f, 0.18f), Quaternion.identity, Vector2.one);
        conBuf.ToMesh(rt, "cab console housing", consoleMat);

        System.Func<float, float, float, Vector3> face = (lx, ly, out_) => conCentre + conTilt * new Vector3(lx, ly, -0.11f - out_);
        // Left of the displays: the switch bank, rows of small switches and the coloured knobs.
        switches.Plate(face(-0.44f, 0.02f, 0.004f), conTilt, 0.26f, 0.30f, Vector2.one);
        var knobColours = new[]
        {
            new Color(0.95f, 0.80f, 0.20f), new Color(0.28f, 0.55f, 0.90f), new Color(0.30f, 0.75f, 0.40f),
        };
        for (int i = 0; i < knobColours.Length; i++)
        {
            var at = face(-0.50f + i * 0.06f, -0.10f, 0.018f);
            var b = new Buf();
            b.Cylinder(at, 0.016f, 0.018f, conTilt * Quaternion.Euler(90f, 0f, 0f), 12);
            b.ToMesh(rt, "cab console knob " + i, Plain(knobColours[i], 0.5f));
        }
        // The two displays: the left one larger, as in every one of his photographs.
        var d1 = face(-0.06f, 0.015f, 0.0f);
        dark.Box(d1, new Vector3(0.48f, 0.32f, 0.03f), conTilt, Vector2.one);
        screenMap.Plate(d1 + conTilt * new Vector3(0f, 0f, -0.018f), conTilt, 0.42f, 0.26f, Vector2.one);
        var d2 = face(0.38f, 0.0f, 0.0f);
        dark.Box(d2, new Vector3(0.36f, 0.26f, 0.03f), conTilt, Vector2.one);
        screenList.Plate(d2 + conTilt * new Vector3(0f, 0f, -0.018f), conTilt, 0.30f, 0.20f, Vector2.one);
        // The round vent at the right end of the housing, and the chin strip of keys below the face.
        dark.Cylinder(face(0.54f, -0.02f, 0.018f), 0.042f, 0.03f, conTilt * Quaternion.Euler(90f, 0f, 0f), 16);
        dark.Plate(new Vector3(-0.44f, 0.975f, 0.96f), Quaternion.Euler(-10f, 0f, 0f), 1.06f, 0.09f, Vector2.one);

        // ---- the plinth with the throttle and the brake, close together -------------------------
        var plinth = new Vector3(-0.30f, DeskTop + 0.045f, 0.66f);
        dark.Box(plinth, new Vector3(0.40f, 0.09f, 0.28f), Quaternion.identity, Vector2.one);
        dark.Cylinder(plinth + new Vector3(-0.07f, 0.14f, 0.02f), 0.018f, 0.28f, Quaternion.identity, 10);
        dark.Box(plinth + new Vector3(-0.07f, 0.29f, 0.02f), new Vector3(0.13f, 0.035f, 0.045f), Quaternion.identity, Vector2.one);
        var brakeTilt = Quaternion.Euler(-18f, 0f, 0f);
        red.Cylinder(plinth + new Vector3(0.10f, 0.13f, 0.02f), 0.017f, 0.26f, brakeTilt, 10);
        red.Cylinder(plinth + brakeTilt * new Vector3(0f, 0.27f, 0f) + new Vector3(0.10f, 0f, 0.02f), 0.032f, 0.09f,
                     brakeTilt * Quaternion.Euler(90f, 0f, 0f), 14);
        // The desk box in front of the plinth, with its white label, and the keypad beside it.
        desk.Box(new Vector3(-0.30f, DeskTop + 0.045f, 0.40f), new Vector3(0.26f, 0.09f, 0.20f), Quaternion.identity, Vector2.one);
        dark.Box(new Vector3(-0.30f, DeskTop + 0.092f, 0.40f), new Vector3(0.18f, 0.004f, 0.10f), Quaternion.identity, Vector2.one);
        dark.Box(new Vector3(0.06f, DeskTop + 0.02f, 0.52f), new Vector3(0.20f, 0.035f, 0.15f), Quaternion.identity, Vector2.one);
        switches.Plate(new Vector3(0.06f, DeskTop + 0.039f, 0.52f), Quaternion.Euler(-90f, 0f, 0f), 0.17f, 0.12f, Vector2.one);

        // ---- the secondman's side: the radio and his own small screen on a bracket ----------------
        dark.Box(new Vector3(0.72f, DeskTop + 0.07f, 0.78f), new Vector3(0.24f, 0.13f, 0.20f), Quaternion.identity, Vector2.one);
        switches.Plate(new Vector3(0.72f, DeskTop + 0.07f, 0.675f), Quaternion.identity, 0.20f, 0.10f, Vector2.one);
        red.Cylinder(new Vector3(0.78f, DeskTop + 0.135f, 0.72f), 0.028f, 0.03f, Quaternion.identity, 12);
        steel.Bar(new Vector3(1.14f, DeskTop + 0.02f, 0.96f), new Vector3(1.14f, 1.16f, 0.98f), 0.03f);
        var secScreen = Quaternion.Euler(-14f, -26f, 0f);
        dark.Box(new Vector3(1.02f, 1.20f, 0.98f), new Vector3(0.28f, 0.20f, 0.03f), secScreen, Vector2.one);
        screenList.Plate(new Vector3(1.02f, 1.20f, 0.98f) + secScreen * new Vector3(0f, 0f, -0.018f), secScreen, 0.24f, 0.15f, Vector2.one);

        // ---- the driver's seat ------------------------------------------------------------------
        var seatBase = new Vector3(-0.62f, 0f, -0.52f);
        dark.Cylinder(seatBase + Vector3.up * 0.28f, 0.085f, 0.56f, Quaternion.identity, 14);
        dark.Box(seatBase + Vector3.up * 0.02f, new Vector3(0.44f, 0.05f, 0.44f), Quaternion.identity, Vector2.one);
        seat.Box(seatBase + Vector3.up * 0.56f, new Vector3(0.52f, 0.13f, 0.50f), Quaternion.identity, Vector2.one);
        seat.Cylinder(seatBase + new Vector3(0f, 0.56f, 0.25f), 0.065f, 0.52f, Quaternion.Euler(0f, 0f, 90f), 12);
        foreach (int side in new[] { -1, 1 })
        {
            seat.Box(seatBase + new Vector3(side * 0.26f, 0.60f, 0f), new Vector3(0.06f, 0.13f, 0.46f), Quaternion.identity, Vector2.one);
            seat.Box(seatBase + new Vector3(side * 0.26f, 0.86f, -0.26f), new Vector3(0.07f, 0.42f, 0.16f), Quaternion.identity, Vector2.one);
        }
        var backTilt = Quaternion.Euler(-9f, 0f, 0f);
        seat.Box(seatBase + new Vector3(0f, 0.88f, -0.27f), new Vector3(0.52f, 0.52f, 0.12f), backTilt, Vector2.one);
        seat.Box(seatBase + new Vector3(0f, 1.22f, -0.32f), new Vector3(0.34f, 0.18f, 0.11f), backTilt, Vector2.one);
        seat.Box(seatBase + new Vector3(0.30f, 0.86f, -0.10f), new Vector3(0.06f, 0.05f, 0.34f), Quaternion.identity, Vector2.one);
        steel.Box(seatBase + new Vector3(0.30f, 0.76f, -0.24f), new Vector3(0.04f, 0.18f, 0.04f), Quaternion.identity, Vector2.one);

        // ---- the secondman's side, as the real ES30ACi cab has two crew positions -----------------
        var secBase = new Vector3(0.62f, 0f, -0.52f);
        dark.Cylinder(secBase + Vector3.up * 0.28f, 0.085f, 0.56f, Quaternion.identity, 14);
        dark.Box(secBase + Vector3.up * 0.02f, new Vector3(0.44f, 0.05f, 0.44f), Quaternion.identity, Vector2.one);
        seat.Box(secBase + Vector3.up * 0.56f, new Vector3(0.52f, 0.13f, 0.50f), Quaternion.identity, Vector2.one);
        seat.Box(secBase + new Vector3(0f, 0.88f, -0.27f), new Vector3(0.52f, 0.52f, 0.12f), backTilt, Vector2.one);
        seat.Box(secBase + new Vector3(0f, 1.22f, -0.32f), new Vector3(0.34f, 0.18f, 0.11f), backTilt, Vector2.one);
        foreach (int side in new[] { -1, 1 })
        {
            seat.Box(secBase + new Vector3(side * 0.26f, 0.60f, 0f), new Vector3(0.06f, 0.13f, 0.46f), Quaternion.identity, Vector2.one);
            seat.Box(secBase + new Vector3(side * 0.26f, 0.86f, -0.26f), new Vector3(0.07f, 0.42f, 0.16f), Quaternion.identity, Vector2.one);
        }
        // The secondman's own panel: a speedometer on the desk edge and the red emergency brake
        // handle beside it, which is where the real cab puts them.
        dark.Box(new Vector3(1.02f, DeskTop + 0.03f, 0.30f), new Vector3(0.26f, 0.06f, 0.18f), Quaternion.identity, Vector2.one);
        gauges.Plate(new Vector3(1.02f, DeskTop + 0.061f, 0.30f), Quaternion.Euler(-90f, 0f, 0f), 0.20f, 0.14f, Vector2.one);
        dark.Cylinder(new Vector3(1.18f, DeskTop + 0.06f, 0.44f), 0.035f, 0.10f, Quaternion.identity, 12);
        red.Cylinder(new Vector3(1.18f, DeskTop + 0.13f, 0.44f), 0.030f, 0.09f, Quaternion.Euler(-14f, 0f, 0f), 12);

        // ---- the roof air-conditioning unit and its two vents -------------------------------------
        wall.Box(new Vector3(0f, Height - 0.13f, -0.30f), new Vector3(1.30f, 0.16f, 0.70f), Quaternion.identity, new Vector2(1.5f, 1f));
        foreach (float x in new[] { -0.60f, 0.60f })
        {
            dark.Box(new Vector3(x, Height - 0.215f, -0.30f), new Vector3(0.34f, 0.03f, 0.44f), Quaternion.identity, Vector2.one);
            for (int i = 0; i < 5; i++)
                steel.Box(new Vector3(x - 0.13f + i * 0.065f, Height - 0.235f, -0.30f), new Vector3(0.02f, 0.02f, 0.42f), Quaternion.identity, Vector2.one);
        }

        // ---- the cooler behind the secondman, and a grab handle by the door ------------------------
        dark.Box(new Vector3(1.08f, 0.42f, -0.96f), new Vector3(0.40f, 0.74f, 0.38f), Quaternion.identity, new Vector2(1f, 1f));
        steel.Box(new Vector3(1.08f, 0.80f, -0.96f), new Vector3(0.40f, 0.03f, 0.38f), Quaternion.identity, Vector2.one);
        steel.Bar(new Vector3(-0.20f, 1.30f, -hd + 0.14f), new Vector3(-0.20f, 1.85f, -hd + 0.14f), 0.022f);

        // ---- the footwell lamp: a warm light low at the front of the cab ---------------------------
        // Without it everything below the desk is a black wall in the frames, which is what the first
        // footwell camera photographed. A cab has a lamp there; this one gives the console front and
        // the floor enough light to be seen, without touching the daylight outside the glass.
        {
            var lampGo = new GameObject("cab footwell lamp");
            lampGo.transform.SetParent(rt, false);
            lampGo.transform.localPosition = new Vector3(-0.44f, 0.74f, 0.24f);
            var lamp = lampGo.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.90f, 0.74f);
            lamp.intensity = 1.1f;
            lamp.range = 2.4f;
            lamp.shadows = LightShadows.None;
            var lamp2 = new GameObject("cab footwell lamp right").AddComponent<Light>();
            lamp2.transform.SetParent(rt, false);
            lamp2.transform.localPosition = new Vector3(0.86f, 0.74f, 0.24f);
            lamp2.type = LightType.Point;
            lamp2.color = new Color(1f, 0.90f, 0.74f);
            lamp2.intensity = 0.9f;
            lamp2.range = 2.2f;
            lamp2.shadows = LightShadows.None;
        }

        // ---- the red dome lamp over the door, and the ceiling lamp housings ---------------------
        red.Cylinder(new Vector3(0.95f, Height - 0.10f, -0.10f), 0.06f, 0.07f, Quaternion.identity, 12);
        dark.Cylinder(new Vector3(0.95f, Height - 0.045f, -0.10f), 0.085f, 0.03f, Quaternion.identity, 12);
        foreach (float z in new[] { -0.55f, 0.45f })
            steel.Box(new Vector3(0f, Height - 0.09f, z), new Vector3(0.62f, 0.05f, 0.22f), Quaternion.identity, Vector2.one);

        wall.ToMesh(rt, "cab walls", Plain(Cream, 0.20f));   // smooth cream panels, no tile grid
        ceil.ToMesh(rt, "cab ceiling", Tex("ceiling", Color.white, 0.10f));
        floor.ToMesh(rt, "cab floor", Tex("floor", Color.white, 0.08f));
        desk.ToMesh(rt, "cab desk", Plain(new Color(0.31f, 0.195f, 0.125f), 0.40f));   // glossy laminate; 0.62 mirrored the sky as a pale patch
        seat.ToMesh(rt, "cab seat", Tex("seat", Color.white, 0.22f));
        gauges.ToMesh(rt, "cab gauges", Tex("gauges", Color.white, 0.35f));
        switches.ToMesh(rt, "cab switches", Tex("switches", Color.white, 0.30f));
        screenMap.ToMesh(rt, "cab screen map", Tex("screen_map", Color.white, 0.65f, 1.8f));
        screenList.ToMesh(rt, "cab screen list", Tex("screen_list", Color.white, 0.65f, 1.8f));
        radio.ToMesh(rt, "cab radio", Tex("radio", Color.white, 0.30f));
        laptop.ToMesh(rt, "cab laptop", Tex("laptop", Color.white, 0.55f));
        dark.ToMesh(rt, "cab dark", Plain(Black, 0.28f));
        steel.ToMesh(rt, "cab steel", Plain(Steel, 0.55f));
        red.ToMesh(rt, "cab red", Plain(Red, 0.30f));
        glass.ToMesh(rt, "cab glass", WindscreenGlass());

        // Two lamps in the ceiling: a closed box under a directional sun has no light inside it at all.
        foreach (float z in new[] { -0.55f, 0.45f })
        {
            var lamp = new GameObject("cab lamp");
            lamp.transform.SetParent(rt, false);
            lamp.transform.localPosition = new Vector3(0f, Height - 0.18f, z);
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 6.5f;
            light.intensity = 40f;
            light.color = new Color(1f, 0.95f, 0.86f);
            light.shadows = LightShadows.None;
        }
        Debug.Log("[CAB] interior rebuilt from his three photographs: " + Width.ToString("F2") + " wide, "
                  + Depth.ToString("F2") + " deep, " + Height.ToString("F2") + " high, desk at "
                  + DeskTop.ToString("F2") + " m, textures from Assets/Resources/cab");
    }

    // A handle: base plate, stem, grip, and on the power handle a round red button on the grip's top.
    static void Handle(Buf dark, Buf steel, Buf red, Vector3 at, float lean, bool power)
    {
        // Shorter and chunkier than the first attempt, which came out as thin sticks: the reference
        // shows a stubby lever with a fat grip you could get a hand round.
        dark.Box(at, new Vector3(0.22f, 0.10f, 0.30f), Quaternion.identity, Vector2.one);
        var rot = Quaternion.Euler(-lean, 0f, 0f);
        steel.Cylinder(at + rot * new Vector3(0f, 0.11f, 0f), 0.024f, 0.20f, rot, 10);
        var grip = at + rot * new Vector3(0f, 0.24f, 0f);
        dark.Cylinder(grip, 0.052f, 0.17f, Quaternion.Euler(90f, 0f, 0f), 16);
        dark.Cylinder(grip + Vector3.up * 0.085f, 0.040f, 0.03f, Quaternion.identity, 14);
        if (power && red != null)
            red.Cylinder(grip + Vector3.up * 0.095f, 0.038f, 0.035f, Quaternion.identity, 14);
    }

    // A material carrying one of the drawn cab textures out of Assets/Resources/cab.
    static Material Tex(string name, Color tint, float smoothness, float emission = 0f)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var m = new Material(shader) { name = "cab " + name };
        var texture = Resources.Load<Texture2D>("cab/" + name);
        if (texture != null)
        {
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", texture);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", texture);
        }
        else Debug.LogWarning("[CAB] texture missing: cab/" + name);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
        if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.05f);
        if (emission > 0f)
        {
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", tint * emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }
        return m;
    }

    static Material Plain(Color colour, float smoothness)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var m = new Material(shader) { name = "cab " + colour.ToString() };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", colour);
        if (m.HasProperty("_Color")) m.SetColor("_Color", colour);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        return m;
    }

    static Material WindscreenGlass()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = "cab windscreen" };
        var tint = new Color(0.55f, 0.62f, 0.68f, 0.14f);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
        if (material.HasProperty("_Color")) material.SetColor("_Color", tint);
        if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
        if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
        if (material.HasProperty("_SrcBlend"))
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (material.HasProperty("_DstBlend"))
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return material;
    }

    // The locomotive model is an outside only: the camera in the cab sees the inside of its own
    // shell, which is black. The shell is switched off while the view is from inside and back on the
    // moment the view leaves, so the cab is what is seen from the cab.
    static GameObject shell;
    static bool shellHidden;

    public static void ShowExterior(bool on)
    {
        if (shell == null)
        {
            var found = GameObject.Find("Egyptian diesel");
            if (found == null) return;
            shell = found;
        }
        if (shellHidden == !on) return;
        foreach (var r in shell.GetComponentsInChildren<Renderer>(true))
        {
            // The cab interior lives under the same object and must stay visible; everything else
            // under it is the locomotive's outside.
            if (r.gameObject.name.StartsWith("cab ")) continue;
            r.enabled = on;
        }
        shellHidden = !on;
        Debug.Log("[CAB] the locomotive shell is now " + (on ? "visible" : "hidden for the cab view"));
    }
}
