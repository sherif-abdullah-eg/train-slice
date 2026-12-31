using System.Collections.Generic;
using UnityEngine;

// The inside of the locomotive cab, from the three photographs he sent on 31 Dec 2026.
//
// What the photographs show, and what is built here: cream-tan walls and desk, two windscreens raked
// back with black frames and a wiper on each, a dark headliner panel overhead, a black instrument
// panel standing above a wood-brown desk top carrying two screens, a black power handle and a brake
// handle with a red knob, coloured push buttons along the left, a smaller console at the right with
// its own screen and a radio, a wire basket under the desk, and the driver's seat at the left.
//
// The dimensions are the standard cab of a locomotive this size rather than a guess at the
// photographs' perspective: the photographs were taken with a wide lens a metre from the desk, so a
// width measured off them would come out a third too big. Interior 2.75 m wide, 2.55 m deep, 2.15 m
// to the ceiling, desk top 0.95 m above the floor, windscreen 0.95 by 0.85 raked back 20 degrees.
public static class LocoCab
{
    public const float Width = 2.75f;
    public const float Depth = 2.55f;
    public const float Height = 2.15f;
    public const float DeskTop = 0.95f;

    // Where the cab sits on the locomotive, in the locomotive's own space: the cab floor this far
    // above its origin, and the cab centred this far forward of it.
    public const float FloorY = 1.30f;
    // Negative because the locomotive model faces its own -z (it is placed at 180 degrees to face
    // out of the station), so the cab end of it is at negative local z.
    // Where the cab sits on the locomotive, in the locomotive's own metres. It was -8.35, which is
    // three metres BEHIND the locomotive's tail: the model is 10.08 m long about its centre, and the
    // nose is at +5.04 where its two lamps are, so the interior was floating in the gap between the
    // locomotive and the first coach. That is why the driver's-eye frame was black - the camera was
    // outside the body, looking at its back end. The cab's own front wall is at +Depth/2, so this
    // puts the windscreen just inside the nose.
    public const float CabZ = 3.6f;

    static readonly Color Cream = new Color(0.83f, 0.76f, 0.60f);
    static readonly Color Ceiling = new Color(0.42f, 0.36f, 0.30f);
    static readonly Color Black = new Color(0.09f, 0.09f, 0.10f);
    static readonly Color Wood = new Color(0.45f, 0.29f, 0.18f);
    static readonly Color Steel = new Color(0.62f, 0.62f, 0.63f);
    static readonly Color Red = new Color(0.72f, 0.10f, 0.10f);
    static readonly Color ScreenBlue = new Color(0.10f, 0.22f, 0.45f);

    public static void Build(Transform parent)
    {
        var root = new GameObject("loco cab interior");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = new Vector3(0f, FloorY, CabZ);

        var cream = new List<Vector3>(); var creamN = new List<Vector3>(); var creamUv = new List<Vector2>(); var creamT = new List<int>();
        var dark = new List<Vector3>(); var darkN = new List<Vector3>(); var darkUv = new List<Vector2>(); var darkT = new List<int>();
        var wood = new List<Vector3>(); var woodN = new List<Vector3>(); var woodUv = new List<Vector2>(); var woodT = new List<int>();
        var steel = new List<Vector3>(); var steelN = new List<Vector3>(); var steelUv = new List<Vector2>(); var steelT = new List<int>();
        var red = new List<Vector3>(); var redN = new List<Vector3>(); var redUv = new List<Vector2>(); var redT = new List<int>();
        var glass = new List<Vector3>(); var glassN = new List<Vector3>(); var glassUv = new List<Vector2>(); var glassT = new List<int>();
        var lit = new List<Vector3>(); var litN = new List<Vector3>(); var litUv = new List<Vector2>(); var litT = new List<int>();

        float hw = Width * 0.5f, hd = Depth * 0.5f;

        // Floor.
        Box(dark, darkN, darkUv, darkT, new Vector3(0f, -0.05f, 0f), new Vector3(Width, 0.10f, Depth));

        // Side walls, with a window opening in each: the wall is built as four pieces round it.
        float winLow = 1.05f, winHigh = 1.80f, winFront = 0.45f, winBack = -1.05f;
        foreach (int side in new[] { -1, 1 })
        {
            float x = side * hw;
            // The wall behind the window opening, and the wall in front of it: two pieces whose
            // depths are the distances from the ends of the cab to the ends of the opening.
            Box(cream, creamN, creamUv, creamT, new Vector3(x, Height * 0.5f, (-hd + winBack) * 0.5f),
                new Vector3(0.08f, Height, winBack + hd));
            Box(cream, creamN, creamUv, creamT, new Vector3(x, Height * 0.5f, (winFront + hd) * 0.5f),
                new Vector3(0.08f, Height, hd - winFront));
            Box(cream, creamN, creamUv, creamT, new Vector3(x, winLow * 0.5f, (winFront + winBack) * 0.5f),
                new Vector3(0.08f, winLow, (winFront - winBack)));
            Box(cream, creamN, creamUv, creamT, new Vector3(x, (winHigh + Height) * 0.5f, (winFront + winBack) * 0.5f),
                new Vector3(0.08f, Height - winHigh, (winFront - winBack)));
            // Its black frame, and the glass behind it.
            Frame(dark, darkN, darkUv, darkT, new Vector3(x, (winLow + winHigh) * 0.5f, (winFront + winBack) * 0.5f),
                  new Vector3(0.06f, winHigh - winLow, winFront - winBack), 0.07f, 0.06f);
            Box(glass, glassN, glassUv, glassT, new Vector3(x, (winLow + winHigh) * 0.5f, (winFront + winBack) * 0.5f),
                new Vector3(0.02f, winHigh - winLow, winFront - winBack));
        }

        // Rear wall with the door opening through it.
        Box(cream, creamN, creamUv, creamT, new Vector3(-hw + 0.55f, Height * 0.5f, -hd + 0.04f),
            new Vector3(1.65f, Height, 0.08f));
        Box(cream, creamN, creamUv, creamT, new Vector3(hw - 0.35f, Height * 0.5f, -hd + 0.04f),
            new Vector3(0.70f, Height, 0.08f));
        Box(cream, creamN, creamUv, creamT, new Vector3(0.45f, Height - 0.25f, -hd + 0.04f),
            new Vector3(1.85f, 0.50f, 0.08f));

        // The front wall: a sill under the windscreens, a pillar between them, a header above, and
        // the raked screens themselves.
        const float rake = 0.36f;                 // how far the top of the glass leans back
        float sillTop = DeskTop + 0.06f;
        Box(cream, creamN, creamUv, creamT, new Vector3(0f, sillTop * 0.5f, hd - 0.04f),
            new Vector3(Width, sillTop, 0.08f));
        Box(cream, creamN, creamUv, creamT, new Vector3(0f, (winHigh + 0.55f + Height) * 0.5f, hd - 0.04f),
            new Vector3(Width, Height - winHigh - 0.55f, 0.08f));
        Box(cream, creamN, creamUv, creamT, new Vector3(0f, (winHigh + 0.55f + sillTop) * 0.5f, hd - 0.04f),
            new Vector3(0.18f, winHigh + 0.55f - sillTop, 0.08f));
        foreach (int side in new[] { -1, 1 })
        {
            float paneW = (Width - 0.18f) * 0.5f - 0.06f;
            float cx = side * (0.09f + paneW * 0.5f);
            float cy = (sillTop + winHigh + 0.55f) * 0.5f;
            float ch = winHigh + 0.55f - sillTop;
            var centre = new Vector3(cx, cy, hd - 0.04f - rake * 0.5f);
            var rot = Quaternion.Euler(-Mathf.Atan2(rake, ch) * Mathf.Rad2Deg, 0f, 0f);
            // The glass, the frame round it and the wiper arm lying across the lower half.
            Box(glass, glassN, glassUv, glassT, centre, new Vector3(paneW, ch, 0.02f), rot);
            Frame(dark, darkN, darkUv, darkT, centre, new Vector3(paneW, ch, 0.05f), 0.06f, 0.05f);
            var wiperFoot = centre + new Vector3(-paneW * 0.34f, -ch * 0.42f, 0.05f);
            var wiperTip = centre + new Vector3(paneW * 0.30f, -ch * 0.02f, 0.05f);
            Bar(dark, darkN, darkUv, darkT, wiperFoot, wiperTip, 0.035f);
        }

        // Ceiling: the dark headliner panel with its two lamps.
        Box(dark, darkN, darkUv, darkT, new Vector3(0f, Height - 0.04f, 0f), new Vector3(Width, 0.08f, Depth));
        foreach (float z in new[] { -0.55f, 0.45f })
            Box(steel, steelN, steelUv, steelT, new Vector3(0f, Height - 0.10f, z), new Vector3(0.55f, 0.05f, 0.22f));

        // The desk: the top slab, the black instrument panel standing behind it, and the raised
        // console at the right.
        Box(wood, woodN, woodUv, woodT, new Vector3(0f, DeskTop, hd - 0.42f), new Vector3(Width - 0.12f, 0.08f, 0.84f));
        Box(cream, creamN, creamUv, creamT, new Vector3(0f, DeskTop * 0.5f, hd - 0.42f),
            new Vector3(Width - 0.12f, DeskTop, 0.80f));
        Box(dark, darkN, darkUv, darkT, new Vector3(-0.25f, DeskTop + 0.28f, hd - 0.72f),
            new Vector3(1.70f, 0.56f, 0.24f));
        // The two screens in it, one of them lit blue.
        Box(dark, darkN, darkUv, darkT, new Vector3(-0.72f, DeskTop + 0.30f, hd - 0.60f), new Vector3(0.52f, 0.34f, 0.03f));
        Box(glass, glassN, glassUv, glassT, new Vector3(-0.72f, DeskTop + 0.30f, hd - 0.585f), new Vector3(0.46f, 0.28f, 0.02f));
        Box(lit, litN, litUv, litT, new Vector3(-0.12f, DeskTop + 0.30f, hd - 0.585f),
            new Vector3(0.34f, 0.26f, 0.02f));
        // The power handle and the brake handle with its red knob.
        Box(dark, darkN, darkUv, darkT, new Vector3(-0.55f, DeskTop + 0.13f, hd - 0.30f), new Vector3(0.22f, 0.26f, 0.30f));
        Bar(steel, steelN, steelUv, steelT, new Vector3(-0.55f, DeskTop + 0.20f, hd - 0.30f),
            new Vector3(-0.55f, DeskTop + 0.52f, hd - 0.34f), 0.035f);
        Box(dark, darkN, darkUv, darkT, new Vector3(0.12f, DeskTop + 0.13f, hd - 0.30f), new Vector3(0.22f, 0.26f, 0.30f));
        // The brake: a lever with a black grip sleeve and a small red knob on top. It was a bare
        // steel rod with a red slab on the end, and from across the cab that reads as a red table on
        // a pole rather than a handle, which is how he described it.
        Bar(steel, steelN, steelUv, steelT, new Vector3(0.12f, DeskTop + 0.24f, hd - 0.28f),
            new Vector3(0.12f, DeskTop + 0.62f, hd - 0.40f), 0.036f);
        var gripTilt = Quaternion.Euler(-17.5f, 0f, 0f);
        Box(dark, darkN, darkUv, darkT, new Vector3(0.12f, DeskTop + 0.44f, hd - 0.34f),
            new Vector3(0.072f, 0.30f, 0.072f), gripTilt);
        Box(red, redN, redUv, redT, new Vector3(0.12f, DeskTop + 0.645f, hd - 0.415f),
            new Vector3(0.055f, 0.055f, 0.055f));

        // Coloured buttons along the left of the desk, as the close photograph shows them.
        foreach (float x in new[] { -1.10f, -0.96f, -0.82f })
            Box(lit, litN, litUv, litT, new Vector3(x, DeskTop + 0.06f, hd - 0.55f), new Vector3(0.07f, 0.05f, 0.07f));

        // The right-hand console: its own screen, a radio, and the small desk it stands on.
        Box(wood, woodN, woodUv, woodT, new Vector3(1.02f, DeskTop, hd - 0.34f), new Vector3(0.62f, 0.08f, 0.68f));
        Box(cream, creamN, creamUv, creamT, new Vector3(1.02f, DeskTop * 0.5f, hd - 0.34f),
            new Vector3(0.58f, DeskTop, 0.64f));
        Box(dark, darkN, darkUv, darkT, new Vector3(1.02f, DeskTop + 0.32f, hd - 0.60f), new Vector3(0.44f, 0.40f, 0.18f));
        Box(glass, glassN, glassUv, glassT, new Vector3(1.02f, DeskTop + 0.34f, hd - 0.51f), new Vector3(0.34f, 0.26f, 0.02f));

        // The wire basket under the desk, and the seat at the left.
        Box(steel, steelN, steelUv, steelT, new Vector3(-0.35f, 0.42f, hd - 0.55f), new Vector3(0.55f, 0.30f, 0.42f));
        Box(dark, darkN, darkUv, darkT, new Vector3(-0.72f, 0.46f, -0.35f), new Vector3(0.55f, 0.14f, 0.52f));
        Box(dark, darkN, darkUv, darkT, new Vector3(-0.72f, 0.78f, -0.60f), new Vector3(0.55f, 0.62f, 0.14f));
        Box(steel, steelN, steelUv, steelT, new Vector3(-0.72f, 0.20f, -0.35f), new Vector3(0.14f, 0.40f, 0.14f));

        Make(root.transform, "cab cream", cream, creamN, creamUv, creamT, Plain(Cream, 0.08f));
        Make(root.transform, "cab dark", dark, darkN, darkUv, darkT, Plain(Black, 0.20f));
        Make(root.transform, "cab wood", wood, woodN, woodUv, woodT, Plain(Wood, 0.12f));
        Make(root.transform, "cab steel", steel, steelN, steelUv, steelT, Plain(Steel, 0.35f));
        Make(root.transform, "cab red", red, redN, redUv, redT, Plain(Red, 0.25f));
        Make(root.transform, "cab blue screen", lit, litN, litUv, litT, Plain(ScreenBlue, 0.60f));
        Make(root.transform, "cab glass", glass, glassN, glassUv, glassT, WindscreenGlass());

        // Two lamps in the ceiling, because a closed box under a directional sun has no light inside
        // it at all: the first inside frame came back black for exactly that reason.
        foreach (float z in new[] { -0.55f, 0.45f })
        {
            var lamp = new GameObject("cab lamp");
            lamp.transform.SetParent(root.transform, false);
            lamp.transform.localPosition = new Vector3(0f, Height - 0.18f, z);
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            // 1.6 was a guess in the dark and it lit nothing: the pole lights that visibly light a
            // platform in this scene run at 40, so these are on the same scale. The cab came back
            // black with the lamps on, which is how this was found.
            light.range = 5.5f;
            light.intensity = 30f;
            light.color = new Color(1f, 0.94f, 0.84f);
            light.shadows = LightShadows.None;
        }
        Debug.Log("[CAB] interior built: " + Width.ToString("F2") + " wide, " + Depth.ToString("F2")
                  + " deep, " + Height.ToString("F2") + " high, desk at " + DeskTop.ToString("F2")
                  + " m, on the locomotive at local y " + FloorY.ToString("F2") + " z " + CabZ.ToString("F2"));
    }

    // The windscreen has to be see-through, or the driver's eye is a photograph of a dark panel.
    // It was an opaque blue-grey slab, which is exactly what the first driver's-eye frame showed.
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

    static void Box(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                    Vector3 centre, Vector3 size) { Box(v, n, uv, t, centre, size, Quaternion.identity); }

    static void Box(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                    Vector3 centre, Vector3 size, Quaternion rot)
    {
        var h = size * 0.5f;
        Vector3[] c =
        {
            new Vector3(-h.x,-h.y,-h.z), new Vector3(h.x,-h.y,-h.z), new Vector3(h.x,-h.y,h.z), new Vector3(-h.x,-h.y,h.z),
            new Vector3(-h.x, h.y,-h.z), new Vector3(h.x, h.y,-h.z), new Vector3(h.x, h.y,h.z), new Vector3(-h.x, h.y,h.z),
        };
        for (int i = 0; i < 8; i++) c[i] = centre + rot * c[i];
        int b = v.Count;
        foreach (var q in c) { v.Add(q); n.Add(Vector3.up); uv.Add(Vector2.zero); }
        int[] faces = { 4,5,6, 4,6,7, 0,2,1, 0,3,2, 3,7,6, 3,6,2, 0,1,5, 0,5,4, 1,2,6, 1,6,5, 0,4,7, 0,7,3 };
        foreach (var f in faces) t.Add(b + f);
    }

    // A frame round an opening: four bars, given the opening's centre and size in the same plane.
    static void Frame(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                      Vector3 centre, Vector3 size, float bar, float thickness)
    {
        Box(v, n, uv, t, centre + new Vector3(0f, size.y * 0.5f, 0f), new Vector3(size.x + bar, bar, thickness));
        Box(v, n, uv, t, centre - new Vector3(0f, size.y * 0.5f, 0f), new Vector3(size.x + bar, bar, thickness));
        Box(v, n, uv, t, centre + new Vector3(size.x * 0.5f, 0f, 0f), new Vector3(bar, size.y, thickness));
        Box(v, n, uv, t, centre - new Vector3(size.x * 0.5f, 0f, 0f), new Vector3(bar, size.y, thickness));
    }

    // A bar between two points, for the wiper arm and the levers.
    static void Bar(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                    Vector3 a, Vector3 b, float thickness)
    {
        var mid = (a + b) * 0.5f;
        var dir = b - a;
        var rot = dir.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(dir.normalized, Vector3.up) : Quaternion.identity;
        Box(v, n, uv, t, mid, new Vector3(thickness, thickness, dir.magnitude), rot);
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

    static void Make(Transform parent, string name, List<Vector3> v, List<Vector3> n,
                     List<Vector2> uv, List<int> t, Material material)
    {
        if (v.Count == 0) return;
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
    }
}
