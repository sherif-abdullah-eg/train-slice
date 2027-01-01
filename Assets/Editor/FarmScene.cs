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

    public static void Build()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var root = new GameObject("Farm (built by the game)").transform;
        var rng = new System.Random(20270101);

        var groundMat = MaterialLibrary.Get("BareGround", new Vector2(150f, 150f));   // dry delta earth, not dark loam
        var roadMat = MaterialLibrary.Get("BareGround", new Vector2(26f, 26f));
        var soilMat = Plain(new Color(0.45f, 0.35f, 0.25f), 0.07f);
        var brickMat = MaterialLibrary.Get("BrickPale", new Vector2(6f, 3f));
        var roofMat = Plain(new Color(0.40f, 0.34f, 0.27f), 0.10f);
        var timberMat = MaterialLibrary.Get("Timber", new Vector2(1f, 2f));
        var trunkMat = MaterialLibrary.Get("Timber", new Vector2(1f, 5f));
        var frondMat = Plain(new Color(0.19f, 0.29f, 0.13f), 0.20f);
        var waterMat = Plain(new Color(0.085f, 0.115f, 0.10f), 0.92f, 0.10f);
        var wheatMat = Plain(new Color(0.76f, 0.63f, 0.29f), 0.22f);
        var wheatPaleMat = Plain(new Color(0.82f, 0.74f, 0.44f), 0.20f);
        var beastMat = Plain(new Color(0.145f, 0.135f, 0.130f), 0.26f);
        var darkMat = Plain(new Color(0.09f, 0.08f, 0.07f), 0.15f);

        BuildGround(root, groundMat, soilMat);
        BuildRiver(root, waterMat, rng);
        BuildCanal(root, waterMat, soilMat, roadMat);
        BuildRoad(root, roadMat);
        BuildFields(root, soilMat);
        BuildWheat(root, wheatMat, wheatPaleMat, rng);
        BuildHouse(root, brickMat, roofMat, timberMat, darkMat, rng);
        BuildPalms(root, trunkMat, frondMat, rng);
        BuildBuffalo(root, beastMat, darkMat);
        BuildLight();
        BuildPlayer(root);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[FARM] scene built at " + ScenePath
                  + ", renderers " + root.GetComponentsInChildren<Renderer>().Length
                  + ", bounds " + FieldWest + ".." + FieldEast + " m east, " + FieldSouth + ".." + FieldNorth + " m north");
    }

    // ---- the ground, the river and the canal ---------------------------------------------------

    static void BuildGround(Transform root, Material ground, Material soil)
    {
        var buf = new Buf();
        // One wide plate of dry delta ground, then the field shelf a hand above it so the plots read
        // as worked land rather than a lawn.
        buf.Quad(new Vector3(-400f, 0f, -400f), new Vector3(400f, 0f, -400f),
                 new Vector3(400f, 0f, 400f), new Vector3(-400f, 0f, 400f), new Vector2(1f, 1f));
        buf.Build(root, "farm ground", ground);

        var shelf = new Buf();
        shelf.Box(new Vector3((FieldWest + FieldEast) * 0.5f, 0.10f, (FieldSouth + FieldNorth) * 0.5f),
                  new Vector3(FieldEast - FieldWest, 0.22f, FieldNorth - FieldSouth), Quaternion.identity);
        shelf.Build(root, "field shelf", soil);
    }

    static void BuildRiver(Transform root, Material water, System.Random rng)
    {
        var buf = new Buf();
        buf.Quad(new Vector3(-320f, -0.75f, -320f), new Vector3(-96f, -0.75f, -320f),
                 new Vector3(-96f, -0.75f, 320f), new Vector3(-320f, -0.75f, 320f), new Vector2(1f, 1f));
        buf.Build(root, "the nile", water);

        // The far bank, so the water has an edge to meet instead of running to the horizon.
        var bank = new Buf();
        bank.Quad(new Vector3(-320f, 1.1f, -320f), new Vector3(-300f, 1.1f, -320f),
                  new Vector3(-300f, 1.1f, 320f), new Vector3(-320f, 1.1f, 320f), new Vector2(1f, 1f));
        bank.Build(root, "far bank", MaterialLibrary.Get("Ground", new Vector2(40f, 40f)));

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
        buf.Build(root, "canal banks", bank);

        var w = new Buf();
        w.Quad(new Vector3(CanalX - halfWidth, -0.42f, -200f), new Vector3(CanalX + halfWidth, -0.42f, -200f),
               new Vector3(CanalX + halfWidth, -0.42f, 200f), new Vector3(CanalX - halfWidth, -0.42f, 200f), new Vector2(1f, 1f));
        w.Build(root, "canal water", water);

        // A low earth lip along the field side, where a farmer walks, and the mud the water leaves.
        var lip = new Buf();
        lip.Box(new Vector3(CanalX + halfWidth + 2.6f, 0.06f, 0f), new Vector3(0.5f, 0.14f, 400f), Quaternion.identity);
        lip.Build(root, "canal lip", soil);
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
        buf.Build(root, "farm road", road);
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
        plots.Build(root, "field plots", soil);
        bunds.Build(root, "field bunds", soil);
    }

    static void BuildWheat(Transform root, Material wheat, Material pale, System.Random rng)
    {
        // Wheat in tiles: a tile is the thing he cuts, so it is also the thing that is one renderer,
        // one shadow caster and one draw call. 220 stalks a tile reads as a field at three metres and
        // as real stalks at arm's length.
        const float tileW = 10f, tileD = 12f;
        int tiles = 0;
        for (float x = FieldWest + 1f; x < FieldEast - 6f; x += tileW)
        {
            for (float z = FieldSouth + 2f; z < FieldNorth - 6f; z += tileD)
            {
                var go = new GameObject("wheat " + tiles);
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(x + tileW * 0.5f, 0.24f, z + tileD * 0.5f);
                go.AddComponent<WheatTile>();

                var buf = new Buf();
                // The first field came back as scattered sticks: too few stalks, too tall, and an ear
                // the size of a hand. This is ten times the density at half the height, with a low
                // carpet of leaf under it, which is what makes it read as a crop from any distance.
                for (int i = 0; i < 260; i++)
                {
                    float px = ((float)rng.NextDouble() - 0.5f) * (tileW - 0.6f);
                    float pz = ((float)rng.NextDouble() - 0.5f) * (tileD - 0.6f);
                    float h = 0.52f + (float)rng.NextDouble() * 0.34f;
                    float lean = ((float)rng.NextDouble() - 0.5f) * 0.16f;
                    Stalk(buf, new Vector3(px, 0f, pz), h, lean, (float)rng.NextDouble());
                }
                for (int i = 0; i < 340; i++)
                {
                    float px = ((float)rng.NextDouble() - 0.5f) * (tileW - 0.4f);
                    float pz = ((float)rng.NextDouble() - 0.5f) * (tileD - 0.4f);
                    float h = 0.18f + (float)rng.NextDouble() * 0.16f;
                    Leaf(buf, new Vector3(px, 0f, pz), h, (float)rng.NextDouble() * 360f);
                }
                var material = (tiles % 3 == 0) ? pale : wheat;
                buf.Build(go.transform, "stalks", material);
                tiles++;
            }
        }
        Debug.Log("[FARM] wheat tiles " + tiles);
    }

    // One stalk: two crossed blades and a head. Four triangles, so a field of them stays affordable.
    static void Stalk(Buf buf, Vector3 at, float height, float lean, float phase)
    {
        var top = at + new Vector3(lean * height, height, lean * height * 0.6f);
        float w = 0.035f;
        var a = new Vector3(1f, 0f, 0f) * w;
        var b = new Vector3(0f, 0f, 1f) * w;
        buf.Quad(at - a, at + a, top + a * 0.35f, top - a * 0.35f, new Vector2(1f, 1f));
        buf.Quad(at - b, at + b, top + b * 0.35f, top - b * 0.35f, new Vector2(1f, 1f));
        // the ear, hanging slightly as ripe wheat does
        var headBase = top;
        var headTip = top + new Vector3(lean * 0.06f + phase * 0.01f, 0.11f, lean * 0.04f);
        buf.Quad(headBase - a * 1.1f, headBase + a * 1.1f, headTip + a * 0.45f, headTip - a * 0.45f, new Vector2(1f, 1f));
    }

    // A leaf: two crossed blades and no ear, for the carpet under the stalks.
    static void Leaf(Buf buf, Vector3 at, float height, float spin)
    {
        var dir = Quaternion.Euler(0f, spin, 0f) * Vector3.forward;
        var side = Quaternion.Euler(0f, spin + 90f, 0f) * Vector3.forward;
        var tip = at + dir * (height * 0.45f) + Vector3.up * height;
        buf.Quad(at - side * 0.022f, at + side * 0.022f, tip + side * 0.010f, tip - side * 0.010f, new Vector2(1f, 1f));
        var tip2 = at - dir * (height * 0.40f) + Vector3.up * (height * 0.85f);
        buf.Quad(at - side * 0.020f, at + side * 0.020f, tip2 + side * 0.009f, tip2 - side * 0.009f, new Vector2(1f, 1f));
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

        var props = new Buf();
        props.Cylinder(HouseAt + new Vector3(3.6f, 0.42f, hd + 2.2f), 0.42f, 0.85f, Quaternion.identity, 12);
        props.Box(HouseAt + new Vector3(-3.2f, 0.30f, hd + 2.4f), new Vector3(0.9f, 0.6f, 0.7f), Quaternion.Euler(0f, 12f, 0f));
        props.Box(HouseAt + new Vector3(-3.1f, 0.75f, hd + 2.5f), new Vector3(0.7f, 0.3f, 0.6f), Quaternion.Euler(0f, -6f, 0f));
        props.Build(root, "yard props", roof);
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
        // A trunk that leans, and a crown of fronds that hang. Two meshes: the trunk is bark, the
        // fronds are leaf, and they do not share a material.
        var top = at + new Vector3(lean, height, lean * 0.4f);
        int rings = 9;
        for (int i = 0; i < rings; i++)
        {
            float t0 = (float)i / rings, t1 = (float)(i + 1) / rings;
            var p0 = Vector3.Lerp(at, top, t0);
            var p1 = Vector3.Lerp(at, top, t1);
            float r0 = Mathf.Lerp(0.30f, 0.17f, t0), r1 = Mathf.Lerp(0.30f, 0.17f, t1);
            trunks.Cylinder(Vector3.Lerp(p0, p1, 0.5f), (r0 + r1) * 0.5f, (p1 - p0).magnitude, Quaternion.identity, 7);
        }

        int count = 11;
        for (int i = 0; i < count; i++)
        {
            float a = spin + i * (360f / count);
            var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
            var start = top + dir * 0.15f + Vector3.up * 0.1f;
            // Fronds rise then bend over and hang: three segments, each steeper than the last.
            var p1 = start + dir * 1.5f + Vector3.up * 0.75f;
            var p2 = p1 + dir * 1.5f + Vector3.up * 0.10f;
            var p3 = p2 + dir * 1.2f - Vector3.up * 0.85f;
            float w0 = 0.30f, w1 = 0.34f, w2 = 0.26f, w3 = 0.05f;
            var side = Quaternion.Euler(0f, a + 90f, 0f) * Vector3.forward;
            fronds.Quad(start - side * w0, start + side * w0, p1 + side * w1, p1 - side * w1, new Vector2(1f, 1f));
            fronds.Quad(p1 - side * w1, p1 + side * w1, p2 + side * w2, p2 - side * w2, new Vector2(1f, 1f));
            fronds.Quad(p2 - side * w2, p2 + side * w2, p3 + side * w3, p3 - side * w3, new Vector2(1f, 1f));
        }
        // the crown where the fronds meet the trunk
        fronds.Cylinder(top, 0.34f, 0.35f, Quaternion.identity, 8);
    }

    static void BuildBuffalo(Transform root, Material hide, Material dark)
    {
        // A water buffalo, standing in the shallows by the canal: heavy body, low head, horns swept
        // back. Built from solids rather than a silhouette, because he will walk round it.
        var at = new Vector3(-33.5f, 0f, 4f);
        var body = new Buf();
        var head = new Buf();

        // body
        body.Box(at + new Vector3(0f, 1.05f, 0f), new Vector3(2.05f, 1.05f, 0.95f), Quaternion.identity);
        body.Box(at + new Vector3(-0.95f, 1.05f, 0f), new Vector3(0.35f, 0.95f, 0.88f), Quaternion.identity);
        body.Box(at + new Vector3(0.95f, 1.08f, 0f), new Vector3(0.35f, 1.0f, 0.90f), Quaternion.identity);
        // the hump at the shoulders, which is what makes it read as a buffalo and not a cow
        body.Box(at + new Vector3(0.45f, 1.62f, 0f), new Vector3(0.8f, 0.35f, 0.72f), Quaternion.identity);

        // legs
        foreach (var off in new[] { new Vector3(0.78f, 0f, 0.32f), new Vector3(0.78f, 0f, -0.32f),
                                    new Vector3(-0.72f, 0f, 0.32f), new Vector3(-0.72f, 0f, -0.32f) })
        {
            body.Cylinder(at + off + new Vector3(0f, 0.52f, 0f), 0.13f, 1.05f, Quaternion.identity, 7);
            body.Box(at + off + new Vector3(0f, 0.05f, 0.02f), new Vector3(0.24f, 0.11f, 0.30f), Quaternion.identity);
        }
        // tail
        body.Cylinder(at + new Vector3(-1.10f, 0.95f, 0f), 0.035f, 0.95f, Quaternion.Euler(0f, 0f, 12f), 5);

        // neck and head, carried low and forward
        body.Box(at + new Vector3(1.20f, 1.30f, 0f), new Vector3(0.55f, 0.62f, 0.55f), Quaternion.Euler(0f, 0f, -28f));
        head.Box(at + new Vector3(1.62f, 1.02f, 0f), new Vector3(0.72f, 0.46f, 0.42f), Quaternion.Euler(0f, 0f, -10f));
        head.Box(at + new Vector3(1.95f, 0.92f, 0f), new Vector3(0.26f, 0.30f, 0.34f), Quaternion.identity);
        // ears
        head.Box(at + new Vector3(1.55f, 1.18f, 0.26f), new Vector3(0.20f, 0.09f, 0.06f), Quaternion.Euler(0f, 0f, 20f));
        head.Box(at + new Vector3(1.55f, 1.18f, -0.26f), new Vector3(0.20f, 0.09f, 0.06f), Quaternion.Euler(0f, 0f, 20f));
        // horns: out, then back and up
        foreach (int side in new[] { -1, 1 })
        {
            var a = at + new Vector3(1.55f, 1.22f, side * 0.20f);
            var b = a + new Vector3(0.10f, 0.16f, side * 0.28f);
            var c = b + new Vector3(-0.22f, 0.24f, side * 0.20f);
            head.Bar(a, b, 0.055f);
            head.Bar(b, c, 0.040f);
        }

        body.Build(root, "buffalo body", hide);
        head.Build(root, "buffalo head and horns", dark);
        Debug.Log("[FARM] buffalo at " + at.ToString("F1"));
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

    static void BuildPlayer(Transform root)
    {
        var player = new GameObject("Farm player");
        player.transform.SetParent(root, false);
        player.transform.position = new Vector3(RoadX, 0f, 30f);

        var camGo = new GameObject("Farm camera");
        camGo.transform.SetParent(player.transform, false);
        camGo.transform.position = new Vector3(RoadX, 1.66f, 30f);
        camGo.transform.rotation = Quaternion.Euler(-3f, 180f, 0f);
        camGo.tag = "MainCamera";

        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 1400f;
        cam.allowHDR = true;
        cam.allowMSAA = true;
        camGo.AddComponent<AudioListener>();

        var game = player.AddComponent<FarmGame>();
        game.eye = camGo.transform;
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

    class Buf
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> norms = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> tris = new List<int>();

        // The normal is the whole reason this takes an outward reference. The first two farm builds came
        // back almost black with only the sky lit: every horizontal face had its normal pointing at the
        // ground, so the sun lit the underside of the world and the camera saw the unlit side of it.
        // A horizontal face now points up, and a face belonging to a solid points away from that solid.
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 scale, Vector3? outwardFrom = null)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            if (outwardFrom.HasValue)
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
            // both windings, so a surface is lit from either side instead of vanishing
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 1);
            tris.Add(i); tris.Add(i + 3); tris.Add(i + 2);
        }

        public void Box(Vector3 centre, Vector3 size, Quaternion rot)
        {
            var h = size * 0.5f;
            Vector3 P(float x, float y, float z) { return centre + rot * new Vector3(x * h.x, y * h.y, z * h.z); }
            Quad(P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1), new Vector2(size.x, size.z), centre);
            Quad(P(-1, -1, 1), P(1, -1, 1), P(1, -1, -1), P(-1, -1, -1), new Vector2(size.x, size.z), centre);
            Quad(P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1), new Vector2(size.z, size.y), centre);
            Quad(P(1, -1, 1), P(1, 1, 1), P(1, 1, -1), P(1, -1, -1), new Vector2(size.z, size.y), centre);
            Quad(P(-1, -1, 1), P(-1, 1, 1), P(1, 1, 1), P(1, -1, 1), new Vector2(size.x, size.y), centre);
            Quad(P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), P(-1, -1, -1), new Vector2(size.x, size.y), centre);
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

        public void Build(Transform parent, string name, Material material)
        {
            if (verts.Count == 0) return;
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
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }
    }
}
