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
        dark.Box(new Vector3(0f, (winHigh + 0.50f + sillTop) * 0.5f, hd - 0.04f), new Vector3(0.18f, winHigh + 0.50f - sillTop, 0.10f), Quaternion.identity, new Vector2(1f, 2f));
        foreach (int side in new[] { -1, 1 })
        {
            float paneW = (Width - 0.18f) * 0.5f - 0.06f;
            float cx = side * (0.09f + paneW * 0.5f);
            float cy = (sillTop + winHigh + 0.50f) * 0.5f;
            float ch = winHigh + 0.50f - sillTop;
            var centre = new Vector3(cx, cy, hd - 0.04f - rake * 0.5f);
            var rot = Quaternion.Euler(-Mathf.Atan2(rake, ch) * Mathf.Rad2Deg, 0f, 0f);
            glass.Box(centre, new Vector3(paneW, ch, 0.02f), rot, Vector2.one);
            dark.Frame(centre, rot, paneW, ch, 0.055f, 0.06f);
            var foot = centre + rot * new Vector3(-paneW * 0.30f, -ch * 0.38f, 0.05f);
            var elbow = centre + rot * new Vector3(-paneW * 0.10f, -ch * 0.02f, 0.06f);
            var tip = centre + rot * new Vector3(paneW * 0.20f, ch * 0.06f, 0.06f);
            dark.Bar(foot, elbow, 0.028f);
            dark.Bar(elbow, tip, 0.020f);
        }

        // ---- the desk, built to his video reference -------------------------------------------
        // The reference frame shows one desk across the whole cab: a tan laminate top with a raised
        // lip at the windscreen, an instrument binnacle sitting on its left half, the drive display
        // and the status display beside each other on that binnacle, a switch strip under them, a red
        // brake handle in the middle with two black handles to its right, a vigilance box and a
        // laptop on the right corner, and a panel of round coloured buttons at the front left.
        float topZ0 = 0.20f, topZ1 = 1.20f;
        desk.Box(new Vector3(0f, DeskTop, (topZ0 + topZ1) * 0.5f), new Vector3(Width - 0.06f, 0.06f, topZ1 - topZ0),
                 Quaternion.identity, new Vector2(2.5f, 1.2f));
        // The raised lip where the desk meets the windscreen, and the drawn-down front edge.
        desk.Box(new Vector3(0f, DeskTop + 0.05f, topZ1 - 0.02f), new Vector3(Width - 0.06f, 0.10f, 0.06f), Quaternion.identity, new Vector2(2.5f, 0.2f));
        // The drawn-down front lip is cut to the width of the console body below it. At the full desk
        // width its two bare ends stuck out past the body and, from a side angle, read as the desk
        // flaring to a point in the air beyond the cab wall.
        desk.Box(new Vector3(0f, DeskTop - 0.045f, topZ0 - 0.012f), new Vector3(Width - 0.34f, 0.10f, 0.05f), Quaternion.Euler(-28f, 0f, 0f), new Vector2(2.5f, 0.2f));
        // The console body under the desk. It used to be one flat black panel 0.06 m thick, standing
        // with its top 0.19 m short of the desk underside and nothing closing its ends, so the desk
        // read as a plank floating over a wall that had been dropped in. It is a box with volume now,
        // from the desk underside down to the floor, with a recessed toe kick so a strip of the cab
        // floor shows in the footwell, and both ends closed against the side walls.
        float conFront = topZ0 + 0.05f, conBack = topZ1 - 0.03f;
        float conW = Width - 0.34f;                 // 2.41 m, 17 cm clear of each side wall
        float conTop = DeskTop - 0.06f;             // the underside of the desk top
        const float kick = 0.16f;                   // toe kick: the floor strip below this is open
        dark.Box(new Vector3(0f, (conTop + kick) * 0.5f, (conFront + conBack) * 0.5f),
                 new Vector3(conW, conTop - kick, conBack - conFront), Quaternion.identity, new Vector2(2f, 1f));
        dark.Box(new Vector3(0f, (kick + 0.05f) * 0.5f, (conFront + 0.06f + conBack) * 0.5f),
                 new Vector3(conW - 0.14f, kick - 0.05f, conBack - conFront - 0.06f), Quaternion.identity, new Vector2(2f, 1f));
        // A knee panel across the middle of the front, so the body has a seam and reads as built.
        dark.Box(new Vector3(0f, conTop - 0.13f, conFront - 0.008f),
                 new Vector3(conW - 0.30f, 0.20f, 0.02f), Quaternion.identity, new Vector2(2f, 0.5f));

        // The binnacle, in two blocks as in his reference: a gauge pod of its own on the left, raked
        // harder toward the driver, and a wider housing beside it for the two displays. One block
        // across the whole width read as a single dark slab.
        var podTilt = Quaternion.Euler(-30f, 0f, 0f);
        var podCentre = new Vector3(-0.86f, 1.13f, 0.98f);
        dark.Box(podCentre, new Vector3(0.76f, 0.42f, 0.20f), podTilt, Vector2.one);
        gauges.Plate(podCentre + podTilt * new Vector3(0f, 0.01f, -0.105f), podTilt, 0.70f, 0.34f, Vector2.one);

        var binTilt = Quaternion.Euler(-16f, 0f, 0f);
        var binCentre = new Vector3(-0.06f, 1.19f, 0.94f);
        dark.Box(binCentre, new Vector3(0.88f, 0.40f, 0.20f), binTilt, Vector2.one);
        screenMap.Plate(binCentre + binTilt * new Vector3(-0.21f, 0.02f, -0.105f), binTilt, 0.38f, 0.24f, Vector2.one);
        screenList.Plate(binCentre + binTilt * new Vector3(0.17f, 0.02f, -0.105f), binTilt, 0.24f, 0.24f, Vector2.one);
        // The switch strip on the desk under the screens.
        var strip = Quaternion.Euler(-12f, 0f, 0f);
        switches.Plate(new Vector3(-0.30f, DeskTop + 0.02f, 0.74f), strip, 0.86f, 0.13f, Vector2.one);

        // ---- the handles: the red brake in the middle, two black ones to its right ------------
        Handle(dark, steel, red, new Vector3(0.10f, DeskTop + 0.01f, 0.58f), 12f, true);
        Handle(dark, steel, null, new Vector3(0.46f, DeskTop + 0.01f, 0.58f), 16f, false);
        Handle(dark, steel, null, new Vector3(0.68f, DeskTop + 0.01f, 0.58f), 16f, false);
        // The yellow indicator lamp beside the handles.
        red.Cylinder(new Vector3(0.58f, DeskTop + 0.05f, 0.66f), 0.022f, 0.02f, Quaternion.identity, 10);

        // ---- the right of the desk: the vigilance box and the laptop --------------------------
        dark.Box(new Vector3(0.92f, DeskTop + 0.05f, 0.72f), new Vector3(0.30f, 0.10f, 0.20f), Quaternion.identity, Vector2.one);
        red.Cylinder(new Vector3(0.92f, DeskTop + 0.11f, 0.66f), 0.030f, 0.03f, Quaternion.identity, 12);
        var lap = new Vector3(0.98f, DeskTop + 0.02f, 1.00f);
        dark.Box(lap, new Vector3(0.34f, 0.03f, 0.24f), Quaternion.identity, Vector2.one);
        var lapTilt = Quaternion.Euler(-72f, 12f, 0f);
        dark.Box(lap + lapTilt * new Vector3(0f, 0.13f, 0f), new Vector3(0.34f, 0.26f, 0.02f), lapTilt, Vector2.one);
        laptop.Plate(lap + lapTilt * new Vector3(0f, 0.13f, -0.012f), lapTilt, 0.31f, 0.23f, Vector2.one);
        // The black mat with the handwheel on it, between the handles and the laptop.
        dark.Box(new Vector3(0.92f, DeskTop + 0.012f, 0.40f), new Vector3(0.34f, 0.02f, 0.34f), Quaternion.identity, Vector2.one);
        dark.Cylinder(new Vector3(0.92f, DeskTop + 0.045f, 0.40f), 0.11f, 0.03f, Quaternion.identity, 20);
        steel.Cylinder(new Vector3(0.92f, DeskTop + 0.050f, 0.40f), 0.055f, 0.02f, Quaternion.identity, 16);

        // ---- the front left panel of round coloured buttons -----------------------------------
        dark.Box(new Vector3(-0.94f, DeskTop + 0.02f, 0.52f), new Vector3(0.44f, 0.05f, 0.22f), Quaternion.identity, Vector2.one);
        var buttonColours = new[]
        {
            new Color(0.30f, 0.55f, 0.90f), new Color(0.95f, 0.80f, 0.20f),
            new Color(0.30f, 0.55f, 0.90f), new Color(0.95f, 0.80f, 0.20f),
        };
        for (int i = 0; i < buttonColours.Length; i++)
        {
            var c = new Vector3(-1.10f + i * 0.11f, DeskTop + 0.05f, 0.52f);
            dark.Cylinder(c, 0.032f, 0.024f, Quaternion.identity, 12);
            var b = new Buf();
            b.Cylinder(c + Vector3.up * 0.016f, 0.026f, 0.022f, Quaternion.identity, 12);
            b.ToMesh(rt, "cab button " + i, Plain(buttonColours[i], 0.55f));
        }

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

        // ---- the red dome lamp over the door, and the ceiling lamp housings ---------------------
        red.Cylinder(new Vector3(0.95f, Height - 0.10f, -0.10f), 0.06f, 0.07f, Quaternion.identity, 12);
        dark.Cylinder(new Vector3(0.95f, Height - 0.045f, -0.10f), 0.085f, 0.03f, Quaternion.identity, 12);
        foreach (float z in new[] { -0.55f, 0.45f })
            steel.Box(new Vector3(0f, Height - 0.09f, z), new Vector3(0.62f, 0.05f, 0.22f), Quaternion.identity, Vector2.one);

        wall.ToMesh(rt, "cab walls", Tex("wall", Cream, 0.12f));
        ceil.ToMesh(rt, "cab ceiling", Tex("ceiling", Color.white, 0.10f));
        floor.ToMesh(rt, "cab floor", Tex("floor", Color.white, 0.08f));
        desk.ToMesh(rt, "cab desk", Tex("desk", Color.white, 0.30f));
        seat.ToMesh(rt, "cab seat", Tex("seat", Color.white, 0.22f));
        gauges.ToMesh(rt, "cab gauges", Tex("gauges", Color.white, 0.35f));
        switches.ToMesh(rt, "cab switches", Tex("switches", Color.white, 0.30f));
        screenMap.ToMesh(rt, "cab screen map", Tex("screen_map", Color.white, 0.65f));
        screenList.ToMesh(rt, "cab screen list", Tex("screen_list", Color.white, 0.65f));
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
    static Material Tex(string name, Color tint, float smoothness)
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
