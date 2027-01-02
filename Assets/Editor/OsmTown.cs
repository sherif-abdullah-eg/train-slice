using UnityEngine;

// The town around the station, built from OpenStreetMap at its real positions.
//
// The numbers come from tools/osm_town.py: 718 buildings and 4,610 road segments within about a
// kilometre of Alexandria Misr, projected into the scene's metres from the station's own OSM point and
// rotated onto the bearing to Sidi Gaber. Buildings are boxes with a flat roof and the height the OSM
// tags give (or a storey count, or a plausible block if there are none); roads are ribbons of the width
// their class carries. Nothing here is invented: a building is where OSM says a building is.
//
// Data (c) OpenStreetMap contributors, ODbL 1.0.
public static class OsmTown
{
    public static void Build(Transform root)
    {
        var walls = new FarmScene.Buf();
        var wallsB = new FarmScene.Buf();
        var wallsC = new FarmScene.Buf();
        var wallsD = new FarmScene.Buf();
        var roofs = new FarmScene.Buf();
        var roofStuff = new FarmScene.Buf();
        var roads = new FarmScene.Buf();

        var b = OsmTownData.Buildings;
        int placed = 0;
        for (int i = 0; i + 5 < b.Length; i += 6)
        {
            float cx = b[i], cz = b[i + 1], w = b[i + 2], d = b[i + 3], angle = b[i + 4], h = b[i + 5];
            var rot = Quaternion.Euler(0f, angle, 0f);
            var centre = new Vector3(cx, h * 0.5f, cz);
            var size = new Vector3(w, h, d);
            switch (placed & 3)
            {
                case 0: walls.Box(centre, size, rot); break;
                case 1: wallsB.Box(centre, size, rot); break;
                case 2: wallsC.Box(centre, size, rot); break;
                default: wallsD.Box(centre, size, rot); break;
            }
            // a flat roof with a lip, which is what these blocks have: concrete slab, water tanks on top
            roofs.Box(new Vector3(cx, h + 0.18f, cz), new Vector3(w + 0.5f, 0.36f, d + 0.5f), rot);
            RoofFurniture(roofStuff, cx, cz, w, d, h, rot, placed);
            placed++;
        }

        var r = OsmTownData.Roads;
        int segments = 0;
        for (int i = 0; i + 4 < r.Length; i += 5)
        {
            float x1 = r[i], z1 = r[i + 1], x2 = r[i + 2], z2 = r[i + 3], width = r[i + 4];
            float dx = x2 - x1, dz = z2 - z1;
            float length = Mathf.Sqrt(dx * dx + dz * dz);
            if (length < 0.1f) continue;
            float px = -dz / length * width * 0.5f;
            float pz = dx / length * width * 0.5f;
            const float y = 0.08f;
            roads.Quad(new Vector3(x1 + px, y, z1 + pz), new Vector3(x1 - px, y, z1 - pz),
                       new Vector3(x2 - px, y, z2 - pz), new Vector3(x2 + px, y, z2 + pz),
                       new Vector2(1f, 1f), null, false, Vector3.up);
            segments++;
        }

        // Facades, not flat plaster. The four tiles are single cells cut out of the Egyptian apartment
        // facade atlas: a window, a balcony, an air-conditioning unit, a satellite dish. One tile is one
        // bay by one storey, which is 3.5 m by 3.0 m on these blocks, so the wall UVs (which are in
        // metres) are scaled to that and every building gets windows at the right size.
        var wallA = Facade("town facade 1", "Assets/Textures/town/facade_tile_1.png");
        var wallB = Facade("town facade 2", "Assets/Textures/town/facade_tile_2.png");
        var wallC = Facade("town facade 3", "Assets/Textures/town/facade_tile_3.png");
        var wallD = Facade("town facade 4", "Assets/Textures/town/facade_tile_4.png");
        var roofMat = Surface("town roof", null, new Color(0.62f, 0.60f, 0.56f), Vector2.one);
        var roadMat = Surface("town asphalt", null, new Color(0.20f, 0.20f, 0.21f), Vector2.one);

        BuildGround(root);

        walls.Build(root, "osm town walls a", wallA, false);
        wallsB.Build(root, "osm town walls b", wallB, false);
        wallsC.Build(root, "osm town walls c", wallC, false);
        wallsD.Build(root, "osm town walls d", wallD, false);
        roofs.Build(root, "osm town roofs", roofMat, false);
        roofStuff.Build(root, "osm town roof tanks", Surface("town roof tanks", null,
            new Color(0.30f, 0.29f, 0.27f), Vector2.one), false);
        roads.Build(root, "osm town roads", roadMat, false);
        Debug.Log("[TOWN] buildings " + placed + ", road segments " + segments);
    }

    // What stands on an Egyptian block's roof: the black water tanks every building has, and a
    // stair bulkhead where the stairs come up. From a camera 100 m over the district a field of
    // bare slabs reads as cardboard, and this is the cheapest thing that makes it read as a city.
    // The numbers are seeded off the building's index, so the same building always gets the same
    // tanks and the frames stay comparable.
    static void RoofFurniture(FarmScene.Buf buf, float cx, float cz, float w, float d, float h,
                              Quaternion rot, int seed)
    {
        uint state = (uint)(seed * 2654435761u) | 1u;
        float Next() { state = state * 1664525u + 1013904223u; return (state >> 8) / 16777216f; }

        float roof = h + 0.36f;
        // the stair bulkhead: a third of the blocks have one, against one long side
        if (Next() < 0.45f && w > 7f && d > 7f)
        {
            float bw = 2.6f + Next() * 1.6f, bd = 2.2f + Next() * 1.2f, bh = 2.2f + Next() * 0.8f;
            float ox = (Next() - 0.5f) * (w - bw - 1.2f);
            float oz = (d * 0.5f - bd * 0.5f - 0.9f) * (Next() < 0.5f ? -1f : 1f);
            buf.Box(new Vector3(cx, roof + bh * 0.5f, cz) + rot * new Vector3(ox, 0f, oz),
                    new Vector3(bw, bh, bd), rot);
        }

        // one to three tanks, standing anywhere on the slab
        int tanks = 1 + (int)(Next() * 3f);
        for (int t = 0; t < tanks; t++)
        {
            if (w < 5f || d < 5f) break;
            float ox = (Next() - 0.5f) * (w - 2.4f);
            float oz = (Next() - 0.5f) * (d - 2.4f);
            float r = 0.55f + Next() * 0.35f, tall = 0.9f + Next() * 0.6f;
            Cylinder(buf, new Vector3(cx, roof, cz) + rot * new Vector3(ox, 0f, oz), r, tall, rot, 8);
        }
    }

    // A tank: an eight-sided drum, since the box builder has no round parts and a drum reads as a
    // drum from the air where a box reads as another box.
    static void Cylinder(FarmScene.Buf buf, Vector3 foot, float radius, float height, Quaternion rot, int sides)
    {
        var ring = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides;
            ring[i] = rot * new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
        }
        var up = Vector3.up * height;
        for (int i = 0; i < sides; i++)
        {
            var a = ring[i];
            var b = ring[(i + 1) % sides];
            buf.Quad(foot + a, foot + b, foot + b + up, foot + a + up,
                     new Vector2(1f, 1f), null, false, Vector3.up);
        }
        // the lid, as a fan of triangles through the centre
        for (int i = 0; i < sides; i++)
        {
            var a = foot + ring[i] + up;
            var b = foot + ring[(i + 1) % sides] + up;
            buf.Quad(foot + up, a, b, foot + up, new Vector2(1f, 1f), null, false, Vector3.up);
        }
    }

    // What the ground between the buildings is. The order is the class code tools/osm_town.py writes:
    // built-up, meadow, park, sand, water, sports, parking, cemetery, industrial.
    static readonly Color[] GroundColours =
    {
        new Color(0.58f, 0.55f, 0.50f),   // 0  residential, commercial, the blocks themselves
        new Color(0.42f, 0.45f, 0.29f),   // 1  meadow, grass, farmland
        new Color(0.26f, 0.37f, 0.22f),   // 2  park, garden, wood
        new Color(0.78f, 0.72f, 0.57f),   // 3  sand
        new Color(0.19f, 0.29f, 0.33f),   // 4  water
        new Color(0.33f, 0.42f, 0.25f),   // 5  pitch, track, sports ground
        new Color(0.28f, 0.28f, 0.29f),   // 6  parking
        new Color(0.55f, 0.57f, 0.50f),   // 7  cemetery
        new Color(0.45f, 0.43f, 0.39f),   // 8  industrial, the railway yard
    };

    // OSM's land use, laid on the base ground as flat polygons. Without this the town is a set of
    // boxes standing on one flat colour, and a district reads as a field with buildings dropped on it.
    static void BuildGround(Transform root)
    {
        var points = OsmTownData.GroundPoints;
        var areas = OsmTownData.GroundAreas;
        var verts = new System.Collections.Generic.List<Vector3>[GroundColours.Length];
        var tris = new System.Collections.Generic.List<int>[GroundColours.Length];
        for (int i = 0; i < GroundColours.Length; i++)
        {
            verts[i] = new System.Collections.Generic.List<Vector3>();
            tris[i] = new System.Collections.Generic.List<int>();
        }

        int drawn = 0;
        for (int i = 0; i + 2 < areas.Length; i += 3)
        {
            int start = areas[i], count = areas[i + 1], cls = areas[i + 2];
            if (count < 3 || cls < 0 || cls >= GroundColours.Length) continue;
            if ((start + count) * 2 > points.Length) continue;
            var v = verts[cls];
            var t = tris[cls];
            int first = v.Count;
            // Each class sits a few millimetres above the one below it, so two overlapping areas do
            // not fight over the same depth.
            float y = -0.55f + cls * 0.004f;
            for (int k = 0; k < count; k++)
                v.Add(new Vector3(points[(start + k) * 2], y, points[(start + k) * 2 + 1]));
            for (int k = 1; k + 1 < count; k++)
            {
                t.Add(first); t.Add(first + k); t.Add(first + k + 1);
                // both windings: a ring can come out of OSM either way round, and a patch that
                // vanishes from one side is worse than a patch with a few spare triangles
                t.Add(first); t.Add(first + k + 1); t.Add(first + k);
            }
            drawn++;
        }

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        for (int cls = 0; cls < GroundColours.Length; cls++)
        {
            if (verts[cls].Count == 0) continue;
            var mesh = new Mesh { name = "ground " + cls };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts[cls]);
            mesh.SetTriangles(tris[cls], 0);
            var normals = new Vector3[verts[cls].Count];
            for (int k = 0; k < normals.Length; k++) normals[k] = Vector3.up;
            mesh.normals = normals;
            mesh.RecalculateBounds();

            var go = new GameObject("osm ground " + cls);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var material = new Material(shader) { name = "osm ground " + cls };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", GroundColours[cls]);
            material.color = GroundColours[cls];
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.1f);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
        Debug.Log("[TOWN] ground areas " + drawn + " in " + GroundColours.Length + " classes");
    }

    // One facade tile repeated once per bay and per storey.
    static Material Facade(string name, string texturePath)
    {
        const float bay = 3.5f, storey = 3.0f;
        return Surface(name, texturePath, Color.white, new Vector2(1f / bay, 1f / storey));
    }

    static Material Surface(string name, string texturePath, Color colour, Vector2 tiling)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = name };
        material.color = colour;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.15f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (!string.IsNullOrEmpty(texturePath))
        {
            var texture = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture != null)
            {
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
                material.mainTexture = texture;
                material.mainTextureScale = tiling;
                if (material.HasProperty("_BaseMap")) material.SetTextureScale("_BaseMap", tiling);
            }
        }
        return material;
    }
}
