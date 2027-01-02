using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// The first farm scene: a dirt road beside a canal at dawn, one wheat field, a mud-brick house, palms
// and a buffalo. Built as geometry here, lit and driven at runtime by FarmGame.
//
// It lives in its own scene in the same project as the train, which stays untouched: the pipeline,
// the materials and the quality work are shared, the scenes are not.
public static class FarmScene
{
    const string ScenePath = "Assets/Scenes/Farm.unity";

    // The layout, in metres. The road runs north-south with the canal to its west, the field to its
    // east, and the house at the far end of the field. Every number here is a place he can walk to.
    const float RoadX = -22f;
    const float CanalX = -42f;
    const float FieldWest = -13f, FieldEast = 52f;
    const float FieldSouth = -58f, FieldNorth = 42f;
    static readonly Vector3 HouseAt = new Vector3(16f, 0f, -46f);

    // The plot grid: the part of the farm he taps. Four by three to start, and it grows from here.
    const int GridCols = 4, GridRows = 3;
    const float GridCell = 3.6f;
    // The plots sit on the yard in front of the house, not out in the middle of the field: with the
    // grid inside the wheat, every camera angle is a wall of wheat with the farm behind it, and the
    // frame stops reading as his farm at all.
    static readonly Vector3 GridAt = new Vector3(14f, 0f, -30f);

    public static void Build()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var root = new GameObject("Farm (built by the game)").transform;
        var rng = new System.Random(20270101);
        FarmAssets.ImportSettings();

        // Real PBR sets instead of tinted colours: a photographic albedo with its own normal and
        // roughness, which is the difference between a surface and a shade.
        var groundMat = FarmAssets.Material("drygrass", new Vector2(90f, 90f), 0.5f);
        var roadMat = FarmAssets.Material("mud", new Vector2(18f, 18f), 0.6f);
        var soilMat = FarmAssets.Material("cracked", new Vector2(10f, 10f), 0.5f);
        var brickMat = FarmAssets.Material("mud", new Vector2(2f, 1.4f), 1.0f, new Color(1f, 0.86f, 0.70f));
        var roofMat = Plain(new Color(0.66f, 0.58f, 0.38f), 0.18f);   // reed and palm-thatch, not grass
        var timberMat = MaterialLibrary.Get("Timber", new Vector2(1f, 2f));
        var trunkMat = MaterialLibrary.Get("Timber", new Vector2(1f, 5f));
        // The fronds are the drawn frond card, not flat blades: seventeen thin quads around a point
        // read as a firework, and a palm crown is the first thing the eye judges in a delta frame.
        var frondCard = FarmAssets.Card("frond_a");
        // Water that is smooth enough to mirror the sky reads as a pale sheet, not as a canal:
        // the sky is brighter than the water, so the reflection wins. Rougher and darker.
        var waterMat = Plain(new Color(0.050f, 0.078f, 0.070f), 0.50f, 0.0f);
        var wheatMat = Plain(new Color(0.76f, 0.63f, 0.29f), 0.22f);
        var wheatPaleMat = Plain(new Color(0.82f, 0.74f, 0.44f), 0.20f);
        var canopyMat = Plain(new Color(0.66f, 0.54f, 0.24f), 0.16f);
        var paleCanopy = Plain(new Color(0.74f, 0.66f, 0.36f), 0.16f);
        var beastMat = Plain(new Color(0.20f, 0.185f, 0.175f), 0.24f);
        var darkMat = Plain(new Color(0.09f, 0.08f, 0.07f), 0.15f);
        var weedMat = Plain(new Color(0.22f, 0.26f, 0.13f), 0.12f);

        BuildTerrain(root);
        BuildGround(root, groundMat, soilMat);
        BuildRiver(root, waterMat, rng);
        BuildCanal(root, waterMat, soilMat, roadMat);
        BuildRoad(root, roadMat);
        BuildFields(root, soilMat);
        var cards = new[] { FarmAssets.Card("wheat_a"), FarmAssets.Card("wheat_b"), FarmAssets.Card("wheat_c") };
        FarmAssets.CardImportSettings();
        BuildWheat(root, cards, canopyMat, paleCanopy, rng);
        BuildHouse(root, brickMat, roofMat, timberMat, darkMat, rng);
        BuildPalms(root, trunkMat, frondCard, rng);
        BuildBuffalo(root, beastMat, darkMat);
        var grassCards = new[] { FarmAssets.Card("grass_a"), FarmAssets.Card("grass_b") };
        BuildWeeds(root, grassCards, rng);
        BuildDistantVillage(root, brickMat, roofMat, trunkMat, frondCard, rng);
        BuildLight();
        var sky = FarmAssets.Sky();
        if (sky != null) { RenderSettings.skybox = sky; Debug.Log("[FARM] HDRI dawn sky set"); }
        // the ready tag is bright gold on purpose: it is the one thing in the frame that changes when
        // a crop finishes, and straw on straw would not read from a high camera
        var markerMat = Plain(new Color(1.0f, 0.84f, 0.18f), 0.30f);
        BuildPlots(root, soilMat, cards, markerMat);
        BuildFarm(root);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[FARM] scene built at " + ScenePath
                  + ", renderers " + root.GetComponentsInChildren<Renderer>().Length
                  + ", bounds " + FieldWest + ".." + FieldEast + " m east, " + FieldSouth + ".." + FieldNorth + " m north");
    }

    // ---- the ground, the river and the canal ---------------------------------------------------

    // A real terrain, not a plane. The delta is flat, so the relief is gentle - a hand's depth of
    // undulation between the plots, a shallow rise towards the village - but it is relief, and the
    // ground is painted with three photographic layers instead of one tiled colour.
    static void BuildTerrain(Transform root)
    {
        const int res = 513;
        const float size = 700f;
        var data = new TerrainData();
        data.heightmapResolution = res;
        data.size = new Vector3(size, 10f, size);
        data.alphamapResolution = 512;

        var heights = new float[res, res];
        var rng = new System.Random(4242);
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float wx = -size * 0.5f + size * x / (res - 1);
                float wz = -size * 0.5f + size * y / (res - 1);
                // Flat where the road, the canal and the field are, so the geometry laid on top of it
                // sits on the ground instead of floating or sinking.
                float flat = 1f;
                if (wx > -52f && wx < -14f) flat = 0f;                       // road and canal corridor
                if (wx > -14f && wx < 54f && wz > -62f && wz < 46f) flat = 0f; // the field
                float ripple = (Mathf.PerlinNoise(wx * 0.035f + 3f, wz * 0.035f + 7f) - 0.5f) * 0.55f;
                float broad = (Mathf.PerlinNoise(wx * 0.006f, wz * 0.006f) - 0.5f) * 1.4f;
                heights[y, x] = Mathf.Max(0f, (0.02f + (ripple + broad) * 0.5f) * flat) / 10f;
            }
        }
        data.SetHeights(0, 0, heights);

        var grass = FarmAssets.Layer("drygrass", 14f, Color.white);
        var mud = FarmAssets.Layer("mud", 9f, Color.white);
        var cracked = FarmAssets.Layer("cracked", 7f, Color.white);
        data.terrainLayers = new[] { grass, mud, cracked };

        var maps = new float[data.alphamapResolution, data.alphamapResolution, 3];
        for (int y = 0; y < data.alphamapResolution; y++)
        {
            for (int x = 0; x < data.alphamapResolution; x++)
            {
                float wx = -size * 0.5f + size * x / (data.alphamapResolution - 1f);
                float wz = -size * 0.5f + size * y / (data.alphamapResolution - 1f);
                float mudW = 0f, crackedW = 0f;
                if (wx > -50f && wx < -16f) mudW = 1f;                              // the road corridor
                if (Mathf.Abs(wx - CanalX) < 7f) mudW = 1f;                          // the canal banks
                if (wx > FieldWest && wx < FieldEast && wz > FieldSouth && wz < FieldNorth) crackedW = 1f;
                float house = 1f - Mathf.Clamp01(Vector2.Distance(new Vector2(wx, wz), new Vector2(HouseAt.x, HouseAt.z)) / 22f);
                mudW = Mathf.Max(mudW, house);
                crackedW *= 1f - house;
                float grassW = Mathf.Max(0f, 1f - mudW - crackedW);
                maps[y, x, 0] = grassW;
                maps[y, x, 1] = mudW;
                maps[y, x, 2] = crackedW;
            }
        }
        data.SetAlphamaps(0, 0, maps);

        string path = "Assets/Scenes/FarmTerrain.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(data, path);

        var go = new GameObject("farm terrain");
        go.transform.SetParent(root, false);
        go.transform.position = new Vector3(-size * 0.5f, 0f, -size * 0.5f);
        var terrain = go.AddComponent<Terrain>();
        terrain.terrainData = data;
        // URP has its own terrain shader. Without it the terrain draws magenta, which is exactly what
        // the first real-asset build came back with.
        // A 700 m terrain casting its own shadow with the sun at 24 degrees puts the whole farm in
        // shade: the ground receives light and shade, it does not cast either.
        terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        terrain.drawInstanced = true;
        var terrainShader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
        if (terrainShader == null) terrainShader = Shader.Find("Nature/Terrain/Standard");
        if (terrainShader != null)
        {
            var terrainMaterial = new Material(terrainShader) { name = "farm terrain material" };
            terrain.materialTemplate = terrainMaterial;
        }
        else Debug.LogWarning("[FARM] no terrain shader found; the terrain will draw in its default material");
        var collider = go.AddComponent<TerrainCollider>();
        collider.terrainData = data;
        Debug.Log("[FARM] terrain built: " + size + " m, " + res + " height samples, 3 painted layers");
    }

    static void BuildGround(Transform root, Material ground, Material soil)
    {
        var buf = new Buf();
        // One wide plate of dry delta ground, then the field shelf a hand above it so the plots read
        // as worked land rather than a lawn.
        // The terrain covers the middle 700 m; this is the far ground beyond it, out to where the
        // haze takes over, so the horizon is not the edge of the terrain.
        buf.Quad(new Vector3(-1500f, -0.35f, -1500f), new Vector3(1500f, -0.35f, -1500f),
                 new Vector3(1500f, -0.35f, 1500f), new Vector3(-1500f, -0.35f, 1500f), new Vector2(1f, 1f));
        buf.Build(root, "farm ground", ground, false);

        var shelf = new Buf();
        shelf.Box(new Vector3((FieldWest + FieldEast) * 0.5f, 0.10f, (FieldSouth + FieldNorth) * 0.5f),
                  new Vector3(FieldEast - FieldWest, 0.22f, FieldNorth - FieldSouth), Quaternion.identity);
        shelf.Build(root, "field shelf", soil, false);
    }

    static void BuildRiver(Transform root, Material water, System.Random rng)
    {
        var buf = new Buf();
        buf.Quad(new Vector3(-320f, -0.75f, -320f), new Vector3(-96f, -0.75f, -320f),
                 new Vector3(-96f, -0.75f, 320f), new Vector3(-320f, -0.75f, 320f), new Vector2(1f, 1f));
        buf.Build(root, "the nile", water, false);

        // The far bank, so the water has an edge to meet instead of running to the horizon.
        var bank = new Buf();
        bank.Quad(new Vector3(-320f, 1.1f, -320f), new Vector3(-300f, 1.1f, -320f),
                  new Vector3(-300f, 1.1f, 320f), new Vector3(-320f, 1.1f, 320f), new Vector2(1f, 1f));
        bank.Build(root, "far bank", MaterialLibrary.Get("Ground", new Vector2(40f, 40f)), false);

        // Palms on the far bank: the Nile in the distance is a line of them, not empty ground.
        var far = new Buf();
        for (int i = 0; i < 26; i++)
        {
            float z = -300f + i * 24f + (float)rng.NextDouble() * 10f;
            float x = -302f - (float)rng.NextDouble() * 8f;
            float h = 7f + (float)rng.NextDouble() * 3f;
            far.Cylinder(new Vector3(x, h * 0.5f, z), 0.22f, h, Quaternion.identity, 6);
        }
        far.Build(root, "far bank palms", MaterialLibrary.Get("Timber", new Vector2(1f, 4f)));
    }

    static void BuildCanal(Transform root, Material water, Material soil, Material bank)
    {
        const float halfWidth = 3.6f, depth = 0.9f;
        var buf = new Buf();
        // Two banks and the water between them, running the length of the farm.
        buf.Quad(new Vector3(CanalX - halfWidth - 2.4f, 0.02f, -200f), new Vector3(CanalX - halfWidth, -depth, -200f),
                 new Vector3(CanalX - halfWidth, -depth, 200f), new Vector3(CanalX - halfWidth - 2.4f, 0.02f, 200f), new Vector2(1f, 1f));
        buf.Quad(new Vector3(CanalX + halfWidth, -depth, -200f), new Vector3(CanalX + halfWidth + 2.4f, 0.02f, -200f),
                 new Vector3(CanalX + halfWidth + 2.4f, 0.02f, 200f), new Vector3(CanalX + halfWidth, -depth, 200f), new Vector2(1f, 1f));
        buf.Build(root, "canal banks", bank, false);

        var w = new Buf();
        w.Quad(new Vector3(CanalX - halfWidth, -0.42f, -200f), new Vector3(CanalX + halfWidth, -0.42f, -200f),
               new Vector3(CanalX + halfWidth, -0.42f, 200f), new Vector3(CanalX - halfWidth, -0.42f, 200f), new Vector2(1f, 1f));
        w.Build(root, "canal water", water, false);

        // A low earth lip along the field side, where a farmer walks, and the mud the water leaves.
        var lip = new Buf();
        lip.Box(new Vector3(CanalX + halfWidth + 2.6f, 0.06f, 0f), new Vector3(0.5f, 0.14f, 400f), Quaternion.identity);
        lip.Build(root, "canal lip", soil, false);
    }

    static void BuildRoad(Transform root, Material road)
    {
        var buf = new Buf();
        // The road is not a ruled strip: its edges wander by a few centimetres every few metres, which
        // is most of what separates a farm track from a painted line.
        var rng = new System.Random(77);
        for (float z = -160f; z < 160f; z += 4f)
        {
            float w0 = 2.2f + (float)rng.NextDouble() * 0.35f;
            float w1 = 2.2f + (float)rng.NextDouble() * 0.35f;
            float o0 = ((float)rng.NextDouble() - 0.5f) * 0.4f;
            float o1 = ((float)rng.NextDouble() - 0.5f) * 0.4f;
            buf.Quad(new Vector3(RoadX - w0 + o0, 0.03f, z), new Vector3(RoadX + w0 + o0, 0.03f, z),
                     new Vector3(RoadX + w1 + o1, 0.03f, z + 4f), new Vector3(RoadX - w1 + o1, 0.03f, z + 4f), new Vector2(1f, 1f));
        }
        buf.Build(root, "farm road", road, false);
    }

    // ---- the field ------------------------------------------------------------------------------

    static void BuildFields(Transform root, Material soil)
    {
        // Plots separated by raised bunds: the grid of ridges is what an Egyptian field looks like from
        // standing height, and it is what carries the low sun across the ground at dawn.
        var plots = new Buf();
        var bunds = new Buf();
        const float plotW = 15f, plotD = 20f;
        for (float x = FieldWest; x < FieldEast - 0.5f; x += plotW)
        {
            for (float z = FieldSouth; z < FieldNorth - 0.5f; z += plotD)
            {
                float w = Mathf.Min(plotW, FieldEast - x), d = Mathf.Min(plotD, FieldNorth - z);
                plots.Quad(new Vector3(x + 0.4f, 0.23f, z + 0.4f), new Vector3(x + w - 0.4f, 0.23f, z + 0.4f),
                           new Vector3(x + w - 0.4f, 0.23f, z + d - 0.4f), new Vector3(x + 0.4f, 0.23f, z + d - 0.4f), new Vector2(1f, 1f));
                bunds.Box(new Vector3(x + w * 0.5f, 0.26f, z + d - 0.15f), new Vector3(w, 0.20f, 0.55f), Quaternion.identity);
            }
            bunds.Box(new Vector3(x + plotW - 0.15f, 0.26f, (FieldSouth + FieldNorth) * 0.5f),
                      new Vector3(0.55f, 0.20f, FieldNorth - FieldSouth), Quaternion.identity);
        }
        plots.Build(root, "field plots", soil, false);
        bunds.Build(root, "field bunds", soil, false);
    }

    static void BuildWheat(Transform root, Material[] cards, Material canopyMat, Material paleCanopy, System.Random rng)
    {
        // Wheat in tiles, because a tile is what he cuts, what casts one shadow and what draws in one
        // call. Two bands: dense where he stands and walks, thinner out to the far edge.
        int tiles = 0;
        tiles += WheatBand(root, cards, canopyMat, paleCanopy, rng,
                           FieldWest + 1f, 8f, FieldSouth + 2f, FieldNorth - 6f, 6f, 8f, 300, 0, tiles);
        tiles += WheatBand(root, cards, canopyMat, paleCanopy, rng,
                           8f, FieldEast - 4f, FieldSouth + 2f, FieldNorth - 6f, 12f, 16f, 420, 1, tiles);
        Debug.Log("[FARM] wheat tiles " + tiles);
    }

    static int WheatBand(Transform root, Material[] cards, Material canopyMat, Material paleCanopy, System.Random rng,
                         float x0, float x1, float z0, float z1, float tileW, float tileD,
                         int clumps, int variant, int firstTile)
    {
        int made = 0;
        for (float x = x0; x < x1 - 1f; x += tileW)
        {
            for (float z = z0; z < z1 - 1f; z += tileD)
            {
                // Leave the plot grid clear of the backdrop crop: the plots are the part he taps, and
                // they sit on their own ground rather than inside a field.
                float gx = x + tileW * 0.5f, gz = z + tileD * 0.5f;
                if (Mathf.Abs(gx - GridAt.x) < GridCols * GridCell * 0.5f + 1.2f &&
                    Mathf.Abs(gz - GridAt.z) < GridRows * GridCell * 0.5f + 1.2f) continue;

                var go = new GameObject("wheat " + (firstTile + made));
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(x + tileW * 0.5f, 0.24f, z + tileD * 0.5f);
                go.AddComponent<WheatTile>();

                // The crop is drawn plant cards, not sticks: each clump is three quads of a drawn
                // wheat plant, at its own rotation, size and lean. Cards are what makes a field dense
                // enough to read as a crop on a phone.
                var clumpBuf = new Buf();
                for (int i = 0; i < clumps; i++)
                {
                    float px = ((float)rng.NextDouble() - 0.5f) * (tileW - 0.2f);
                    float pz = ((float)rng.NextDouble() - 0.5f) * (tileD - 0.2f);
                    float scale = 0.80f + (float)rng.NextDouble() * 0.45f;
                    clumpBuf.Card(new Vector3(px, 0f, pz), 1.15f * scale, 1.10f * scale,
                               (float)rng.NextDouble() * 360f, ((float)rng.NextDouble() - 0.5f) * 7f);
                }
                var cardMat = cards[(variant + made) % cards.Length];
                clumpBuf.Build(go.transform, "cards", cardMat);

                // A low dark canopy under the cards, so the soil does not show between the clumps.
                var canopy = new Buf();
                const float cell = 1.2f;
                for (float cx = -tileW * 0.5f; cx < tileW * 0.5f; cx += cell)
                {
                    for (float cz = -tileD * 0.5f; cz < tileD * 0.5f; cz += cell)
                    {
                        float h = 0.30f + (float)rng.NextDouble() * 0.10f;
                        canopy.Quad(new Vector3(cx, h, cz), new Vector3(cx + cell, h, cz),
                                    new Vector3(cx + cell, h, cz + cell), new Vector3(cx, h, cz + cell),
                                    new Vector2(1f, 1f), null, true);
                    }
                }
                canopy.Build(go.transform, "canopy", (firstTile + made) % 3 == 0 ? paleCanopy : canopyMat, false);
                made++;
            }
        }
        return made;
    }

    // One stalk: two thin crossed blades and an ear of three small grains. The first field read as a
    // field of arrows because the ear was one tapering quad the size of a hand.
    static void Stalk(Buf buf, Vector3 at, float height, float lean, float phase)
    {
        var top = at + new Vector3(lean * height, height, lean * height * 0.6f);
        float w = 0.016f;
        var a = new Vector3(1f, 0f, 0f) * w;
        var b = new Vector3(0f, 0f, 1f) * w;
        buf.Quad(at - a, at + a, top + a * 0.3f, top - a * 0.3f, new Vector2(1f, 1f), null, true);
        buf.Quad(at - b, at + b, top + b * 0.3f, top - b * 0.3f, new Vector2(1f, 1f), null, true);
        var spine = new Vector3(lean * 0.05f, 1f, lean * 0.03f).normalized;
        for (int g = 0; g < 3; g++)
        {
            float t = 0.30f + g * 0.26f;
            var g0 = top + spine * (0.02f + t * 0.13f) - a * 0.9f;
            var g1 = top + spine * (0.02f + t * 0.13f) + a * 0.9f;
            var g2 = top + spine * (0.07f + t * 0.13f) + a * 1.5f;
            var g3 = top + spine * (0.07f + t * 0.13f) - a * 1.5f;
            buf.Quad(g0, g1, g2, g3, new Vector2(1f, 1f), null, true);
        }
    }

    // A leaf: two crossed blades and no ear, for the carpet under the stalks.
    static void Leaf(Buf buf, Vector3 at, float height, float spin)
    {
        var dir = Quaternion.Euler(0f, spin, 0f) * Vector3.forward;
        var side = Quaternion.Euler(0f, spin + 90f, 0f) * Vector3.forward;
        var tip = at + dir * (height * 0.45f) + Vector3.up * height;
        buf.Quad(at - side * 0.022f, at + side * 0.022f, tip + side * 0.010f, tip - side * 0.010f, new Vector2(1f, 1f), null, true);
        var tip2 = at - dir * (height * 0.40f) + Vector3.up * (height * 0.85f);
        buf.Quad(at - side * 0.020f, at + side * 0.020f, tip2 + side * 0.009f, tip2 - side * 0.009f, new Vector2(1f, 1f), null, true);
    }

    // ---- the house ------------------------------------------------------------------------------

    static void BuildHouse(Transform root, Material brick, Material roof, Material timber, Material dark, System.Random rng)
    {
        const float w = 9f, d = 7f, h = 3.3f;
        var walls = new Buf();
        float hw = w * 0.5f, hd = d * 0.5f;
        // Front wall with a doorway: two piers and a lintel, not a hole cut in a box.
        walls.Box(HouseAt + new Vector3(-hw + 1.6f, h * 0.5f, hd), new Vector3(3.2f, h, 0.35f), Quaternion.identity);
        walls.Box(HouseAt + new Vector3(hw - 2.4f, h * 0.5f, hd), new Vector3(4.8f, h, 0.35f), Quaternion.identity);
        walls.Box(HouseAt + new Vector3(-hw + 4.0f, h - 0.35f, hd), new Vector3(1.6f, 0.7f, 0.35f), Quaternion.identity);
        // back and sides
        walls.Box(HouseAt + new Vector3(0f, h * 0.5f, -hd), new Vector3(w, h, 0.35f), Quaternion.identity);
        walls.Box(HouseAt + new Vector3(-hw, h * 0.5f, 0f), new Vector3(0.35f, h, d), Quaternion.identity);
        walls.Box(HouseAt + new Vector3(hw, h * 0.5f, 0f), new Vector3(0.35f, h, d), Quaternion.identity);
        walls.Build(root, "house walls", brick);

        var roofBuf = new Buf();
        roofBuf.Box(HouseAt + new Vector3(0f, h + 0.12f, 0f), new Vector3(w + 0.7f, 0.24f, d + 0.7f), Quaternion.identity);
        // the parapet that every roof here has, and the palm-trunk beams it sits on
        roofBuf.Box(HouseAt + new Vector3(0f, h + 0.42f, hd + 0.3f), new Vector3(w + 0.7f, 0.36f, 0.18f), Quaternion.identity);
        roofBuf.Box(HouseAt + new Vector3(0f, h + 0.42f, -hd - 0.3f), new Vector3(w + 0.7f, 0.36f, 0.18f), Quaternion.identity);
        roofBuf.Box(HouseAt + new Vector3(-hw - 0.3f, h + 0.42f, 0f), new Vector3(0.18f, 0.36f, d + 0.7f), Quaternion.identity);
        roofBuf.Box(HouseAt + new Vector3(hw + 0.3f, h + 0.42f, 0f), new Vector3(0.18f, 0.36f, d + 0.7f), Quaternion.identity);
        roofBuf.Build(root, "house roof", roof);

        var timberBuf = new Buf();
        timberBuf.Box(HouseAt + new Vector3(-hw + 4.0f, 1.05f, hd + 0.10f), new Vector3(1.5f, 2.1f, 0.10f), Quaternion.identity);
        // the beam ends that carry the roof, showing on the facade
        for (int i = 0; i < 7; i++)
            timberBuf.Cylinder(HouseAt + new Vector3(-hw + 0.8f + i * 1.25f, h + 0.02f, hd + 0.42f), 0.09f, 0.5f,
                               Quaternion.Euler(0f, 0f, 90f), 6);
        timberBuf.Build(root, "house door and beams", timber);

        var darkBuf = new Buf();
        darkBuf.Box(HouseAt + new Vector3(hw - 2.2f, 2.1f, hd + 0.06f), new Vector3(0.9f, 0.9f, 0.08f), Quaternion.identity);
        darkBuf.Box(HouseAt + new Vector3(-hw + 1.0f, 2.1f, hd + 0.06f), new Vector3(0.8f, 0.8f, 0.08f), Quaternion.identity);
        darkBuf.Build(root, "house windows", dark);

        // The yard: a low mud wall, a gate gap, a water jar and a stack of crates.
        var yard = new Buf();
        const float yw = 15f, yd = 13f;
        yard.Box(HouseAt + new Vector3(0f, 0.45f, hd + 3.4f), new Vector3(yw, 0.9f, 0.4f), Quaternion.identity);
        yard.Box(HouseAt + new Vector3(-yw * 0.5f, 0.45f, 0f), new Vector3(0.4f, 0.9f, yd), Quaternion.identity);
        yard.Box(HouseAt + new Vector3(yw * 0.5f, 0.45f, 0f), new Vector3(0.4f, 0.9f, yd), Quaternion.identity);
        yard.Box(HouseAt + new Vector3(-4.0f, 0.45f, hd + 3.4f), new Vector3(1.6f, 0.9f, 0.4f), Quaternion.identity);
        yard.Build(root, "yard wall", brick);

        // The plinth: the bottom half metre of a mud-brick wall is darker and damper than the rest, and
        // without it the house reads as a box standing on a lawn.
        var plinth = new Buf();
        plinth.Box(HouseAt + new Vector3(0f, 0.22f, 0f), new Vector3(w + 0.12f, 0.44f, d + 0.12f), Quaternion.identity);
        plinth.Build(root, "house plinth", MaterialLibrary.Get("BrickDark", new Vector2(6f, 1f)));

        // The door frame, the step, the window lintels and the shutters, all in the same rough timber.
        var frames = new Buf();
        frames.Box(HouseAt + new Vector3(-hw + 4.0f, 1.10f, hd + 0.16f), new Vector3(1.78f, 0.12f, 0.10f), Quaternion.identity);
        frames.Box(HouseAt + new Vector3(-hw + 3.16f, 1.10f, hd + 0.16f), new Vector3(0.12f, 2.20f, 0.10f), Quaternion.identity);
        frames.Box(HouseAt + new Vector3(-hw + 4.84f, 1.10f, hd + 0.16f), new Vector3(0.12f, 2.20f, 0.10f), Quaternion.identity);
        frames.Box(HouseAt + new Vector3(-hw + 4.0f, 0.06f, hd + 0.42f), new Vector3(1.90f, 0.12f, 0.55f), Quaternion.identity);
        frames.Box(HouseAt + new Vector3(hw - 2.2f, 2.58f, hd + 0.10f), new Vector3(1.10f, 0.10f, 0.10f), Quaternion.identity);
        frames.Box(HouseAt + new Vector3(-hw + 1.0f, 2.52f, hd + 0.10f), new Vector3(1.00f, 0.10f, 0.10f), Quaternion.identity);
        frames.Build(root, "house frames", timber);

        var props = new Buf();
        props.Cylinder(HouseAt + new Vector3(3.6f, 0.42f, hd + 2.2f), 0.42f, 0.85f, Quaternion.identity, 12);
        props.Cylinder(HouseAt + new Vector3(4.4f, 0.30f, hd + 2.9f), 0.30f, 0.60f, Quaternion.identity, 12);
        props.Box(HouseAt + new Vector3(-3.2f, 0.30f, hd + 2.4f), new Vector3(0.9f, 0.6f, 0.7f), Quaternion.Euler(0f, 12f, 0f));
        props.Box(HouseAt + new Vector3(-3.1f, 0.75f, hd + 2.5f), new Vector3(0.7f, 0.3f, 0.6f), Quaternion.Euler(0f, -6f, 0f));
        // the buffalo's trough, and the straw stack the year's threshing leaves in every yard
        props.Box(HouseAt + new Vector3(-5.4f, 0.28f, hd + 1.4f), new Vector3(1.7f, 0.56f, 0.7f), Quaternion.identity);
        props.Cylinder(HouseAt + new Vector3(5.2f, 0.90f, hd + 1.2f), 1.05f, 1.80f, Quaternion.identity, 10);
        props.Build(root, "yard props", roof);

        var roofProps = new Buf();
        roofProps.Cylinder(HouseAt + new Vector3(-2.6f, h + 0.55f, 1.4f), 0.28f, 0.55f, Quaternion.identity, 10);
        roofProps.Cylinder(HouseAt + new Vector3(-1.9f, h + 0.48f, 1.9f), 0.22f, 0.40f, Quaternion.identity, 10);
        roofProps.Box(HouseAt + new Vector3(2.4f, h + 0.60f, -1.2f), new Vector3(1.6f, 0.70f, 1.2f), Quaternion.Euler(0f, 18f, 0f));
        roofProps.Build(root, "roof props", brick);
    }

    // ---- palms and the buffalo ------------------------------------------------------------------

    static void BuildPalms(Transform root, Material trunk, Material frond, System.Random rng)
    {
        var trunks = new Buf();
        var fronds = new Buf();
        var spots = new List<Vector3>();
        for (float z = -90f; z <= 90f; z += 13f)
            spots.Add(new Vector3(CanalX + 5.6f + (float)rng.NextDouble() * 1.6f, 0f, z + (float)rng.NextDouble() * 4f));
        spots.Add(HouseAt + new Vector3(-6.5f, 0f, 5.5f));
        spots.Add(HouseAt + new Vector3(6.2f, 0f, 6.4f));
        spots.Add(HouseAt + new Vector3(-8.0f, 0f, -3.0f));

        foreach (var p in spots)
        {
            float h = 6.5f + (float)rng.NextDouble() * 3.5f;
            float lean = ((float)rng.NextDouble() - 0.5f) * 0.9f;
            Palm(trunks, fronds, p, h, lean, (float)rng.NextDouble() * 360f);
        }
        trunks.Build(root, "palm trunks", trunk);
        fronds.Build(root, "palm fronds", frond);
        Debug.Log("[FARM] palms " + spots.Count);
    }

    static void Palm(Buf trunks, Buf fronds, Vector3 at, float height, float lean, float spin)
    {
        // A date palm is a tapered column with a ring scar at every leaf base, a flare where it meets
        // the ground, and a crown of thirty-odd fronds: the old ones hanging, the young ones upright.
        var top = at + new Vector3(lean, height, lean * 0.4f);
        int rings = 14;
        for (int i = 0; i < rings; i++)
        {
            float t0 = (float)i / rings, t1 = (float)(i + 1) / rings;
            var p0 = Vector3.Lerp(at, top, t0);
            var p1 = Vector3.Lerp(at, top, t1);
            float scar = 1f + 0.055f * Mathf.Sin(t0 * 52f);
            float r0 = Mathf.Lerp(0.34f, 0.145f, Mathf.Pow(t0, 0.70f)) * scar;
            float r1 = Mathf.Lerp(0.34f, 0.145f, Mathf.Pow(t1, 0.70f)) * scar;
            trunks.Cylinder(Vector3.Lerp(p0, p1, 0.5f), (r0 + r1) * 0.5f, (p1 - p0).magnitude, Quaternion.identity, 7);
        }
        // the fibrous boot at the foot, where the trunk is widest
        trunks.Cylinder(at + Vector3.up * 0.30f, 0.52f, 0.60f, Quaternion.identity, 9);

        int count = 26;
        for (int i = 0; i < count; i++)
        {
            float a = spin + i * (360f / count) + (i % 3) * 5f;
            // the young fronds stand up in the middle of the crown, the old ones hang past horizontal
            bool young = i % 5 == 0;
            float leanDeg = young ? 30f + (i % 3) * 6f : 62f + (i % 4) * 7f;
            float w = (young ? 1.05f : 1.35f) + (i % 3) * 0.16f;
            float h = (young ? 2.7f : 3.2f) + (i % 4) * 0.22f;
            fronds.Frond(top + Vector3.up * 0.04f, w, h, a, leanDeg);
        }
    }

    static void BuildBuffalo(Transform root, Material hide, Material dark)
    {
        // A water buffalo standing by the canal. The first one was boxes and read as a container on
        // legs, so the barrel of the body, the neck and the legs are round now: a buffalo is mostly
        // round, and the eye reads that before it reads any detail.
        var at = new Vector3(-33.5f, 0f, 4f);
        var body = new Buf();
        var head = new Buf();

        // body: a barrel lying along Z, with a heavier shoulder end
        body.Cylinder(at + new Vector3(0f, 1.10f, 0f), 0.54f, 1.75f, Quaternion.Euler(90f, 0f, 0f), 14);
        body.Cylinder(at + new Vector3(0.02f, 1.12f, 0.55f), 0.50f, 0.55f, Quaternion.Euler(90f, 0f, 0f), 12);
        // the hump at the shoulders, which is what makes it a buffalo and not a cow
        body.Cylinder(at + new Vector3(0f, 1.50f, 0.34f), 0.30f, 0.85f, Quaternion.Euler(0f, 0f, 90f), 10);
        body.Cylinder(at + new Vector3(0f, 1.34f, 0.20f), 0.36f, 0.95f, Quaternion.Euler(0f, 0f, 90f), 10);

        // legs, with a knee joint and a hoof
        foreach (var off in new[] { new Vector3(0.30f, 0f, 0.62f), new Vector3(-0.30f, 0f, 0.62f),
                                    new Vector3(0.30f, 0f, -0.58f), new Vector3(-0.30f, 0f, -0.58f) })
        {
            body.Cylinder(at + off + new Vector3(0f, 0.80f, 0f), 0.115f, 0.62f, Quaternion.identity, 8);
            body.Cylinder(at + off + new Vector3(0f, 0.36f, 0f), 0.085f, 0.50f, Quaternion.identity, 8);
            body.Cylinder(at + off + new Vector3(0f, 0.07f, 0.01f), 0.105f, 0.14f, Quaternion.identity, 8);
        }

        // tail, with the tuft at the end
        body.Cylinder(at + new Vector3(0f, 1.05f, -0.92f), 0.030f, 0.95f, Quaternion.Euler(14f, 0f, 0f), 6);
        body.Cylinder(at + new Vector3(0f, 0.58f, -1.00f), 0.055f, 0.22f, Quaternion.identity, 6);

        // neck sloping down and forward to a low head
        var neckBase = at + new Vector3(0f, 1.35f, 0.80f);
        var neckEnd = at + new Vector3(0f, 0.95f, 1.22f);
        var neckDir = neckEnd - neckBase;
        body.Cylinder((neckBase + neckEnd) * 0.5f, 0.30f, neckDir.magnitude, Quaternion.FromToRotation(Vector3.up, neckDir.normalized), 10);

        head.Box(at + new Vector3(0f, 0.92f, 1.42f), new Vector3(0.46f, 0.40f, 0.55f), Quaternion.Euler(-12f, 0f, 0f));
        head.Box(at + new Vector3(0f, 0.80f, 1.72f), new Vector3(0.30f, 0.26f, 0.24f), Quaternion.Euler(-6f, 0f, 0f));
        // ears, and the horns that sweep out and back
        foreach (int side in new[] { -1, 1 })
        {
            head.Box(at + new Vector3(side * 0.26f, 1.04f, 1.36f), new Vector3(0.16f, 0.07f, 0.10f), Quaternion.Euler(0f, side * 18f, side * 16f));
            var a = at + new Vector3(side * 0.20f, 1.06f, 1.50f);
            var b = a + new Vector3(side * 0.26f, 0.10f, -0.02f);
            var c = b + new Vector3(side * 0.16f, 0.26f, -0.16f);
            head.Bar(a, b, 0.055f);
            head.Bar(b, c, 0.038f);
        }
        // eyes
        head.Box(at + new Vector3(0.21f, 0.98f, 1.60f), new Vector3(0.04f, 0.07f, 0.07f), Quaternion.identity);
        head.Box(at + new Vector3(-0.21f, 0.98f, 1.60f), new Vector3(0.04f, 0.07f, 0.07f), Quaternion.identity);

        body.Build(root, "buffalo body", hide);
        head.Build(root, "buffalo head and horns", dark);
        Debug.Log("[FARM] buffalo at " + at.ToString("F1"));
    }

    // Weeds along the road edge, the canal lip and the field bunds. Empty ground next to a road is
    // the single clearest sign of a scene that was built rather than lived in, and this costs a few
    // thousand triangles.
    static void BuildWeeds(Transform root, Material[] grassCards, System.Random rng)
    {
        int made = 0;
        for (float z0 = -160f; z0 < 160f; z0 += 40f)
        {
            var buf = new Buf();
            for (float z = z0; z < z0 + 40f; z += 1.6f)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    float x = RoadX + side * (2.3f + (float)rng.NextDouble() * 1.1f);
                    for (int k = 0; k < 3; k++)
                        Tuft(buf, new Vector3(x + ((float)rng.NextDouble() - 0.5f) * 0.5f, 0.02f, z + (float)rng.NextDouble()),
                             0.16f + (float)rng.NextDouble() * 0.22f, (float)rng.NextDouble() * 360f);
                }
                if (rng.NextDouble() < 0.7)
                    Tuft(buf, new Vector3(CanalX + 6.0f + ((float)rng.NextDouble() - 0.5f) * 1.2f, 0.10f, z),
                         0.20f + (float)rng.NextDouble() * 0.28f, (float)rng.NextDouble() * 360f);
                if (rng.NextDouble() < 0.5)
                    Tuft(buf, new Vector3(FieldWest + ((float)rng.NextDouble() - 0.5f) * 1.4f, 0.20f, z),
                         0.18f + (float)rng.NextDouble() * 0.26f, (float)rng.NextDouble() * 360f);
            }
            buf.Build(root, "weeds " + made, grassCards[made % grassCards.Length], false);
            made++;
        }
    }

    static void Tuft(Buf buf, Vector3 at, float height, float spin)
    {
        // A drawn grass card rather than three quads pretending to be blades.
        float scale = height / 0.30f;
        buf.Card(at, 0.55f * scale, 0.34f * scale, spin, ((spin % 17f) - 8f) * 0.5f);
    }

    // The village at the end of the fields. Without it the horizon is a bare line, which is what makes
    // a landscape read as empty even when the ground in front of it is full.
    static void BuildDistantVillage(Transform root, Material brick, Material roof, Material trunk, Material frond, System.Random rng)
    {
        var walls = new Buf();
        var roofs = new Buf();
        for (int i = 0; i < 22; i++)
        {
            float x = -80f + (float)rng.NextDouble() * 150f;
            float z = -175f - (float)rng.NextDouble() * 55f;
            float w = 7f + (float)rng.NextDouble() * 9f;
            float d = 6f + (float)rng.NextDouble() * 8f;
            float h = 3.2f + (float)rng.NextDouble() * 3.4f;
            var turn = Quaternion.Euler(0f, (float)rng.NextDouble() * 20f, 0f);
            // The base runs well below ground: the village sits on ground that rolls, and a flat
            // box on a rolling surface floats or sinks at 200 m depending on which way it rolls.
            walls.Box(new Vector3(x, -0.20f, z), new Vector3(w + 0.2f, 1.7f, d + 0.2f), turn);
            walls.Box(new Vector3(x, h * 0.5f, z), new Vector3(w, h, d), turn);
            roofs.Box(new Vector3(x, h + 0.15f, z), new Vector3(w + 0.5f, 0.3f, d + 0.5f), turn);
        }
        // the minaret, which every skyline here has
        walls.Box(new Vector3(-6f, 5.0f, -186f), new Vector3(2.4f, 10f, 2.4f), Quaternion.identity);
        walls.Cylinder(new Vector3(-6f, 10.4f, -186f), 1.5f, 0.8f, Quaternion.identity, 10);
        roofs.Cylinder(new Vector3(-6f, 11.1f, -186f), 1.2f, 1.6f, Quaternion.identity, 10);
        walls.Build(root, "village houses", brick);
        roofs.Build(root, "village roofs", roof);

        var palms = new Buf();
        var crowns = new Buf();
        for (int i = 0; i < 30; i++)
        {
            float x = -90f + (float)rng.NextDouble() * 170f;
            float z = -150f - (float)rng.NextDouble() * 90f;
            float h = 7f + (float)rng.NextDouble() * 4f;
            palms.Cylinder(new Vector3(x, h * 0.5f, z), 0.22f, h, Quaternion.identity, 6);
            for (int k = 0; k < 8; k++)
                crowns.Frond(new Vector3(x, h + 0.1f, z), 1.5f, 2.4f, k * 45f + i * 17f, 50f + (k % 3) * 9f);
        }
        palms.Build(root, "village palm trunks", trunk);
        crowns.Build(root, "village palm crowns", frond);
    }

    // ---- light and the player -------------------------------------------------------------------

    static void BuildLight()
    {
        var go = new GameObject("Sun");
        var light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1f, 0.80f, 0.58f);
        light.intensity = 2.15f;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = 0.92f;
        go.transform.rotation = Quaternion.Euler(24f, 258f, 0f);
        RenderSettings.sun = light;
    }

    static void BuildPlots(Transform root, Material soil, Material[] cards, Material markerMat)
    {
        var rim = Plain(new Color(0.72f, 0.60f, 0.42f), 0.24f);
        var grid = new GameObject("farm plots").transform;
        grid.SetParent(root, false);
        int index = 0;
        for (int row = 0; row < GridRows; row++)
        {
            for (int col = 0; col < GridCols; col++)
            {
                var at = GridAt + new Vector3((col - (GridCols - 1) * 0.5f) * GridCell, 0f,
                                              (row - (GridRows - 1) * 0.5f) * GridCell);
                var plotGo = new GameObject("plot " + index);
                plotGo.transform.SetParent(grid, false);
                plotGo.transform.position = at;

                // A plot is a dark tilled square inside a pale earth rim. The rim is the whole reason
                // the grid reads as twelve plots and not as one dark field: from a camera that never
                // comes down to eye height, an edge is the only thing that separates one square from
                // the next, and the first build's grid was invisible without it.
                var rimBuf = new Buf();
                rimBuf.Box(new Vector3(0f, 0.13f, 0f), new Vector3(GridCell - 0.10f, 0.26f, GridCell - 0.10f), Quaternion.identity);
                rimBuf.Build(plotGo.transform, "rim", rim, false);

                var soilBuf = new Buf();
                soilBuf.Box(new Vector3(0f, 0.26f, 0f), new Vector3(GridCell - 1.10f, 0.16f, GridCell - 1.10f), Quaternion.identity);
                soilBuf.Build(plotGo.transform, "soil", soil, false);

                // The crop: the same drawn wheat as the backdrop field, built at full size in its own
                // object and scaled by how far it has grown.
                var cropGo = new GameObject("crop");
                cropGo.transform.SetParent(plotGo.transform, false);
                var cropBuf = new Buf();
                var plotRng = new System.Random(4700 + index);
                // Eighteen clumps, not nine: nine on a three metre plot is a tuft, and a plot that is
                // ready has to look like a stand of wheat filling its square.
                for (int i = 0; i < 26; i++)
                {
                    float px = ((float)plotRng.NextDouble() - 0.5f) * (GridCell - 1.0f);
                    float pz = ((float)plotRng.NextDouble() - 0.5f) * (GridCell - 1.0f);
                    float scale = 0.85f + (float)plotRng.NextDouble() * 0.35f;
                    cropBuf.Card(new Vector3(px, 0.34f, pz), 1.35f * scale, 1.40f * scale,
                                 (float)plotRng.NextDouble() * 360f, ((float)plotRng.NextDouble() - 0.5f) * 6f);
                }
                cropBuf.Build(cropGo.transform, "cards", cards[index % cards.Length]);

                // The tag that says "this one is ready". It is the only thing in the frame that
                // changes when a crop finishes, so it has to be visible from the fixed camera.
                var markerBuf = new Buf();
                markerBuf.Box(new Vector3(0f, 2.30f, 0f), new Vector3(0.62f, 0.62f, 0.62f), Quaternion.identity);
                var markerGo = markerBuf.Build(plotGo.transform, "ready marker", markerMat, false);
                var marker = markerGo != null ? markerGo.GetComponent<Renderer>() : null;

                var plot = plotGo.AddComponent<FarmPlot>();
                plot.index = index;
                plot.crop = cropGo.transform;
                plot.marker = marker;
                plot.state = FarmPlot.Empty;
                cropGo.SetActive(false);
                if (marker != null) marker.gameObject.SetActive(false);
                index++;
            }
        }
        Debug.Log("[FARM] plots " + index);
    }

    static void BuildFarm(Transform root)
    {
        // The fixed camera. There is no player: the farm is one view, and everything he does is a tap
        // on the thing he wants.
        var camGo = new GameObject("Farm camera");
        camGo.transform.SetParent(root, false);
        camGo.transform.position = new Vector3(GridAt.x, 24f, GridAt.z + 18f);
        camGo.transform.rotation = Quaternion.Euler(55f, 18f, 0f);
        camGo.tag = "MainCamera";

        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 45f;
        cam.nearClipPlane = 0.2f;
        cam.farClipPlane = 1400f;
        cam.allowHDR = true;
        cam.allowMSAA = true;
        camGo.AddComponent<AudioListener>();

        var gameGo = new GameObject("Farm game");
        gameGo.transform.SetParent(root, false);
        var game = gameGo.AddComponent<FarmGame>();
        game.cam = cam;
        var found = UnityEngine.Object.FindObjectsOfType<FarmPlot>();
        System.Array.Sort(found, (a, b) => a.index.CompareTo(b.index));
        game.plots = found;
    }

    // ---- a tiny mesh builder --------------------------------------------------------------------

    static Material Plain(Color colour, float smoothness, float metallic = 0f)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var m = new Material(shader) { name = "farm " + colour.ToString() };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", colour);
        if (m.HasProperty("_Color")) m.SetColor("_Color", colour);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        return m;
    }

    // Public so the town builder can use the same mesh builder. It is a plain vertex/index
    // accumulator with nothing farm-specific in it.
    public class Buf
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> norms = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> tris = new List<int>();

        // The normal is the whole reason this takes an outward reference. The first two farm builds came
        // back almost black with only the sky lit: every horizontal face had its normal pointing at the
        // ground, so the sun lit the underside of the world and the camera saw the unlit side of it.
        // A horizontal face now points up, and a face belonging to a solid points away from that solid.
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 scale, Vector3? outwardFrom = null,
                         bool singleSided = false, Vector3? fixedNormal = null)
        {
            var n = fixedNormal.HasValue ? fixedNormal.Value.normalized : Vector3.Cross(b - a, c - a).normalized;
            if (fixedNormal.HasValue) { }
            else if (outwardFrom.HasValue)
            {
                var mid = (a + b + c + d) * 0.25f;
                if (Vector3.Dot(n, mid - outwardFrom.Value) < 0f) n = -n;
            }
            else if (n.y < 0f) n = -n;
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            for (int k = 0; k < 4; k++) norms.Add(n);
            uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(scale.x, 0f));
            uvs.Add(new Vector2(scale.x, scale.y)); uvs.Add(new Vector2(0f, scale.y));
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            // both windings, so a surface is lit from either side instead of vanishing. The crop turns
            // this off: it is crossed blades, so one of them always faces the camera, and half the
            // triangles of a field is a field that runs on a phone.
            if (singleSided) return;
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 1);
            tris.Add(i); tris.Add(i + 3); tris.Add(i + 2);
        }

        public void Box(Vector3 centre, Vector3 size, Quaternion rot)
        {
            var h = size * 0.5f;
            Vector3 P(float x, float y, float z) { return centre + rot * new Vector3(x * h.x, y * h.y, z * h.z); }
            Quad(P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1), new Vector2(size.x, size.z), centre);
            Quad(P(-1, -1, 1), P(1, -1, 1), P(1, -1, -1), P(-1, -1, -1), new Vector2(size.x, size.z), centre);
            // The four walls walk along the wall first and then up it. Quad puts u on the a->b edge
            // and v on b->c, so the first corner has to be the bottom of one end and the second the
            // bottom of the other end: with the up edge first, every facade texture lands on the wall
            // turned a quarter turn, and a window reads as a slot lying on its side.
            Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), new Vector2(size.z, size.y), centre);
            Quad(P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), new Vector2(size.z, size.y), centre);
            Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), new Vector2(size.x, size.y), centre);
            Quad(P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), new Vector2(size.x, size.y), centre);
        }

        // A plant card: three quads through one vertical axis, so the plant has volume from any angle.
        public void Card(Vector3 at, float width, float height, float yawDeg, float leanDeg, bool singleSided = true)
        {
            for (int k = 0; k < 3; k++)
            {
                float yaw = yawDeg + k * 60f;
                var dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                var side = Quaternion.Euler(0f, yaw + 90f, 0f) * Vector3.forward;
                var lean = Quaternion.Euler(leanDeg, yaw, 0f) * Vector3.up;
                var top = at + lean * height;
                var a = at - side * (width * 0.5f);
                var b = at + side * (width * 0.5f);
                var c = top + side * (width * 0.5f);
                var d = top - side * (width * 0.5f);
                // Foliage normals point up: a card lit by its own quad normal goes dark whenever that
                // quad faces away from the sun, which is what made half the field look burnt.
                var normal = (Vector3.up + dir * 0.25f).normalized;
                Quad(a, b, c, d, new Vector2(1f, 1f), null, singleSided, normal);
            }
        }

        // One quad of a drawn frond, pivoted where it leaves the crown. The drawing already droops
        // at the tip, so a single card at the right angle is a whole frond, and twenty of them at
        // twenty angles is a palm crown that reads from the ground.
        public void Frond(Vector3 at, float width, float height, float yawDeg, float leanDeg)
        {
            var dir = Quaternion.Euler(0f, yawDeg, 0f) * Vector3.forward;
            var side = Quaternion.Euler(0f, yawDeg + 90f, 0f) * Vector3.forward;
            var lean = Quaternion.Euler(leanDeg, yawDeg, 0f) * Vector3.up;
            var top = at + lean * height;
            var a = at - side * (width * 0.5f);
            var b = at + side * (width * 0.5f);
            var c = top + side * (width * 0.5f);
            var d = top - side * (width * 0.5f);
            var normal = (Vector3.up + dir * 0.35f).normalized;
            Quad(a, b, c, d, new Vector2(1f, 1f), null, false, normal);
        }

        public void Cylinder(Vector3 centre, float radius, float height, Quaternion rot, int segments)
        {
            var up = rot * Vector3.up;
            var bottom = centre - up * (height * 0.5f);
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                var d0 = rot * new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                var d1 = rot * new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                Quad(bottom + d0, bottom + d1, bottom + d1 + up * height, bottom + d0 + up * height, new Vector2(1f, 1f), centre);
            }
        }

        public void Bar(Vector3 a, Vector3 b, float thickness)
        {
            var d = b - a;
            if (d.sqrMagnitude < 1e-6f) return;
            Cylinder((a + b) * 0.5f, thickness, d.magnitude, Quaternion.FromToRotation(Vector3.up, d.normalized), 6);
        }

        public GameObject Build(Transform parent, string name, Material material, bool castShadows = true)
        {
            if (verts.Count == 0) return null;
            var mesh = new Mesh { name = name };
            mesh.indexFormat = verts.Count > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            // A flat ground mesh that casts shadows casts them onto itself: one 800 m quad with its
            // shadow on was what turned the near ground black in the road frame while the distance
            // stayed lit. Ground receives light and shade; it does not cast either.
            renderer.shadowCastingMode = castShadows
                ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            return go;
        }
    }
}
