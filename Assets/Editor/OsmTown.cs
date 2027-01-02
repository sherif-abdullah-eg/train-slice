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

        walls.Build(root, "osm town walls a", wallA, false);
        wallsB.Build(root, "osm town walls b", wallB, false);
        wallsC.Build(root, "osm town walls c", wallC, false);
        wallsD.Build(root, "osm town walls d", wallD, false);
        roofs.Build(root, "osm town roofs", roofMat, false);
        roads.Build(root, "osm town roads", roadMat, false);
        Debug.Log("[TOWN] buildings " + placed + ", road segments " + segments);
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
