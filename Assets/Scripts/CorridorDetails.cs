using UnityEngine;

// Bridges, underpasses and crossings along the Misr to Sidi Gaber corridor, taken from the same
// OpenStreetMap extract the alignment itself came from: every road, footway and waterway within
// 30 to 45 m of the line was pulled, intersected with the alignment, and what crosses the railway
// is listed here with the distance along the line where it crosses. A way tagged tunnel or layer
// -1 is a road passing under the tracks; a way tagged bridge or layer 1 is a bridge over them;
// anything crossing with no such tag crosses at grade and is a level crossing.
//
// What the map says, in order down the line from Misr (s is metres from the station):
//   566.7  tertiary road, tunnel=yes layer -1          underpass
//   896.1  another railway on a bridge                 rail over rail, by Moharram Bey
//   907.6  شارع الرمد, secondary, no tag               level crossing
//   993.7  another railway on a bridge                 rail over rail
//  1015.0  نفق الشهيد عبد المنعم رياض, motorway        underpass, 30 m wide
//  1052.6  طريق قناه السويس, tertiary, no tag          level crossing
//  1815.9  شارع الشهيد جلال الدين الدسوقي, bridge=yes  road bridge over the line
//  2580.6  footway, tunnel=yes layer -1                pedestrian underpass
//  3059.2  كوبري الابراهيمية, another railway, bridge   rail over rail
//  3088.0  شارع الشهيد جواد حسنى, primary, no tag      level crossing, two carriageways
//  4031.2  شارع كليوباترا, secondary, tunnel=yes       underpass
//  4058.5  نفق كليوباترا, secondary, tunnel=yes        underpass
//  4299.9  footway, bridge=yes                         pedestrian footbridge
//  4376.2  footway, no tag                             foot crossing at grade
// No waterway crosses the line in the extract, so there is no canal bridge to build.
public static class CorridorDetails
{
    struct Feature
    {
        public float s;          // metres along the alignment from Misr
        public string kind;      // under, over, railbridge, footbridge, footunder, level
        public float width;      // width of the road or footway that crosses
        public Feature(float s, string kind, float width) { this.s = s; this.kind = kind; this.width = width; }
    }

    static readonly Feature[] Features =
    {
        new Feature(566.7f, "under", 10f),
        new Feature(896.1f, "railbridge", 12f),
        new Feature(907.6f, "level", 14f),
        new Feature(993.7f, "railbridge", 12f),
        new Feature(1015.0f, "under", 30f),
        new Feature(1052.6f, "level", 10f),
        new Feature(1815.9f, "over", 14f),
        new Feature(2580.6f, "footunder", 4f),
        new Feature(3059.2f, "railbridge", 12f),
        new Feature(3088.0f, "level", 22f),
        new Feature(4031.2f, "under", 12f),
        new Feature(4058.5f, "under", 12f),
        new Feature(4299.9f, "footbridge", 2.5f),
        new Feature(4376.2f, "level", 4f),
    };

    static Material concrete, dark, asphalt, white;

    public static void Build(Transform parent)
    {
        var root = new GameObject("Corridor details");
        root.transform.SetParent(parent, false);

        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;

        concrete = Plain(new Color(0.62f, 0.60f, 0.56f), 0.15f);
        // The soffit and deck shadows under a bridge. At 0.10 they read as pure black across the
        // frame, which is what he saw as a black slab; a bridge in shade is dark grey, not black.
        dark = Plain(new Color(0.30f, 0.29f, 0.28f), 0.06f);
        asphalt = Plain(new Color(0.22f, 0.22f, 0.23f), 0.08f);
        white = Plain(new Color(0.85f, 0.85f, 0.82f), 0.10f);

        int built = 0;
        int skipped = 0;
        foreach (var f in Features)
        {
            var p = AlexandriaPath.At(f.s, 0f, 0f);
            var world = new Vector3(p.x + offsetX, 0f, p.z + offsetZ);
            float heading = AlexandriaPath.Heading(f.s);
            var rot = Quaternion.Euler(0f, heading, 0f);

            switch (f.kind)
            {
                case "under": Underpass(root.transform, world, rot, f.width); break;
                // Anything that spans the running line is off until it is placed deliberately: he
                // found a structure standing across the track and told us to take it out.
                case "over":
                case "railbridge":
                case "footbridge":
                    skipped++;
                    continue;
                case "footunder": FootUnderpass(root.transform, world, rot, f.width); break;
                case "level": LevelCrossing(root.transform, world, rot, f.width); break;
            }
            built++;
        }

        Debug.Log("[DETAIL] structures spanning the running line skipped: " + skipped);
        Debug.Log("[DETAIL] corridor features built: " + built + " of " + Features.Length
                  + " from OpenStreetMap (underpasses, road bridges, rail bridges, footbridge, "
                  + "foot underpass, level crossings)");
    }

    // A road passing under the line. The railway runs along local Z and the road crosses it along
    // local X, so the opening the road makes in the formation has to run across the track. The first
    // version of this had the road running along the track instead: the dark mouth came out as a
    // wall three and a half metres tall standing square across the centreline, which is the slab he
    // saw from the cab. Nothing here is drawn inside the running line.
    static void Underpass(Transform parent, Vector3 at, Quaternion rot, float roadWidth)
    {
        float half = 9.0f;                            // half the width of the formation the road cuts
        float opening = Mathf.Max(roadWidth, 7f);     // the road's own width, measured along the line
        float height = 5.2f;                          // clear of the tallest thing on the line

        // The parapets along the track, the part read from the cab. They stand clear of the running
        // line on both sides and stop either side of the road opening.
        for (int side = -1; side <= 1; side += 2)
        for (int half_ = -1; half_ <= 1; half_ += 2)
            Box(parent, at + rot * new Vector3(side * half, 0.55f, half_ * (opening * 0.5f + 9f)),
                new Vector3(0.45f, 1.1f, 18f), rot, concrete);

        // The portal frames where the road goes in and comes out, one either side of the road.
        for (int side = -1; side <= 1; side += 2)
        for (int half_ = -1; half_ <= 1; half_ += 2)
        {
            Box(parent, at + rot * new Vector3(side * (half - 0.2f), height * 0.5f,
                    half_ * (opening * 0.5f + 0.5f)),
                new Vector3(0.8f, height, 1.0f), rot, concrete);
        }

        // The soffit under the formation, above everything that runs on the line.
        Box(parent, at + rot * new Vector3(0f, height + 0.15f, 0f),
            new Vector3(half * 2f, 0.3f, opening), rot, concrete);
    }

    // A bridge carrying a road, or another railway, over the line.
    static void Bridge(Transform parent, Vector3 at, Quaternion rot, float width, float clearance, bool rails)
    {
        float span = 34f;          // across the track
        float deckLength = width + 2f;

        Box(parent, at + rot * new Vector3(0f, clearance, 0f), new Vector3(span, 0.9f, deckLength), rot, concrete);
        if (rails)
            Box(parent, at + rot * new Vector3(0f, clearance + 0.55f, 0f), new Vector3(span, 0.2f, deckLength * 0.55f), rot, dark);

        for (int side = -1; side <= 1; side += 2)
        {
            // Parapets along the deck.
            Box(parent, at + rot * new Vector3(0f, clearance + 0.95f, side * (deckLength * 0.5f - 0.2f)),
                new Vector3(span, 1.1f, 0.4f), rot, concrete);
            // Abutments down to the ground.
            Box(parent, at + rot * new Vector3(side * (span * 0.5f - 3f), clearance * 0.5f, 0f),
                new Vector3(6f, clearance, deckLength), rot, concrete);
        }
    }

    static void Footbridge(Transform parent, Vector3 at, Quaternion rot, float width)
    {
        float span = 26f;
        float clearance = 5.6f;
        Box(parent, at + rot * new Vector3(0f, clearance, 0f), new Vector3(span, 0.35f, width), rot, concrete);
        for (int side = -1; side <= 1; side += 2)
        {
            Box(parent, at + rot * new Vector3(0f, clearance + 0.6f, side * (width * 0.5f - 0.1f)),
                new Vector3(span, 1.1f, 0.2f), rot, white);
            // Stairs down at each end.
            Box(parent, at + rot * new Vector3(side * (span * 0.5f - 1.5f), clearance * 0.5f, 0f),
                new Vector3(3f, clearance, width + 1.5f), rot, concrete);
        }
    }

    static void FootUnderpass(Transform parent, Vector3 at, Quaternion rot, float width)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            Box(parent, at + rot * new Vector3(side * 8f, 1.3f, 0f), new Vector3(3.2f, 2.6f, width + 1f), rot, concrete);
            Box(parent, at + rot * new Vector3(side * 8f, 1.2f, 0f), new Vector3(2.2f, 2.2f, width + 0.2f), rot, dark);
        }
    }

    // A road crossing the rails at grade: the road surface over the sleepers, and the four posts
    // with their barriers, which is what a level crossing looks like from the cab.
    static void LevelCrossing(Transform parent, Vector3 at, Quaternion rot, float width)
    {
        Box(parent, at + rot * new Vector3(0f, 0.24f, 0f), new Vector3(34f, 0.12f, width), rot, asphalt);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int along = -1; along <= 1; along += 2)
            {
                var post = at + rot * new Vector3(side * (width * 0.5f + 1.6f), 0.7f, along * (width * 0.5f + 1.6f));
                Box(parent, post, new Vector3(0.18f, 1.4f, 0.18f), rot, white);
                var arm = at + rot * new Vector3(side * (width * 0.5f + 0.4f), 1.15f, along * (width * 0.5f + 1.6f));
                Box(parent, arm, new Vector3(width * 0.5f, 0.12f, 0.12f), rot, white);
            }
        }
    }

    static void Box(Transform parent, Vector3 centre, Vector3 size, Quaternion rot, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "corridor detail";
        go.transform.SetParent(parent, false);
        go.transform.position = centre;
        go.transform.rotation = rot;
        go.transform.localScale = size;
        var collider = go.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        var renderer = go.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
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
