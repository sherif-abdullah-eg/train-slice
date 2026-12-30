using UnityEngine;
using System.Collections.Generic;

// The lineside buildings, from OpenStreetMap footprints.
//
// His corridor video shows the running line lined with 3 to 5 storey blocks in beige and cream,
// set back behind boundary walls, while his earlier «بدون عمارات» was about the yard at Misr. So
// the yard stays clear and the blocks go where the map has them: every building footprint within
// 70 m of the alignment was pulled, its principal axis and extents measured, and each one is built
// as a block at that footprint. The map carries no height for any of them - not one of the 132 has
// a building:levels tag - so they are 10 m, which is three storeys, and that is an assumption
// stated here rather than hidden.
//
// The stadium pylons are at the mapped Alexandria International Stadium, 120 m from the line at
// 692 m along it: a floodlight mast array, which is the tall lit thing he saw from the window.
public static class LinesideStructures
{
    struct B
    {
        public float x, z, angle, width, depth, height;
        public B(float x, float z, float angle, float width, float depth, float height)
        { this.x = x; this.z = z; this.angle = angle; this.width = width; this.depth = depth; this.height = height; }
    }

    static readonly B[] Blocks =
    {
        new B(-46.7f, 661.1f, 88.4f, 31.2f, 5.8f, 10.0f),
        new B(-44.2f, 708.5f, 88.2f, 55.5f, 10.2f, 10.0f),
        new B(-35.7f, 733.6f, 73.7f, 9.2f, 7.0f, 10.0f),
        new B(-34.5f, 746.4f, 80.8f, 20.8f, 5.3f, 10.0f),
        new B(107.1f, 770.3f, -13.5f, 39.4f, 35.0f, 10.0f),
        new B(-30.5f, 773.7f, 68.9f, 12.1f, 8.4f, 10.0f),
        new B(-26.1f, 790.1f, 68.8f, 22.1f, 9.1f, 10.0f),
        new B(-18.5f, 820.9f, 33.8f, 17.7f, 17.4f, 10.0f),
        new B(-37.8f, 828.8f, 79.2f, 14.8f, 12.0f, 10.0f),
        new B(-10.8f, 853.1f, 38.6f, 11.9f, 10.8f, 10.0f),
        new B(75.8f, 897.7f, 9.2f, 16.5f, 14.6f, 10.0f),
        new B(-23.5f, 1122.2f, 58.6f, 49.3f, 20.9f, 10.0f),
        new B(21.9f, 1192.7f, 78.7f, 25.1f, 16.9f, 10.0f),
        new B(5.4f, 1197.4f, 76.3f, 22.5f, 13.5f, 10.0f),
        new B(113.5f, 1214.0f, 87.2f, 58.5f, 8.7f, 10.0f),
        new B(-21.8f, 1214.4f, 66.0f, 33.7f, 32.2f, 10.0f),
        new B(101.0f, 1214.7f, 87.2f, 58.5f, 8.8f, 10.0f),
        new B(88.1f, 1215.9f, 87.2f, 58.5f, 8.7f, 10.0f),
        new B(14.6f, 1217.5f, 4.4f, 30.3f, 19.5f, 10.0f),
        new B(-24.7f, 1232.2f, -15.6f, 17.4f, 14.3f, 10.0f),
        new B(14.8f, 1236.6f, 7.2f, 33.0f, 23.8f, 10.0f),
        new B(-19.5f, 1246.0f, -30.6f, 29.6f, 29.0f, 10.0f),
        new B(17.8f, 1259.5f, 7.3f, 31.9f, 24.0f, 10.0f),
        new B(-16.1f, 1272.7f, 15.8f, 45.0f, 39.6f, 10.0f),
        new B(23.5f, 1282.2f, 8.6f, 22.7f, 17.2f, 10.0f),
        new B(27.4f, 1297.3f, 24.8f, 21.2f, 20.3f, 10.0f),
        new B(-0.2f, 1312.6f, 17.6f, 18.0f, 16.0f, 10.0f),
        new B(107.0f, 1324.6f, 83.1f, 73.6f, 21.5f, 10.0f),
        new B(-11.6f, 1346.2f, 47.3f, 49.0f, 37.1f, 10.0f),
        new B(114.5f, 1400.0f, 62.5f, 38.4f, 37.3f, 10.0f),
        new B(-23.4f, 1445.6f, 60.5f, 50.4f, 17.2f, 10.0f),
        new B(128.7f, 1546.3f, -76.0f, 132.1f, 87.2f, 10.0f),
        new B(109.2f, 1561.2f, 51.6f, 24.5f, 24.3f, 10.0f),
        new B(-2.9f, 1595.7f, -55.3f, 135.3f, 79.8f, 10.0f),
        new B(12.2f, 1603.0f, 53.6f, 50.1f, 42.5f, 10.0f),
        new B(17.7f, 1656.8f, -3.7f, 32.1f, 37.4f, 10.0f),
        new B(101.4f, 1678.5f, -36.4f, 29.2f, 21.9f, 10.0f),
        new B(82.2f, 1679.3f, 89.3f, 26.4f, 10.6f, 10.0f),
        new B(79.2f, 1720.7f, -89.0f, 36.5f, 13.9f, 10.0f),
        new B(128.3f, 1740.4f, 89.0f, 122.0f, 113.8f, 10.0f),
        new B(14.0f, 1785.5f, -81.2f, 32.8f, 20.1f, 10.0f),
        new B(64.5f, 1957.7f, 84.2f, 23.4f, 13.7f, 10.0f),
        new B(61.5f, 1989.3f, 30.1f, 16.6f, 15.4f, 10.0f),
        new B(51.9f, 2015.5f, -75.6f, 8.6f, 6.3f, 10.0f),
        new B(-35.9f, 2155.9f, -68.1f, 164.6f, 45.0f, 10.0f),
        new B(-152.3f, 2193.5f, -62.8f, 16.2f, 6.1f, 10.0f),
        new B(-11.4f, 2200.3f, -69.9f, 46.8f, 19.1f, 10.0f),
        new B(-53.0f, 2236.9f, -63.5f, 54.9f, 15.8f, 10.0f),
        new B(-181.3f, 2254.7f, -43.7f, 12.0f, 9.1f, 10.0f),
        new B(-85.2f, 2262.4f, 43.6f, 13.7f, 7.1f, 10.0f),
        new B(-107.1f, 2289.1f, -39.0f, 9.5f, 6.0f, 10.0f),
        new B(-51.8f, 2292.2f, 85.0f, 11.1f, 8.3f, 10.0f),
        new B(-124.4f, 2308.4f, -51.8f, 22.5f, 4.1f, 10.0f),
        new B(-233.2f, 2313.2f, 39.6f, 66.0f, 56.1f, 10.0f),
        new B(-254.0f, 2339.0f, -60.4f, 33.3f, 26.2f, 10.0f),
        new B(-130.4f, 2351.2f, -5.3f, 27.0f, 22.4f, 10.0f),
        new B(-138.2f, 2382.1f, 59.4f, 25.0f, 16.5f, 10.0f),
        new B(-114.6f, 2385.3f, 76.6f, 22.2f, 16.2f, 10.0f),
        new B(-154.8f, 2405.4f, 76.1f, 83.7f, 18.8f, 10.0f),
        new B(-346.7f, 2414.3f, 33.5f, 75.1f, 9.8f, 10.0f),
        new B(-129.9f, 2417.6f, 74.3f, 51.3f, 17.1f, 10.0f),
        new B(-173.0f, 2421.0f, 74.8f, 66.3f, 17.4f, 10.0f),
        new B(-349.4f, 2434.4f, 34.5f, 80.0f, 11.8f, 10.0f),
        new B(-187.2f, 2439.3f, 76.3f, 35.3f, 9.3f, 10.0f),
        new B(-355.8f, 2453.2f, 33.9f, 73.5f, 10.4f, 10.0f),
        new B(-218.4f, 2459.7f, 33.0f, 21.5f, 20.8f, 10.0f),
        new B(-178.1f, 2472.4f, -0.5f, 10.6f, 11.1f, 10.0f),
        new B(-305.6f, 2477.6f, 80.8f, 19.8f, 19.7f, 10.0f),
        new B(-206.1f, 2478.6f, -0.3f, 26.8f, 17.5f, 10.0f),
        new B(-290.6f, 2491.5f, -60.9f, 14.0f, 14.4f, 10.0f),
        new B(-298.2f, 2500.2f, -24.9f, 14.7f, 17.6f, 10.0f),
        new B(-173.9f, 2507.3f, 89.4f, 64.2f, 25.6f, 10.0f),
        new B(-303.5f, 2510.4f, 69.7f, 17.6f, 17.3f, 10.0f),
        new B(-312.1f, 2518.3f, 22.5f, 14.6f, 12.0f, 10.0f),
        new B(-364.2f, 2518.6f, 32.6f, 9.1f, 6.2f, 10.0f),
        new B(-334.2f, 2522.1f, -41.5f, 21.5f, 17.6f, 10.0f),
        new B(-316.5f, 2529.6f, 72.1f, 18.4f, 17.8f, 10.0f),
        new B(-325.3f, 2539.0f, 5.8f, 15.9f, 15.2f, 10.0f),
        new B(-325.0f, 2687.0f, 30.2f, 35.3f, 23.4f, 10.0f),
        new B(-334.9f, 2714.0f, 23.6f, 33.2f, 17.5f, 10.0f),
        new B(-381.4f, 2716.9f, -46.5f, 35.3f, 23.9f, 10.0f),
        new B(-348.7f, 2732.2f, 25.8f, 37.1f, 32.7f, 10.0f),
        new B(-364.6f, 2737.4f, 35.0f, 17.0f, 9.5f, 10.0f),
        new B(-365.7f, 2755.8f, 16.5f, 46.3f, 37.3f, 10.0f),
        new B(-469.9f, 2843.5f, -65.6f, 26.6f, 22.5f, 10.0f),
        new B(-782.4f, 3158.1f, 70.4f, 26.9f, 15.8f, 10.0f),
        new B(-791.1f, 3174.3f, -18.7f, 25.1f, 12.2f, 10.0f),
        new B(-813.2f, 3195.9f, -82.3f, 28.5f, 16.5f, 10.0f),
        new B(-826.7f, 3509.7f, 70.8f, 61.7f, 61.0f, 10.0f),
        new B(-861.2f, 3546.5f, -72.5f, 32.6f, 11.4f, 10.0f),
        new B(-1043.9f, 3583.7f, 30.3f, 35.2f, 30.0f, 10.0f),
        new B(-1041.2f, 3620.3f, -55.8f, 26.8f, 17.1f, 10.0f),
        new B(-1070.0f, 3630.1f, 10.4f, 21.4f, 12.1f, 10.0f),
        new B(-990.9f, 3661.2f, 32.8f, 26.1f, 15.8f, 10.0f),
        new B(-1086.6f, 3670.3f, 21.5f, 25.3f, 10.9f, 10.0f),
        new B(-1065.3f, 3672.7f, 36.9f, 16.6f, 10.3f, 10.0f),
        new B(-1004.5f, 3679.2f, 54.6f, 23.8f, 13.5f, 10.0f),
        new B(-1071.0f, 3685.1f, -68.5f, 17.2f, 14.9f, 10.0f),
        new B(-1019.5f, 3696.7f, -55.3f, 29.7f, 20.2f, 10.0f),
        new B(-1061.4f, 3885.2f, -7.2f, 29.6f, 28.9f, 10.0f),
        new B(-1097.1f, 3889.8f, -74.9f, 27.7f, 21.0f, 10.0f),
        new B(-1079.1f, 3890.6f, 88.0f, 25.1f, 22.2f, 10.0f),
        new B(-1132.1f, 3920.4f, -76.8f, 24.8f, 5.5f, 10.0f),
        new B(-1111.1f, 3923.8f, -82.6f, 10.7f, 7.4f, 10.0f),
        new B(-1078.8f, 3925.8f, 77.7f, 20.8f, 12.9f, 10.0f),
        new B(-1086.2f, 3928.6f, 79.0f, 10.7f, 8.9f, 10.0f),
        new B(-1092.9f, 3936.0f, -84.5f, 10.4f, 4.8f, 10.0f),
        new B(-1116.8f, 3951.5f, -83.5f, 9.7f, 6.4f, 10.0f),
        new B(-1091.5f, 3970.1f, -67.9f, 23.7f, 12.5f, 10.0f),
        new B(-1107.9f, 3980.4f, 60.0f, 8.2f, 6.6f, 10.0f),
        new B(-1124.1f, 3980.8f, 29.2f, 12.7f, 10.0f, 10.0f),
        new B(-1135.6f, 4057.3f, -55.0f, 34.8f, 30.9f, 10.0f),
        new B(-1112.5f, 4064.5f, -56.0f, 28.1f, 30.7f, 10.0f),
        new B(-1154.8f, 4103.7f, 66.5f, 8.1f, 8.1f, 10.0f),
        new B(-1161.1f, 4177.3f, -3.1f, 23.9f, 17.1f, 10.0f),
        new B(-1259.7f, 4203.5f, 81.3f, 13.7f, 13.0f, 10.0f),
        new B(-1193.6f, 4237.1f, -88.5f, 17.1f, 11.9f, 10.0f),
    };

    // Off tonight by his instruction: the lineside blocks are built from the map but not placed.
    public static bool placeBlocks = false;

    static Material wallBeige, wallCream, roofGrey, pylonSteel, shedWall, shedRoof, signalBlack;
    static Material workshopBlue, workshopDark, fenceSteel;
    static Texture2D wallWindows;

    public static void Build(Transform parent)
    {
        var root = new GameObject("Lineside structures");
        root.transform.SetParent(parent, false);

        wallBeige = Plain(new Color(0.78f, 0.72f, 0.60f), 0.06f);
        wallCream = Plain(new Color(0.84f, 0.81f, 0.72f), 0.06f);
        roofGrey = Plain(new Color(0.42f, 0.42f, 0.42f), 0.10f);
        pylonSteel = Plain(new Color(0.36f, 0.37f, 0.38f), 0.25f);
        shedWall = Plain(new Color(0.62f, 0.60f, 0.55f), 0.10f);
        shedRoof = Plain(new Color(0.48f, 0.47f, 0.45f), 0.30f);
        signalBlack = Plain(new Color(0.09f, 0.09f, 0.10f), 0.20f);
        workshopBlue = Plain(new Color(0.16f, 0.32f, 0.55f), 0.25f);
        workshopDark = Plain(new Color(0.05f, 0.06f, 0.08f), 0.05f);
        fenceSteel = Plain(new Color(0.30f, 0.31f, 0.32f), 0.30f);

        // A window grid on the walls, so the blocks read as buildings rather than as bare slabs.
        wallWindows = Resources.Load<Texture2D>("TrainUI/wall_windows");

        // He asked for the buildings to come out so the line can be finished: «مش محتاجين عمارات
        // دلوقتي». The map data and the whole build stay here, one switch away, and nothing is
        // placed while this is false.
        int built = 0;
        foreach (var b in placeBlocks ? Blocks : new B[0])
        {
            var rot = Quaternion.Euler(0f, -b.angle, 0f);
            var centre = new Vector3(b.x, b.height * 0.5f, b.z);
            var wall = new Material((built % 2 == 0) ? wallBeige : wallCream);
            wall.name = "lineside wall";
            if (wallWindows != null && wall.HasProperty("_BaseMap"))
            {
                wall.SetTexture("_BaseMap", wallWindows);
                wall.SetTextureScale("_BaseMap", new Vector2(Mathf.Max(1f, Mathf.Round(b.width / 6f)),
                                                            Mathf.Max(1f, Mathf.Round(b.height / 3f))));
                wall.SetColor("_BaseColor", Color.white);
            }
            Box(root.transform, centre, new Vector3(b.width, b.height, b.depth), rot, wall);
            Box(root.transform, centre + Vector3.up * (b.height * 0.5f + 0.25f),
                new Vector3(b.width + 0.6f, 0.5f, b.depth + 0.6f), rot, roofGrey);
            built++;
        }

        Pylons(root.transform);
        Shed(root.transform);
        DieselWorkshop(root.transform);
        // The platforms are built by HadraStation, with their coping, edge line and furniture.
        // The signal posts that used to stand here are gone: every signal on the line is now a head
        // with three aspects, driven by the block the train is in. See Signals.cs.
        var signalling = new GameObject("Signals");
        signalling.transform.SetParent(root.transform, false);
        signalling.AddComponent<Signals>();
        // The station and the workshops as the reference video has them: the cutting bank and the
        // road above it on the left, the weedy yard and the sidings on the right, the blue workshop
        // shed with its arched opening, the signal gantry, the concrete mast and the city behind.
        HadraStation.Build(root.transform);
        PointMachines(root.transform);

        Debug.Log("[LINESIDE] built " + built + " lineside blocks from the map, stadium pylons at "
                  + "692 m, the barrel roofed shed and the signal posts");
    }

    // Four floodlight masts at the stadium the map has 120 m off the line.
    //
    // They were a 42 m post with a slab on top, which read as a lamp post with a grey box, not as
    // the floodlight array he filmed. These are open framed: four legs that taper from a wide base
    // to a narrow head, tied every seven metres, with a bank of lamps in a grid on the head.
    static void Pylons(Transform parent)
    {
        var centre = new Vector3(-148.7f, 0f, 692.4f);
        var lamp = Plain(new Color(0.96f, 0.97f, 0.93f), 0.60f);
        lamp.name = "floodlight lamp";
        lamp.EnableKeyword("_EMISSION");
        lamp.SetColor("_EmissionColor", new Color(0.55f, 0.56f, 0.52f));
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI * 0.5f + 0.4f;
            var at = centre + new Vector3(Mathf.Cos(a) * 62f, 0f, Mathf.Sin(a) * 62f);
            var face = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);

            // Four legs, wide at the base and close at the head.
            for (int leg = 0; leg < 4; leg++)
            {
                float sx = (leg == 0 || leg == 3) ? -1f : 1f;
                float sz = (leg < 2) ? -1f : 1f;
                var from = at + new Vector3(sx * 2.4f, 0f, sz * 2.4f);
                var to = at + new Vector3(sx * 0.8f, 38f, sz * 0.8f);
                var dir = to - from;
                Box(parent, (from + to) * 0.5f, new Vector3(0.32f, dir.magnitude, 0.32f),
                    Quaternion.FromToRotation(Vector3.up, dir.normalized), pylonSteel);
            }
            // Ties across the legs, so it reads as an open frame rather than four poles.
            for (float h = 6f; h < 38f; h += 8f)
            {
                float spread = Mathf.Lerp(2.4f, 0.8f, h / 38f);
                Box(parent, at + Vector3.up * h + new Vector3(0f, 0f, -spread), new Vector3(spread * 2f, 0.22f, 0.22f), face, pylonSteel);
                Box(parent, at + Vector3.up * h + new Vector3(0f, 0f, spread), new Vector3(spread * 2f, 0.22f, 0.22f), face, pylonSteel);
                Box(parent, at + Vector3.up * h + new Vector3(-spread, 0f, 0f), new Vector3(0.22f, 0.22f, spread * 2f), face, pylonSteel);
                Box(parent, at + Vector3.up * h + new Vector3(spread, 0f, 0f), new Vector3(0.22f, 0.22f, spread * 2f), face, pylonSteel);
            }
            // The head: a frame carrying a bank of lamps, angled at the pitch.
            var head = at + Vector3.up * 41f;
            Box(parent, head + new Vector3(0f, 3.4f, 0f), new Vector3(11f, 0.4f, 0.6f), face, pylonSteel);
            Box(parent, head - new Vector3(0f, 3.4f, 0f), new Vector3(11f, 0.4f, 0.6f), face, pylonSteel);
            for (int cx = 0; cx < 6; cx++)
            {
                var col = head + face * new Vector3(-4.5f + cx * 1.8f, 0f, 0f);
                Box(parent, col + new Vector3(0f, 3.4f, 0f), new Vector3(0.3f, 6.8f, 0.4f), face, pylonSteel);
                for (int cy = 0; cy < 3; cy++)
                    Box(parent, col + face * new Vector3(0f, -2.2f + cy * 2.2f, -0.3f),
                        new Vector3(1.5f, 1.3f, 0.35f), face, lamp);
            }
        }
    }

    // The barrel roofed workshop beside the line, placed from his video rather than from the map:
    // on the stadium side of the line at 692 m along it, 80 m out, with the stadium's four masts
    // rising behind its roof, a wide open green field between it and the track, and a black signal
    // post just in front of it. The map's only industrial cluster is 581 m off the line and is not
    // this building. Its near end carries the two arches the video shows, which is what makes it
    // read as a railway building rather than a warehouse.
    static void Shed(Transform parent)
    {
        var at = new Vector3(-97f, 0f, 695.3f);
        var rot = Quaternion.Euler(0f, 3.8f, 0f);
        Box(parent, at + Vector3.up * 4.2f, new Vector3(20f, 8.4f, 78f), rot, shedWall);

        var roof = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        roof.name = "barrel roof";
        roof.transform.SetParent(parent, false);
        roof.transform.position = at + Vector3.up * 8.4f;
        roof.transform.rotation = rot * Quaternion.Euler(90f, 0f, 0f);
        roof.transform.localScale = new Vector3(21f, 39f, 21f);
        var collider = roof.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        roof.GetComponent<Renderer>().sharedMaterial = shedRoof;

        // The two arches on the near end.
        for (int i = -1; i <= 1; i += 2)
        {
            var arch = new Vector3(i * 4.2f, 3.4f, -39.6f);
            Box(parent, at + rot * arch, new Vector3(6.2f, 6.8f, 1.2f), rot, shedWall);
            var top = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            top.name = "arch head";
            top.transform.SetParent(parent, false);
            top.transform.position = at + rot * new Vector3(i * 4.2f, 6.8f, -39.6f);
            top.transform.rotation = rot * Quaternion.Euler(0f, 0f, 90f);
            top.transform.localScale = new Vector3(3.1f, 0.6f, 3.1f);
            var c2 = top.GetComponent<Collider>();
            if (c2 != null) Object.DestroyImmediate(c2);
            top.GetComponent<Renderer>().sharedMaterial = shedRoof;
        }
    }

    // Al-Hadra as he specified it: two platforms, one either side of the running pair, one for each
    // direction, with benches on them and nothing else. No shelter building.
    static void AlHadraPlatforms(Transform parent)
    {
        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;
        var deck = Plain(new Color(0.66f, 0.63f, 0.57f), 0.10f);
        var bench = Plain(new Color(0.30f, 0.24f, 0.18f), 0.15f);

        // Between the two ramps of the yard, not across them: the sidings fan out to nine metres
        // and close back, and a platform laid where that fan is happening is a platform the train
        // drives through.
        for (float s = 2400f; s < 2490f; s += 12f)
        {
            float heading = AlexandriaPath.Heading(s + 6f);
            var rot = Quaternion.Euler(0f, heading, 0f);
            var across = rot * Vector3.right;
            var p = AlexandriaPath.At(s + 6f, 0f, 0f);
            var centre = new Vector3(p.x + offsetX, 0f, p.z + offsetZ);
            for (int side = -1; side <= 1; side += 2)
            {
                var at = centre + across * (4.4f * side);
                Box(parent, at + Vector3.up * 0.55f, new Vector3(3.6f, 1.1f, 12.2f), rot, deck);
                if (((int)(s / 12f)) % 3 == 0)
                    Box(parent, at + Vector3.up * 1.6f, new Vector3(0.6f, 0.5f, 1.8f), rot, bench);
            }
        }
    }

    // The diesel workshop he asked for by name: the blue train shed on the right-hand side of the
    // tracks before Al-Hadra, that trains go inside and under, with a fence along the main line
    // between it and the passing train.
    //
    // The map puts a railway turntable 58 m off the line at 2,070 m along it, on the right-hand side
    // and before Al-Hadra at 2,452 m - which is exactly where he described the workshop. A turntable
    // is a locomotive depot, so the workshop is built beside it rather than at a position chosen by
    // hand, and the map is what put it there.
    static void DieselWorkshop(Transform parent)
    {
        var at = new Vector3(53.3f, 0f, 2075.4f);
        var rot = Quaternion.Euler(0f, -30f, 0f);

        // The shed itself is built by HadraStation, at this same mapped position, with the arched
        // opening the reference video shows. What stays here is the fence along the main line, which
        // is what he asked for by name: the shed between the yard and the passing train.

        // The fence between the workshop and the main line: posts and two rails, running the length
        // of the shed on the line side.
        for (int i = -12; i <= 12; i++)
        {
            var p = at + rot * new Vector3(0f, 0f, i * 8f) - rot * Vector3.right * 17f;
            Box(parent, p + Vector3.up * 1.1f, new Vector3(0.16f, 2.2f, 0.16f), rot, fenceSteel);
            Box(parent, p + Vector3.up * 1.9f, new Vector3(0.08f, 0.10f, 8f), rot, fenceSteel);
            Box(parent, p + Vector3.up * 1.0f, new Vector3(0.08f, 0.10f, 8f), rot, fenceSteel);
        }
    }

    // Signal posts down the line, on the left of the direction of travel, which is what the video
    // shows. The map has no signals on this corridor at all, so these are placed by judgment at the
    // throats and said to be judgment.
    static void Signals(Transform parent)
    {
        float[] at = { 880f, 1040f, 1790f, 2560f, 3060f, 4320f };
        foreach (var s in at)
        {
            var p = AlexandriaPath.At(s, 0f, 0f);
            var origin = AlexandriaPath.At(300f, 0f, 0f);
            var pos = new Vector3(p.x + (8.55f - origin.x), 0f, p.z + (300f - origin.z));
            float heading = AlexandriaPath.Heading(s);
            var rot = Quaternion.Euler(0f, heading, 0f);
            var across = rot * Vector3.right;
            var foot = pos - across * 6.5f;
            Box(parent, foot + Vector3.up * 3.2f, new Vector3(0.22f, 6.4f, 0.22f), rot, signalBlack);
            Box(parent, foot + Vector3.up * 6.6f, new Vector3(0.55f, 1.5f, 0.4f), rot, signalBlack);
        }
    }

    // The point machines beside the turnouts: his photographs show a grey box with a red lid on the
    // ground next to the points, with the rods running out to the rail. Two at the yard turnout and
    // one at the station throat, on the ground beside the road they throw.
    static void PointMachines(Transform parent)
    {
        var body = Plain(new Color(0.55f, 0.56f, 0.58f), 0.25f);
        var lid = Plain(new Color(0.52f, 0.11f, 0.09f), 0.30f);
        var rod = Plain(new Color(0.30f, 0.28f, 0.26f), 0.35f);
        foreach (var spot in new[] { 4762f, 4820f, 4920f })
        {
            var origin = AlexandriaPath.At(300f, 0f, 0f);
            float offsetX = 8.55f - origin.x;
            float offsetZ = 300f - origin.z;
            var p = AlexandriaPath.At(spot, 0f, 0f);
            float heading = AlexandriaPath.Heading(spot);
            var rot = Quaternion.Euler(0f, heading, 0f);
            var across = rot * Vector3.right;
            float bank = AlexandriaPath.RailLift(spot);
            var foot = new Vector3(p.x + offsetX, bank, p.z + offsetZ) + across * 4.3f;
            Box(parent, foot + Vector3.up * 0.32f, new Vector3(1.15f, 0.62f, 0.75f), rot, body);
            Box(parent, foot + Vector3.up * 0.66f, new Vector3(1.20f, 0.10f, 0.80f), rot, lid);
            for (int i = -1; i <= 1; i += 2)
                Box(parent, foot - across * 0.95f + Vector3.up * 0.12f + rot * Vector3.forward * (i * 0.22f),
                    new Vector3(1.5f, 0.07f, 0.07f), rot, rod);
        }
        Debug.Log("[LINESIDE] three point machines beside the yard turnouts, grey body and red lid");
    }

    static void Box(Transform parent, Vector3 centre, Vector3 size, Quaternion rot, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "lineside";
        go.transform.SetParent(parent, false);
        go.transform.position = centre;
        go.transform.rotation = rot;
        go.transform.localScale = size;
        var collider = go.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        go.GetComponent<Renderer>().sharedMaterial = material;
    }

    static Material Plain(Color colour, float smoothness)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        material.SetColor("_BaseColor", colour);
        material.SetColor("_Color", colour);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", 0f);
        return material;
    }
}
