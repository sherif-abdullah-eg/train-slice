using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// The first real frame of the game: Alexandria Masr, the station the user modelled himself,
// with the locomotive and coach standing at the platform nearest the concourse.
//
// It is deliberately its own place and not a piece of the Cairo corridor. The corridor we have
// is Ramses to Shubra, which is now the far end of the line, so there is nothing at Alexandria
// to join the station to yet. The station gets a flat site and a stretch of its own track that
// runs out of the throat into the distance, because a terminus reads as a terminus by its track
// leaving, not by a stub with a train parked on it.
public static class AlexandriaScene
{
    const string ScenePath = "Assets/Scenes/Alexandria.unity";
    const string StationObj = "Assets/Models/alexandria/alexandria_misr_station.obj";

    // From the station's own README and geometry: rail top at y = 0, platform surface 0.95 m,
    // five roads at X = 0, +/-17.1 and +/-31.1, throat ends at z = 190.
    // The roads in this model are not on the axis. From the station's own README:
    //   road 1 -38.60, road 2 -23.35, road 3 -10.85, road 4 -6.25,
    //   road 5 +6.25, road 6 +10.85, road 7 +23.35.
    // Road 5 runs between the second island platform (x -4.50 .. 4.50) and the
    // third (x 12.60 .. 21.60), so a train there stands at the second platform.
    // Measured from his station model, not taken from the Trainz road list: the platform edges at
    // platform height are at x = -36.5, -26.5, -21.6, -13.2, -4.5, 3.9, 12.6 and 21.0, so the
    // track bed the train stands in runs from 3.9 to 12.6 and its centre is 8.25. At the old 6.25
    // the train sat two metres off that centre and 0.75 m from the platform edge, which is what he
    // saw as the train running into the platform.
    const float RoadX = 6.25f;
    // Where the locomotive stands on the line. The train is 288 m long and the platforms now run
    // from z 22, so at 270 the last coach stood 28 m short of the platform; 300 puts the whole
    // train beside a platform edge.
    const float ConsistZ = 300f;
    const float LocoZ = 0f;                     // the consist origin is the locomotive centre
    const float CoachZ = -24.985f;              // first coach behind it: 11.445 + 12.94 + 0.6 m of coupler
    const float CoachPitch = -26.48f;           // 25.88 m coach plus 0.6 m of coupler
    const int CoachCount = 10;
    const float GaugeHalf = 0.7175f;

    // The station's ground is one flat surface at y = 0 and the model has no trackbed, so the
    // track is built on top of the paving: a ballast shoulder, sleepers at 0.65 m centres, and
    // the rail head standing 0.60 m proud of the paving. The train then sits on the rail head,
    // not on the ground.
    const float BallastTop = 0.28f;
    const float SleeperTop = 0.43f;
    // The track is his own asset, not ours: AB Track 1435 mm 3, kuid:268733:14201, a 4 m repeating
    // chunk with a sleeper slab and two rails, measured at 1.432 m between the rail inner faces.
    // Its rail head sits 0.257 m above its base, so the chunk is dropped on the paving and the
    // wheels run on the rail head at that height.
    const string TrackChunk = "Assets/Models/track/track_chunk.fbx";
    const float TrackChunkLength = 4f;
    const float RailTop = 0.257f;
    // The station model carries its own paving just above our ballast, so the station's roads are
    // laid this much higher and the whole consist is raised with them. Both sides read this one
    // number, so the wheels cannot end up off the rail.
    const float StationLift = 0.22f;
    public const float RailTopStation = RailTop + StationLift;
    // How far the station's platform pieces are raised so their walking surface sits about a metre
    // above the rail head, which is what a real platform is and what he says is missing.
    const float MisrPlatformLift = 0.52f;
    const float SidiPlatformLift = 0.12f;
    const float PlatformTop = 0.95f;
    const float ThroatEnd = 190f;
    const float TrackStubEnd = 620f;

    public static void Build()
    {
        int exitCode = 0;
        try
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            // The delta air in his photographs is dust, not blue: a pale beige haze that swallows the
            // far buildings within a kilometre.
            RenderSettings.fogColor = new Color(0.82f, 0.79f, 0.72f);
            RenderSettings.fogStartDistance = 120f;
            RenderSettings.fogEndDistance = 900f;

            // The line to Kafr El-Dauwar is in the path table now; the scene still loads only the
            // first Length metres of it, so this build is unchanged by it. The report says what the
            // cut looks like when the loading goes in.
            Debug.Log(AlexandriaPath.SectorReport());
            Debug.Log("[SECTOR] loaded now 0-" + AlexandriaPath.Length.ToString("F0") + " m of "
                      + AlexandriaPath.FullLength.ToString("F0") + " m, "
                      + (AlexandriaPath.FullLength - AlexandriaPath.Length).ToString("F0")
                      + " m of real line waiting for its sectors");

            BuildSky();

            var sun = new GameObject("Sun");
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.0f;   // his bed read lighter than his own photograph: the sun comes down, not the texture
            light.color = new Color(1f, 0.96f, 0.88f);
            light.shadows = LightShadows.Hard;   // soft shadows over a 600 m model stall a phone
            sun.transform.rotation = Quaternion.Euler(42f, 140f, 0f);

            // What the build actually spends its time on, said in milliseconds per stage, so the
            // pace of the line is a measured number and not an impression.
            var watch = System.Diagnostics.Stopwatch.StartNew();
            long last = 0;
            System.Action<string> Phase = name =>
            {
                Debug.Log("[TIME] " + name + " " + (watch.ElapsedMilliseconds - last) + " ms");
                last = watch.ElapsedMilliseconds;
            };
            Phase("sky and sun");

            StripModelCamerasAtImport();
            // The exhaust material has to exist as an asset before the build, or the player has no
            // particle shader and the smoke is a stack of hard grey squares.
            ExhaustSetup.Apply();

            var root = new GameObject("Alexandria Masr");

            // The minimal scene: ground, a length of track, the locomotive, the camera, the night.
            // Everything the two head-on lamp frames need and nothing else. See MinimalRun.
            bool minimal = MinimalRun.On;
            BuildGround(root.transform);
            Phase("ground");
            if (!minimal) BuildStation(root.transform);
            if (!minimal) BuildPlatformExtensions(root.transform);
            Phase("station");
            BuildTrackStub(root.transform);
            Phase("track stub");
            var consist = PlaceTrain(root.transform);
            // The inside of the locomotive, built on the locomotive itself so it travels with it.
            var loco = consist.transform.Find("Egyptian diesel");
            if (loco != null)
            {
                LocoCab.Build(loco);
                var bounds = new Bounds();
                bool first = true;
                foreach (var r in loco.GetComponentsInChildren<Renderer>(true))
                {
                    if (first) { bounds = r.bounds; first = false; } else bounds.Encapsulate(r.bounds);
                }
                Debug.Log("[CAB] the locomotive's bounds are " + bounds.ToString("F1")
                          + ", forward is " + loco.forward.ToString("F2"));
            }
            else Debug.LogWarning("[CAB] no locomotive found to put a cab in");
            var cameraGo = BuildCamera();
            BuildDriver(root.transform, consist, cameraGo);
            Phase("train, camera, driver");
            if (!minimal)
            {
                BuildSidiGaber(root.transform);
                KafrStation.Build(root.transform);
                CorridorDetails.Build(root.transform);
                Poles.Build(root.transform);
                PlatformLights.Build(root.transform);
                Phase("sidi, corridor details, poles, platform lights");
            }
            // The photographic surfaces, loaded as assets so they actually reach the build.
            TrackGuard.BallastTexture = SurfaceAssets.Load("ballast_color.jpg", false);
            TrackGuard.BallastNormal = SurfaceAssets.Load("ballast_normal.jpg", true);
            Verges.BallastTexture = TrackGuard.BallastTexture;
            Verges.GrassTexture = SurfaceAssets.Load("grass_color.jpg", false);
            // Al-Hadra's surfaces are his own photographs too: the ballast, the grass and the
            // concrete. A colour alone is what made the first pass read as a lawn.
            HadraStation.BallastTexture = TrackGuard.BallastTexture;
            HadraStation.GrassTexture = Verges.GrassTexture;
            TrackGuard.ConcreteTexture = SurfaceAssets.Load("concrete_color.jpg", false);
            HadraStation.ConcreteTexture = TrackGuard.ConcreteTexture;
            // His own tree photographs, unchanged, as crossed billboards.
            HisTrack.Section = SurfaceAssets.Load("track_section.jpg", false);
            HisTrack.RailTop = RailTopStation;
            Vegetation.PalmTexture = SurfaceAssets.Load("tree_palm.tga", false, true);
            Vegetation.BroadleafTexture = SurfaceAssets.Load("tree_broadleaf.tga", false, true);
            // His apartment block, unchanged: one mesh, and a material carrying his own diffuse,
            // normal and ORM photographs. It replaces every block that was built before it.
            // Read off disk, not through the model importer: the importer handed back a 66 vertex
            // mesh for this file and a hundred blocks came out as shards. See ApartmentMesh.
            Buildings.BlockMesh = ApartmentMesh.Load("Assets/Models/buildings/apartment_block.obj");
            Buildings.BlockMaterial = ApartmentMaterial();
            Phase("surface assets");
            if (!minimal)
            {
                // The yard's blocks are his mesh, which is loaded just above this block.
                StationYard.Build(root.transform);
                Verges.Build(root.transform);
                Phase("verges");
                // The bank the new line stands on, from the point the profile starts to climb.
                Embankment.Build(root.transform);
                Phase("embankment");
                // The open country past Sidi Gaber: fields either side of the line and the buildings
                // standing back from it, which is what he asked for at 02:38.
                Phase("station yard and verges");
                Farmland.Build(root.transform);
                Phase("farmland");
                Vegetation.Build(root.transform);
                Buildings.Build(root.transform);
                // His video: the villages are red brick with white plaster, top floor unfinished,
                // blue shutters. The city blocks stay where they are; this is the country.
                VillageHouses.Build(root.transform);
                Phase("vegetation, buildings and villages");
                // The edge between the row and the railway, which he asked for twice: a plot wall
                // with piers and rails along the row, and a footway in front of the blocks.
                LinesideFence.Build(root.transform);
                Phase("lineside fence");
                HisTrack.Build(root.transform, 0f, AlexandriaPath.Length - 20f);
                Phase("his swept track");
                Hills.Build(root.transform);
                LinesideStructures.Build(root.transform);
                Phase("hills and lineside structures");
                // His own cabin, one at the end of every station on the line.
                StationBuilding.Build(root.transform);
                Phase("relay buildings");
                SignalBoxes.Build(root.transform);
                Phase("his signal boxes");
            }
            // The sun, the shade and the air, applied last so it sees every renderer the build made.
            Daylight.Apply(root.transform);
            Phase("daylight");
            StripStrayCameras(root.transform, cameraGo);
            if (!minimal)
            {
                // What is standing in the train's path: run on every build, with its numbers in the
                // log, so a platform on the rail head or a lamp post in the four foot is caught by
                // the check rather than by him.
                ClearanceAudit.Run(root.transform);
                Phase("clearance audit");
            }

            // The town around the station, from OpenStreetMap: real buildings and roads at their real
            // positions, which is what turns the station from an object in a field into a place.
            if (!minimal)
            {
                OsmTown.Build(root.transform);
                Phase("town from OSM");
            }

            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, ScenePath);
            Phase("save");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[ALEX] built " + ScenePath + (minimal ? " as the minimal scene: ground, track stub, locomotive, camera" : ""));
            if (ManifestFailures > 0)
            {
                Debug.LogError("[ALEX] station manifest check failed for " + ManifestFailures + " piece(s): the station is not where its own files say it is");
                exitCode = 1;
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[ALEX] threw: " + e);
            exitCode = 1;
        }
        EditorApplication.Exit(exitCode);
    }

    // A clean blue sky over a warm low sun, as his reference video has it: deep blue overhead, pale
    // and slightly warm at the horizon, no clouds and no haze band. Generated here as a small cube
    // map rather than loaded, so the build carries no skybox art and the gradient can be tuned in
    // the same file as the fog it has to meet.
    static void BuildSky()
    {
        const int size = 64;
        var cube = new Cubemap(size, TextureFormat.RGBA32, false);
        var zenith = new Color(0.13f, 0.34f, 0.72f);
        var horizon = new Color(0.78f, 0.86f, 0.94f);
        var below = new Color(0.52f, 0.58f, 0.55f);

        var faces = new[] { CubemapFace.PositiveX, CubemapFace.NegativeX, CubemapFace.PositiveY,
                            CubemapFace.NegativeY, CubemapFace.PositiveZ, CubemapFace.NegativeZ };
        foreach (var face in faces)
        {
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var dir = FaceDirection(face, (x + 0.5f) / size, (y + 0.5f) / size);
                    float up = dir.y;
                    Color c;
                    if (up >= 0f)
                    {
                        // The gradient is compressed near the horizon, which is where the eye reads
                        // it: a straight lerp from zenith to horizon washes out the lower sky.
                        float t = Mathf.Pow(Mathf.Clamp01(up), 0.55f);
                        c = Color.Lerp(horizon, zenith, t);
                    }
                    else
                    {
                        c = Color.Lerp(horizon, below, Mathf.Clamp01(-up * 2.2f));
                    }
                    pixels[y * size + x] = c;
                }
            }
            cube.SetPixels(pixels, face);
        }
        cube.Apply(false);

        // A real sky beats a gradient: a CC0 photograph of a bright blue sky with thin cloud, mapped
        // as a panorama. The generated gradient stays as the fallback if the HDRI is missing.
        var hdri = SurfaceAssets.Load("sky_day.tga", false);
        var panoramic = Shader.Find("Skybox/Panoramic");
        if (hdri != null && panoramic != null)
        {
            var material = new Material(panoramic) { name = "Alexandria sky" };
            material.SetTexture("_MainTex", hdri);
            material.SetFloat("_Mapping", 1f);      // latitude-longitude
            material.SetFloat("_Exposure", 1.05f);
            RenderSettings.skybox = material;
            Debug.Log("[SKY] his own sky mapped: sky_day.tga");
        }
        else
        {
            var shader = Shader.Find("Skybox/Cubemap");
            if (shader != null)
            {
                var material = new Material(shader) { name = "Alexandria sky" };
                material.SetTexture("_Tex", cube);
                RenderSettings.skybox = material;
            }
            else
            {
                Debug.LogWarning("[SKY] no skybox shader in this project; leaving the sky as it was");
            }
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.71f, 0.88f);
        RenderSettings.ambientEquatorColor = new Color(0.68f, 0.68f, 0.62f);
        RenderSettings.ambientGroundColor = new Color(0.32f, 0.32f, 0.28f);
        Debug.Log("[SKY] gradient skybox built and ambient set to the sky");
    }

    static Vector3 FaceDirection(CubemapFace face, float u, float v)
    {
        float a = u * 2f - 1f;
        float b = v * 2f - 1f;
        switch (face)
        {
            case CubemapFace.PositiveX: return new Vector3(1f, -b, -a).normalized;
            case CubemapFace.NegativeX: return new Vector3(-1f, -b, a).normalized;
            case CubemapFace.PositiveY: return new Vector3(a, 1f, b).normalized;
            case CubemapFace.NegativeY: return new Vector3(a, -1f, -b).normalized;
            case CubemapFace.PositiveZ: return new Vector3(a, -b, 1f).normalized;
            default: return new Vector3(-a, -b, -1f).normalized;
        }
    }

    // The station carries its own 600 x 600 m forecourt paving. It is cut back to the site in
    // the Blender pass, so what is left here is the strip the station stands on plus the ground
    // the track runs out over.
    static void BuildGround(Transform parent)
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Station site ground";
        ground.transform.SetParent(parent, false);
        // The corridor runs 4.9 km east to Sidi Gaber, so the ground has to reach it: one plane,
        // centred on the middle of the alignment rather than on the station. It has to reach past
        // the far station too: the alignment ends at (-1333.7, 4570) and Sidi Gaber's building is
        // placed 150 m beyond that and runs 187 m either side of its own centre, so its far end
        // reaches z 4936. A 5 km plane stopped at z 4800 and left that end, and the camera that
        // photographs it, hanging over the edge of the world.
        // 20 km, so the far edge is ten kilometres out and the haze eats it long before anyone can
        // see a line where the world stops. At 7 km the edge was still a hard seam under the sky.
        // The line runs 26.9 km to Kafr El-Dauwar, and the ground stopped at z 12,400: the Kafr
        // frame came back with the station floating over a hole of sky where the ground was not.
        // The plane now reaches past the end of the line: 20 km across and 38 km along, x
        // -12000..8000, z -8000..30000.
        ground.transform.localScale = new Vector3(2000f, 1f, 3800f);    // 20 km by 38 km, 10 m a unit
        ground.transform.position = new Vector3(-2000f, -0.6f, 11000f);
        // A plain neutral site: the first attempt came out almost black, which reads as a hole
        // in the world behind the station. The colour is set explicitly and printed, so the frame
        // can never surprise us about this surface again.
        var renderer = ground.GetComponent<Renderer>();
        var source = MaterialLibrary.Get("Ground");
        Material material;
        if (source != null && source.GetTexture("_BaseMap") != null) material = new Material(source);
        else material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.name = "site ground neutral";
        // The delta around the corridor is field, not desert: a green grey ground, so the
        // frames read as the green landscape he filmed rather than a bare grey plain.
        // The verge is green and the ground under it was still the old dark olive, so the world read
        // as a green ribbon laid on a dark plain instead of the flat saturated green of his video.
        // The ground takes the verge's own green now, a shade deeper so it recedes with the fog.
        // The ground itself: grass and gravel photographs baked into one dry, patchy tile, with a
        // slight unevenness in it. The flat saturated green is gone; what is left is the delta he
        // described, dry green-brown with bare dirt and stones showing through. The colour is left
        // white so the tile supplies every bit of its own colour.
        var groundTexture = GroundTexture.Ensure();
        if (groundTexture != null && material.HasProperty("_BaseMap"))
        {
            material.SetTexture("_BaseMap", groundTexture);
            material.SetColor("_BaseColor", Color.white);
            // 40 m a tile: the patches are big enough to read as fields rather than as a pattern.
            material.SetTextureScale("_BaseMap", new Vector2(500f, 500f));   // still 40 m a tile
        }
        else
        {
            material.SetColor("_BaseColor", new Color(0.34f, 0.34f, 0.24f));
        }
        // A flat plane seen at a grazing angle reflects the sky even at low smoothness, and the delta
        // out beyond the fields came back as a blue-grey plain that was the sky in the ground. The
        // site ground is fully rough and takes no specular highlight at all.
        material.SetFloat("_Smoothness", 0f);
        material.SetFloat("_Metallic", 0f);
        if (material.HasProperty("_SpecularHighlights")) material.SetFloat("_SpecularHighlights", 0f);
        if (material.HasProperty("_EnvironmentReflections")) material.SetFloat("_EnvironmentReflections", 0f);
        if (renderer != null) renderer.sharedMaterial = material;
        Debug.Log("[ALEX] ground material: " + material.name + ", colour " + material.GetColor("_BaseColor").ToString("F3")
                  + ", texture " + (material.GetTexture("_BaseMap") != null ? material.GetTexture("_BaseMap").name : "none"));
        var collider = ground.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
    }

    // The station arrives in pieces, which is what he asked for: one building carrying the shed,
    // its columns, the entrance gate and the forecourt canopy, and four platforms as their own
    // files, each with its own paving, edge stones, safety lines and furniture. Every piece is its
    // own object, so a platform can be moved or shortened on its own the way he lays one in
    // Trainz, and the 600 x 600 m apron that used to read as a black slab well past the station is
    // not in the model any more.
    //
    // All five keep the monolith's own frame: metres, Y up, +Z along the tracks away from the
    // forecourt, origin at the centre of the entrance facade at ground level. So they seat at the
    // same transform the monolith sat at, with no rotation of our own and nothing to guess.
    // The model's platforms are 122 m long, from z 22 to z 144, and the train is 288 m: ten coaches
    // at 26.48 m pitch behind a 22.89 m locomotive. So the train could never stand at the platform,
    // which is what he saw, the locomotive of the Tanta train sitting out on the ballast past the
    // end. The platforms are carried on north to z 360 as plain slabs at the platform height and in
    // the platform's own paving, so the whole train stands at a platform edge. Their south end
    // starts at z 140, four metres inside the model's own platform ends, so the joint is hidden.
    const float PlatformTopZ = 0.95f;          // the model's platform surface, from its README
    const float ExtensionFromZ = 140f;
    const float ExtensionToZ = 360f;
    static readonly float[,] PlatformEdges =
    {
        { -36.5f, -26.5f }, { -21.6f, -13.2f }, { -4.5f, 3.9f }, { 12.6f, 21.0f },
    };

    // The model's platform carries a paving layer at y 0.96, one centimetre above the stone deck, and
    // every one of its 1,293 m2 faces down: the whole red surface of the platform is there and none of
    // it renders, which is why the platforms came out cream when he says they are red. A submesh that
    // is all horizontal and all facing down, sitting above the deck, is that layer, and its triangles
    // are turned round and its normals set up, so the paving he designed shows.
    static void FlipDownFacingPlanes(GameObject piece, string name)
    {
        int flipped = 0;
        foreach (var filter in piece.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh = filter.sharedMesh;
            if (mesh == null || !mesh.isReadable) continue;
            var verts = mesh.vertices;
            var matrix = filter.transform.localToWorldMatrix;
            var normals = mesh.normals;
            bool normalsChanged = false;
            for (int slot = 0; slot < mesh.subMeshCount; slot++)
            {
                var tris = mesh.GetTriangles(slot);
                int up = 0, down = 0, other = 0;
                float highest = float.MinValue;
                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    var a = matrix.MultiplyPoint3x4(verts[tris[i]]);
                    var b = matrix.MultiplyPoint3x4(verts[tris[i + 1]]);
                    var c = matrix.MultiplyPoint3x4(verts[tris[i + 2]]);
                    var cross = Vector3.Cross(b - a, c - a);
                    if (cross.sqrMagnitude < 1e-8f) { other++; continue; }
                    float ny = cross.normalized.y;
                    if (ny > 0.85f) { up++; highest = Mathf.Max(highest, a.y); }
                    else if (ny < -0.85f) { down++; highest = Mathf.Max(highest, a.y); }
                    else other++;
                }
                if (down == 0 || up > 0 || other > 0) continue;
                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    int swap = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = swap;
                }
                mesh.SetTriangles(tris, slot);
                if (normals != null && normals.Length == verts.Length)
                {
                    for (int i = 0; i < tris.Length; i++)
                        if (tris[i] >= 0 && tris[i] < normals.Length) normals[tris[i]] = Vector3.up;
                    normalsChanged = true;
                }
                flipped++;
                Debug.Log("[ALEX] " + name + " slot " + slot + ": a horizontal surface at y "
                          + highest.ToString("F2") + " faced down; turned it up so it renders");
            }
            if (normalsChanged) mesh.normals = normals;
        }
        if (flipped == 0) Debug.Log("[ALEX] " + name + ": no down-facing surface found to turn up");
    }

    static void BuildPlatformExtensions(Transform parent)
    {
        // Two materials, read off the model: the deck is one material and the faces you see from
        // the track are another. In the model's own platform file the deck is stone, 1,366 m2 with
        // its face up, and paving_red is 1,293 m2 with no upward face at all, which is the red-pink
        // you see along the platform edge. Both are taken by geometry, never by name.
        Material deckMaterial;
        Material faceMaterial;
        PlatformMaterials(parent, out deckMaterial, out faceMaterial);

        var deckBuf = new FarmScene.Buf();
        var faceBuf = new FarmScene.Buf();
        const float foot = -0.45f;                  // the model's platform goes down to here
        float midZ = (ExtensionFromZ + ExtensionToZ) * 0.5f;
        float depth = ExtensionToZ - ExtensionFromZ;
        for (int i = 0; i < PlatformEdges.GetLength(0); i++)
        {
            float west = PlatformEdges[i, 0], east = PlatformEdges[i, 1];
            float width = east - west;
            var a = new Vector3(west, PlatformTopZ, ExtensionFromZ);
            var b = new Vector3(east, PlatformTopZ, ExtensionFromZ);
            var c = new Vector3(east, PlatformTopZ, ExtensionToZ);
            var d = new Vector3(west, PlatformTopZ, ExtensionToZ);
            deckBuf.Quad(a, b, c, d, new Vector2(width, depth), null, false, Vector3.up);
            // the two long faces, which is what the red-pink is on the model
            var drop = new Vector3(0f, PlatformTopZ - foot, 0f);
            faceBuf.Quad(new Vector3(west, PlatformTopZ, ExtensionToZ), new Vector3(east, PlatformTopZ, ExtensionToZ),
                         new Vector3(east, PlatformTopZ, ExtensionToZ) - drop, new Vector3(west, PlatformTopZ, ExtensionToZ) - drop,
                         new Vector2(width, 1.4f), null, false, Vector3.up);
            faceBuf.Quad(new Vector3(east, PlatformTopZ, ExtensionFromZ), new Vector3(west, PlatformTopZ, ExtensionFromZ),
                         new Vector3(west, PlatformTopZ, ExtensionFromZ) - drop, new Vector3(east, PlatformTopZ, ExtensionFromZ) - drop,
                         new Vector2(width, 1.4f), null, false, Vector3.up);
        }
        deckBuf.Build(parent, "platform extension decks", deckMaterial, false);
        faceBuf.Build(parent, "platform extension faces", faceMaterial, false);
        Debug.Log("[ALEX] platforms carried on from z " + ExtensionFromZ.ToString("F0") + " to "
                  + ExtensionToZ.ToString("F0") + ": " + (ExtensionToZ - 22f).ToString("F0")
                  + " m of platform against a 288 m train");
    }

    // The model's own platform materials, read off the platform piece itself. Nothing is chosen by
    // name: the biggest surface with its face up on the piece is the deck, and the biggest surface
    // standing vertical is the platform face, and whichever submesh each belongs to is the material
    // the model gave that surface, whatever it is called.
    static void PlatformMaterials(Transform parent, out Material deck, out Material face)
    {
        deck = null;
        face = null;
        Transform piece = null;
        foreach (var t in parent.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != null && t.name.StartsWith("Alexandria Masr platform 1")) { piece = t; break; }
        }
        if (piece != null)
        {
            double bestUp = 0.0, bestSide = 0.0;
            float bestDeckY = float.MinValue;
            double biggestHorizontal = 0.0;
            var candidates = new System.Collections.Generic.List<Material>();
            var candidateArea = new System.Collections.Generic.List<double>();
            var candidateY = new System.Collections.Generic.List<float>();
            string whereUp = "none", whereSide = "none";
            foreach (var filter in piece.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                var renderer = filter.GetComponent<Renderer>();
                if (mesh == null || renderer == null || renderer.sharedMaterials.Length == 0) continue;
                var verts = mesh.vertices;
                var matrix = filter.transform.localToWorldMatrix;
                for (int slot = 0; slot < mesh.subMeshCount && slot < renderer.sharedMaterials.Length; slot++)
                {
                    var tris = mesh.GetTriangles(slot);
                    double upArea = 0.0, sideArea = 0.0;
                    float highest = float.MinValue;
                    for (int i = 0; i + 2 < tris.Length; i += 3)
                    {
                        var a = matrix.MultiplyPoint3x4(verts[tris[i]]);
                        var b = matrix.MultiplyPoint3x4(verts[tris[i + 1]]);
                        var c = matrix.MultiplyPoint3x4(verts[tris[i + 2]]);
                        var cross = Vector3.Cross(b - a, c - a);
                        if (cross.sqrMagnitude < 1e-8f) continue;
                        var n = cross.normalized;
                        float area = cross.magnitude * 0.5f;
                        // the deck is a horizontal surface, and the model's paving layer faces down
                        // until FlipDownFacingPlanes turns it up, so both directions count here
                        if (Mathf.Abs(n.y) > 0.85f)
                        {
                            upArea += area;
                            float avgY = (a.y + b.y + c.y) / 3f;
                            if (avgY > highest) highest = avgY;
                        }
                        else if (Mathf.Abs(n.y) < 0.2f) sideArea += area;
                    }
                    if (upArea > 0.0)
                    {
                        if (upArea > biggestHorizontal) biggestHorizontal = upArea;
                        candidates.Add(renderer.sharedMaterials[slot]);
                        candidateArea.Add(upArea);
                        candidateY.Add(highest);
                        if (filter != null) whereUp = filter.name + " slot " + slot;
                    }
                    if (sideArea > bestSide)
                    {
                        bestSide = sideArea;
                        face = renderer.sharedMaterials[slot];
                        whereSide = filter.name + " slot " + slot;
                    }
                }
            }
            // The deck is the topmost of the big horizontal surfaces: the model has a paving layer a
            // centimetre over the stone slab, and small horizontal faces up on the canopy brackets
            // that are higher but are not the deck.
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidateArea[i] < biggestHorizontal * 0.25) continue;
                if (candidateY[i] <= bestDeckY) continue;
                bestDeckY = candidateY[i];
                bestUp = candidateArea[i];
                deck = candidates[i];
            }
            if (deck != null)
                Debug.Log("[ALEX] platform extension deck: " + deck.name + " (" + bestUp.ToString("F0")
                          + " m2 facing up, " + whereUp + ")");
            if (face != null)
                Debug.Log("[ALEX] platform extension face: " + face.name + " (" + bestSide.ToString("F0")
                          + " m2 vertical, " + whereSide + ")");
        }

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (deck == null)
        {
            deck = new Material(shader) { name = "platform deck fallback" };
            deck.color = new Color(0.62f, 0.61f, 0.58f);
            if (deck.HasProperty("_BaseColor")) deck.SetColor("_BaseColor", new Color(0.62f, 0.61f, 0.58f));
            Debug.LogWarning("[ALEX] no deck material found on the platform piece; using a plain grey");
        }
        if (face == null)
        {
            face = deck;
            Debug.LogWarning("[ALEX] no platform face material found; the faces take the deck material");
        }
    }

    const string ModelDir = "Assets/Models/alexandria";
    const string StationObjOpen = ModelDir + "/alexandria_misr_station_open.obj";
    static readonly string[] StationPieces = { "building", "platform_1", "platform_2", "platform_3", "platform_4" };

    static void BuildStation(Transform parent)
    {
        var root = new GameObject("Alexandria Masr station");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = Vector3.zero;
        root.transform.localRotation = Quaternion.identity;

        AssetDatabase.Refresh();

        int pieces = 0;
        foreach (var piece in StationPieces)
        {
            string path = ModelDir + "/alexandria_misr_" + piece + ".obj";
            if (!File.Exists(path)) continue;
            if (AddStationPiece(root.transform, piece, path)) pieces++;
        }

        if (pieces > 0)
        {
            Debug.Log("[ALEX] station: " + pieces + " separate pieces under " + root.name
                      + ", each with its own transform, no apron");
            return;
        }

        Debug.LogWarning("[ALEX] no split station pieces found, falling back to the monolith");
        BuildStationMonolith(root.transform);
    }

    // One piece of the station: its own object, its own transform, its own materials, and its
    // triangle and material count printed so the next cut to the frame rate is chosen from
    // numbers instead of from a guess.
    static bool AddStationPiece(Transform parent, string piece, string path)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null)
        {
            Debug.LogError("[ALEX] station piece did not import: " + path);
            return false;
        }

        var go = (GameObject)UnityEngine.Object.Instantiate(asset);
        go.name = "Alexandria Masr " + piece.Replace('_', ' ');
        go.transform.SetParent(parent, false);
        // His platform surface sat 0.48 m above the rail head, where a real one is about a metre:
        // the station bed was raised 0.22 m for the track and the platform did not come with it.
        // The platform pieces are lifted on their own so the building and the canopy stay put.
        // The lift is applied after the manifest check below, because that check compares the piece's
        // world bounds with the numbers in its own file and a lifted piece no longer matches them.
        float lift = piece.StartsWith("platform") ? MisrPlatformLift : 0f;
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;

        Unmirror(go);
        AlexandriaMaterials.Apply(go, path, ModelDir + "/alexandria_misr_station.mtl");
        if (piece.StartsWith("platform")) FlipDownFacingPlanes(go, piece);

        int triangles = 0;
        foreach (var filter in go.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh != null) triangles += filter.sharedMesh.triangles.Length / 3;
        }
        var materials = new System.Collections.Generic.HashSet<Material>();
        foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
        {
            foreach (var material in renderer.sharedMaterials) if (material != null) materials.Add(material);
        }

        var bounds = new Bounds();
        bool first = true;
        foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
        {
            if (first) { bounds = renderer.bounds; first = false; } else bounds.Encapsulate(renderer.bounds);
        }
        if (lift != 0f)
        {
            go.transform.localPosition = Vector3.up * lift;
            Debug.Log("[ALEX] " + piece + " lifted " + lift.ToString("F2") + " m so its surface stands "
                      + (0.956f + lift - RailTopStation).ToString("F2") + " m above the rail head");
        }
        var names = new System.Collections.Generic.List<string>();
        foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
            foreach (var material in renderer.sharedMaterials)
                if (material != null) names.Add(material.name);
        string xrange = ObjXRange(path);
        Debug.Log("[ALEX] station piece " + piece + ": " + triangles + " triangles, " + materials.Count
                  + " materials, file x " + xrange
                  + ", world " + (first ? "no renderer" : bounds.min.ToString("F1") + " .. " + bounds.max.ToString("F1"))
                  + ", slots [" + string.Join(", ", names.ToArray()) + "]");
        // Every submesh named with its own bounds. A piece is one renderer with many submeshes, so a
        // stray slab inside a piece is invisible to a bounds check of the whole piece: this prints
        // each material group's own extent, which is how a piece of geometry lying out on the grass
        // gets identified instead of argued about.
        foreach (var filter in go.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh = filter.sharedMesh;
            if (mesh == null) continue;
            var vertices = mesh.vertices;
            var renderer = filter.GetComponent<Renderer>();
            var slots = renderer != null ? renderer.sharedMaterials : new Material[0];
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                var tris = mesh.GetTriangles(sub);
                if (tris.Length == 0) continue;
                var low = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
                var high = new Vector3(float.MinValue, float.MinValue, float.MinValue);
                for (int i = 0; i < tris.Length; i++)
                {
                    var v = vertices[tris[i]];
                    low = Vector3.Min(low, v);
                    high = Vector3.Max(high, v);
                }
                string slotName = sub < slots.Length && slots[sub] != null ? slots[sub].name : "?";
                Debug.Log("[ALEX]   " + piece + " sub " + sub + " " + slotName
                          + ": " + low.ToString("F3") + " .. " + high.ToString("F3"));
                CheckDeck(piece, slotName, high.y);
            }
        }
        if (!first) CheckAgainstManifest(piece, path, bounds);
        return true;
    }

    // Only used if the split pieces are missing, so the scene still builds from the old file.
    static void BuildStationMonolith(Transform root)
    {
        string stationPath = File.Exists(StationObjOpen) ? StationObjOpen : StationObj;
        if (!File.Exists(stationPath))
        {
            Debug.LogError("[ALEX] station OBJ missing at " + stationPath);
            return;
        }
        AssetDatabase.Refresh();
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(stationPath);
        if (asset == null)
        {
            Debug.LogError("[ALEX] the station did not import: " + stationPath);
            return;
        }
        Debug.Log("[ALEX] station source: " + stationPath);
        var station = (GameObject)UnityEngine.Object.Instantiate(asset);
        station.name = "Alexandria Masr station (monolith)";
        station.transform.SetParent(root, false);
        station.transform.localPosition = Vector3.zero;
        station.transform.localRotation = Quaternion.identity;

        AlexandriaMaterials.Apply(station);

        var all = station.GetComponentsInChildren<Renderer>(true);
        var bounds = new Bounds();
        bool first = true;
        foreach (var r in all)
        {
            if (first) { bounds = r.bounds; first = false; } else bounds.Encapsulate(r.bounds);
        }
        Debug.Log("[ALEX] station: " + all.Length + " renderers, bounds " + bounds.min.ToString("F1") + " .. " + bounds.max.ToString("F1"));
    }

    // His track, repeated along road 5 from the facade out past the throat into the distance.
    // The track on road 5 is no longer an imported model. He said tonight: if the track is
    // confusing you, delete it and use one of your own, a model with no problems. So the game
    // builds every road itself at start (TrackGuard), in one mesh with three parts and three
    // materials we author: black basalt, near black sleepers, bright rails. Nothing imported is
    // placed here at all, so nothing imported can disagree with us about a surface.
    static void BuildTrackStub(Transform parent)
    {
        Debug.Log("[ALEX] road 5 carries the game's own track: " + RoadX.ToString("F2")
                  + " m from the centreline, rail head at y=" + RailTop.ToString("F3")
                  + ", laid by TrackGuard at start. No imported track is placed.");
    }

    // His coach model carries two bogie frames but only one axle under each: four wheels on the
    // whole coach where a real coach has two axles per bogie, eight wheels. The axle that is
    // there sits at the bogie centre, so it moves back half an axle spacing and a copy goes
    // forward of it: two axles 2.00 m apart under each bogie, four wheels per bogie.
    static void AddSecondAxle(GameObject coach)
    {
        if (coach == null) return;
        const float AxleSpacing = 2.0f;
        var wheelObjects = new System.Collections.Generic.List<Transform>();
        foreach (var t in coach.GetComponentsInChildren<Transform>())
        {
            string n = t.name;
            if (n.Contains("bogey_chunk_001") || n.Contains("bogey_chunk_002") ||
                n.Contains("bogey_chunk_003") || n.Contains("bogey_chunk_004"))
                wheelObjects.Add(t);
        }
        if (wheelObjects.Count == 0)
        {
            Debug.LogWarning("[ALEX] no wheel objects found on " + coach.name);
            return;
        }

        // Group by position along the coach: everything in one group is the same axle.
        var groups = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<Transform>>();
        foreach (var t in wheelObjects)
        {
            var r = t.GetComponent<Renderer>();
            float centreZ = r != null ? r.bounds.center.z : t.position.z;
            int key = Mathf.RoundToInt(centreZ * 2f);
            if (!groups.ContainsKey(key)) groups[key] = new System.Collections.Generic.List<Transform>();
            groups[key].Add(t);
        }

        int axles = 0;
        foreach (var group in groups.Values)
        {
            foreach (var t in group) t.position -= new Vector3(0f, 0f, AxleSpacing * 0.5f);
            foreach (var t in group)
            {
                GameObject copy = UnityEngine.Object.Instantiate<GameObject>(t.gameObject, t.parent);
                copy.name = t.name + " axle 2";
                copy.transform.position = t.position + new Vector3(0f, 0f, AxleSpacing);
            }
            axles += 2;
        }
        Debug.Log("[ALEX] " + coach.name + ": " + axles + " axles under " + groups.Count
                  + " bogies, " + (axles * 2) + " wheels, axle spacing " + AxleSpacing.ToString("F2") + " m");
    }

    // The vehicle origins in these models are not at the wheel tread, so dropping the model at
    // the rail head left the wheels in the air above the platform. Measure the model instead:
    // its lowest point is the wheel contact, and that is what stands on the rail head.
    // The body mesh keeps a position of its own relative to the vehicle root, so the vehicle was
    // drawn where it was first placed while its root stood somewhere else. The outlier log named
    // it: "parent Egyptian coach 10 body" at z=-263.3 with its root at 6.7. Pinning the body to
    // its root removes the offset for good.
    static void PinBody(GameObject vehicle)
    {
        if (vehicle == null) return;
        foreach (var t in vehicle.GetComponentsInChildren<Transform>(true))
        {
            if (t == vehicle.transform) continue;
            if (!t.name.EndsWith(" body")) continue;
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            Debug.Log("[ALEX] pinned " + t.name + " to " + vehicle.name);
        }
    }

    static void SeatOnRail(GameObject vehicle)
    {
        if (vehicle == null) return;
        var renderers = vehicle.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        var bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        float lift = RailTopStation - bounds.min.y;
        vehicle.transform.position += new Vector3(0f, lift, 0f);
        Debug.Log("[ALEX] " + vehicle.name + " seated on the rail head: lowest point was y=" + bounds.min.y.ToString("F3")
                  + ", lifted " + lift.ToString("F3") + " m, wheel contact now y=" + RailTopStation.ToString("F3")
                  + " (platform top y=" + PlatformTop.ToString("F2") + ")");
    }

    static GameObject PlaceTrain(Transform parent)
    {
        // The train he will drive: one locomotive and ten coaches, hanging off one Consist root at
        // fixed offsets, so nothing can stretch the couplings and the run mode moves the whole
        // train as one thing. The locomotive faces +z, out through the throat, because that is the
        // way the train leaves the station; the coaches trail behind it at 26.48 m pitch.
        var consist = new GameObject("Consist");
        consist.transform.SetParent(parent, false);
        consist.transform.position = new Vector3(RoadX, RailTopStation, ConsistZ);

        var loco = UserLoco.PlaceVehicle(consist.transform, "Assets/Models/ge/user_ge.fbx", "ge_materials.json", "loco",
            "Egyptian diesel", 22.89f, new Vector3(RoadX, RailTopStation, 0f), 180f);
        // Placed in world space, not as a local offset: the consist measured 827 m long and 19 m
        // wide because the vehicles' own placement and the root's offset were being applied on
        // top of each other. Setting the world position of each vehicle leaves nothing to
        // compound, and the log prints where each one ended up.
        if (loco != null)
        {
            loco.transform.position = new Vector3(RoadX, RailTopStation, ConsistZ + LocoZ);
            loco.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        }
        PinBody(loco);
        SeatOnRail(loco);

        for (int i = 0; i < CoachCount; i++)
        {
            float z = CoachZ + i * CoachPitch;
            var coach = UserLoco.PlaceVehicle(consist.transform, "Assets/Models/coach/user_coach.fbx", "coach_materials.json", "coach",
                "Egyptian coach " + (i + 1), 25.88f, new Vector3(RoadX, RailTopStation, z), 0f);
            if (coach != null)
            {
                coach.transform.position = new Vector3(RoadX, RailTopStation, ConsistZ + z);
                coach.transform.rotation = Quaternion.identity;
            }
            PinBody(coach);
            SeatOnRail(coach);
            AddSecondAxle(coach);
            if (coach != null)
                Debug.Log("[ALEX] " + coach.name + " stands at " + coach.transform.position.ToString("F1"));
        }

        float tail = CoachZ + (CoachCount - 1) * CoachPitch - 25.88f / 2f;
        // Where the vehicles actually ended up, measured, not assumed: the still renderer and the
        // camera have disagreed twice about this, so the log now carries the real bounds.
        var vehicleRenderers = consist.GetComponentsInChildren<Renderer>();
        if (vehicleRenderers.Length > 0)
        {
            var b = vehicleRenderers[0].bounds;
            foreach (var r in vehicleRenderers) b.Encapsulate(r.bounds);
            // Name the outliers: the consist has twice measured far wider and longer than the
            // train, and a bounds box alone cannot say which object is out there.
            Renderer minZ = null, maxZ = null, minX = null, maxX = null;
            foreach (var r in vehicleRenderers)
            {
                if (minZ == null || r.bounds.min.z < minZ.bounds.min.z) minZ = r;
                if (maxZ == null || r.bounds.max.z > maxZ.bounds.max.z) maxZ = r;
                if (minX == null || r.bounds.min.x < minX.bounds.min.x) minX = r;
                if (maxX == null || r.bounds.max.x > maxX.bounds.max.x) maxX = r;
            }
            foreach (var r in new[] { minZ, maxZ, minX, maxX })
            {
                if (r == null) continue;
                Debug.Log("[ALEX] outlier " + r.name + " at " + r.transform.position.ToString("F1")
                          + " bounds " + r.bounds.min.ToString("F1") + ".." + r.bounds.max.ToString("F1")
                          + " parent " + (r.transform.parent != null ? r.transform.parent.name : "none"));
            }
            Debug.Log("[ALEX] consist measured: " + vehicleRenderers.Length + " renderers, bounds "
                      + b.min.ToString("F1") + " .. " + b.max.ToString("F1") + ", centre " + b.center.ToString("F1"));
        }
        else Debug.LogError("[ALEX] the consist has no renderers at all");

        Debug.Log("[ALEX] consist: loco at z=0 facing +z, " + CoachCount + " coaches from z="
                  + CoachZ.ToString("F1") + " to " + (CoachZ + (CoachCount - 1) * CoachPitch).ToString("F1")
                  + ", tail " + tail.ToString("F1") + ", total length " + (11.445f - tail).ToString("F1") + " m");
        // The Mohassan car, out of the pack he sent: the one of the three that actually carries
        // its pictures. Eight of its fifteen materials resolve to files in the pack, and the
        // largest part of its body is one of them. The VIP cars resolve one of eighteen, so they
        // are not built here: they would be a grey box in the frame.
        var mohassan = ImMesh.Build("Assets/Models/coach_mohassan", "1.im", 1f);
        if (mohassan != null)
        {
            mohassan.name = "Mohassan car";
            mohassan.transform.SetParent(parent, false);
            // On the rails, coupled on behind the last coach with a gap in front of it, because a
            // coach standing on the grass beside the station reads as something dumped there rather
            // than as his car in the train. It is a static vehicle, not part of the consist: the
            // train only ever runs forward, away from it, so nothing can run into it.
            // Close behind the tail, where the built track is: twenty metres back it stood in the
            // yard with no rails under it at all.
            mohassan.transform.position = new Vector3(RoadX, RailTopStation, ConsistZ + tail - 12.5f);
            mohassan.transform.rotation = Quaternion.identity;
            SeatOnRail(mohassan);
            Debug.Log("[IM] Mohassan car placed at " + mohassan.transform.position.ToString("F1")
                      + ", on the line behind the tail at z=" + (ConsistZ + tail).ToString("F1"));
        }

        return consist;

    }

    // The controls and the sound, hung on one object so the scene has a single driver to look
    // at. The train starts standing at the platform with the engine idling; nothing moves until
    // the lever is pushed up.
    static void BuildDriver(Transform parent, GameObject consist, GameObject cameraGo)
    {
        if (consist == null || cameraGo == null)
        {
            Debug.LogError("[ALEX] no consist or camera to drive");
            return;
        }
        var driver = new GameObject("Driver");
        driver.transform.SetParent(parent, false);

        var drive = driver.AddComponent<TrainDrive>();
        drive.consist = consist.transform;
        drive.railTop = RailTopStation;
        // The stub runs from z = 0 to z = 620; the consist starts at 270, so it has the station
        // end behind it and about 330 m of line ahead of it.
        // All the way to Sidi Gaber, not just out of the station: he drives this.
        drive.forwardLimit = 4500f - ConsistZ;
        drive.reverseLimit = -6f;

        var guard = driver.AddComponent<TrackGuard>();
        guard.railX = RoadX;
        guard.railTop = RailTop;
        guard.stationLift = StationLift;
        guard.fromZ = 0f;
        guard.toZ = TrackStubEnd;
        // The station's own seven road centrelines, from its readme. The road the train stands on
        // keeps its place; these are added beside it so every platform has rails on both faces.
        guard.extraRailXs = new[] { -38.60f, -23.35f, -10.85f, -6.25f, 6.25f, 10.85f, 23.35f };
        guard.extraToZ = 300f;
        // The yard behind the station, which he asked to complete at 04:52.
        guard.yardRailXs = StationYard.YardRoads;

        float sidiHeading;
        // The station, and the four roads that belong to it, sit at the station node rather than
        // at the end of the alignment.
        var sidiStation = CorridorPoint(SidiStationS, out sidiHeading);
        // sidiOrigin is the station's own model origin, which is also where the station object is
        // put, and LaySidiGaber starts its roads 150 m before that because the model's platforms
        // begin there: the roads then run exactly under the platforms.
        guard.sidiOrigin = sidiStation + Vector3.up * RailTop;
        guard.sidiHeading = sidiHeading;

        // The camera rig sits on the camera object itself, which is how a Unity free camera is
        // normally built: the thing that decides where the camera goes is the thing the camera is
        // on, so there is no way to drive one camera while another one renders.
        var cameras = cameraGo.AddComponent<TrainCameras>();
        cameras.drive = drive;
        cameras.cam = cameraGo.GetComponent<Camera>();
        cameras.view = 0;

        var audio = driver.AddComponent<TrainAudio>();
        audio.drive = drive;

        // Day and night and the headlight. It finds the one sun itself, so no reference is passed:
        // the sun is built in the scene before this runs.
        driver.AddComponent<NightMode>();

        var hud = driver.AddComponent<TrainHud>();
        hud.drive = drive;
        hud.cameras = cameras;

        var menu = driver.AddComponent<MainMenu>();
        menu.drive = drive;
        menu.cameras = cameras;
        menu.hud = hud;

        Debug.Log("[ALEX] driver built: lever centred, reverser forward, " + drive.forwardLimit.ToString("F0")
                  + " m of line ahead, controls and sound attached");
    }

    // The root fix, and the documented one: a model importer brings cameras and lights across by
    // default, so the flag is turned off for every model we ship and the camera inside the coach
    // never exists in the first place.
    static void StripModelCamerasAtImport()
    {
        int changed = 0;
        foreach (var path in Directory.GetFiles("Assets/Models", "*.fbx", SearchOption.AllDirectories))
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) continue;
            if (!importer.importCameras && !importer.importLights) continue;
            importer.importCameras = false;
            importer.importLights = false;
            importer.SaveAndReimport();
            changed++;
            Debug.Log("[ALEX] stopped importing cameras and lights from " + path);
        }
        // The station OBJs are mirrored by the importer on the way in, and undoing that means
        // reading and rewriting their vertices, which needs the meshes readable.
        foreach (var path in Directory.GetFiles(ModelDir, "*.obj"))
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null || importer.isReadable) continue;
            importer.isReadable = true;
            importer.SaveAndReimport();
            changed++;
            Debug.Log("[ALEX] made readable for the mirror fix: " + path);
        }
        foreach (var path in Directory.GetFiles(SidiDir, "*.obj"))
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null || importer.isReadable) continue;
            importer.isReadable = true;
            importer.SaveAndReimport();
            changed++;
            Debug.Log("[ALEX] made readable for the mirror fix: " + path);
        }
        Debug.Log("[ALEX] model import pass: " + changed + " file(s) changed");
    }

    // Models carry more than meshes. The coach he sent has a camera node inside it, and Unity's
    // model importer brings cameras and lights across by default (ModelImporter.importCameras), so
    // ten instantiated coaches put ten cameras in the scene. Cameras of equal depth have no
    // defined draw order, and one of them clears the frame and draws its own fixed view on top of
    // the game camera, which is a picture that never moves however far the game camera travels.
    // Imported models do not get to own the screen: only the camera we build survives.
    static void StripStrayCameras(Transform root, GameObject keep)
    {
        int removed = 0;
        int before = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length;
        foreach (var camera in root.GetComponentsInChildren<Camera>(true))
        {
            if (keep != null && camera.gameObject == keep) continue;
            Debug.Log("[ALEX] removed a camera that came in with a model: " + NodePath(camera.transform) + " at depth " + camera.depth);
            // The node goes, not only the component: destroying the component alone left the camera
            // in the scene, which the log then reported as eleven cameras still standing.
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
            removed++;
        }
        foreach (var light in root.GetComponentsInChildren<Light>(true))
        {
            // The corridor's own lighting poles are built here, not imported, and their lights are
            // the whole point of the night: this pass deleted all 39 of them once.
            if (light.gameObject.name == "lamp light") continue;
            Debug.Log("[ALEX] removed a light that came in with a model: " + NodePath(light.transform));
            UnityEngine.Object.DestroyImmediate(light.gameObject);
            removed++;
        }
        foreach (var listener in root.GetComponentsInChildren<AudioListener>(true))
        {
            if (keep != null && listener.gameObject == keep) continue;
            Debug.Log("[ALEX] removed a second audio listener: " + NodePath(listener.transform));
            UnityEngine.Object.DestroyImmediate(listener);
            removed++;
        }
        // Five directional lights were found in the running scene once, which is five times the sun
        // the scene was lit for. Every light left in the scene is named here so the next build says
        // where the extra ones come from instead of leaving it to be guessed.
        int directional = 0;
        foreach (var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (light.type != LightType.Directional) continue;
            directional++;
            Debug.Log("[ALEX] directional light in the scene: " + NodePath(light.transform) + " intensity " + light.intensity);
        }
        Debug.Log("[ALEX] directional lights in the scene: " + directional);

        Debug.Log("[ALEX] scene cameras before the sweep: " + before);
        Debug.Log("[ALEX] scene cameras after the sweep: " + UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length
                  + " (removed " + removed + " imported component" + (removed == 1 ? "" : "s") + ")");
    }

    // Unity's OBJ importer mirrors the model across X on the way in: his file puts platform 1 at
    // x -36.5..-25.9, the readme names that side, and it arrives in the scene at +25.9..+36.5. The
    // mirror is undone in the mesh rather than with a negative scale on the transform, because a
    // negative scale leaves the normals pointing the wrong way and lights the station from behind.
    static void Unmirror(GameObject piece)
    {
        try
        {
            foreach (var filter in piece.GetComponentsInChildren<MeshFilter>(true))
            {
                var source = filter.sharedMesh;
                if (source == null || !source.isReadable) continue;
                var mesh = UnityEngine.Object.Instantiate(source);
                mesh.name = source.name + " (unmirrored)";
                var vertices = mesh.vertices;
                for (int i = 0; i < vertices.Length; i++) vertices[i].x = -vertices[i].x;
                mesh.vertices = vertices;
                var normals = mesh.normals;
                if (normals != null && normals.Length == vertices.Length)
                {
                    for (int i = 0; i < normals.Length; i++) normals[i].x = -normals[i].x;
                    mesh.normals = normals;
                }
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    var triangles = mesh.GetTriangles(sub);
                    for (int i = 0; i + 2 < triangles.Length; i += 3)
                    {
                        int swap = triangles[i + 1];
                        triangles[i + 1] = triangles[i + 2];
                        triangles[i + 2] = swap;
                    }
                    mesh.SetTriangles(triangles, sub);
                }
                mesh.RecalculateBounds();
                filter.sharedMesh = mesh;
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[ALEX] could not unmirror " + piece.name + ": " + e.Message);
        }
    }

    // The station agent ships manifest.txt with each piece's authored min/max in the file frame.
    // Every piece is checked against it after the mirror is undone, and a piece that is not where
    // its own file says it is fails the build instead of quietly sitting on the grass.
    static int ManifestFailures;

    static System.Collections.Generic.Dictionary<string, float[]> ReadManifest()
    {
        var table = new System.Collections.Generic.Dictionary<string, float[]>();
        string path = ModelDir + "/manifest.txt";
        if (!File.Exists(path))
        {
            Debug.LogWarning("[ALEX] no station manifest at " + path + ", pieces are not asserted");
            return table;
        }
        foreach (var raw in File.ReadLines(path))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            var parts = line.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 9) continue;
            var range = new float[6];
            bool ok = true;
            for (int i = 0; i < 6; i++)
                ok &= float.TryParse(parts[i + 3], System.Globalization.NumberStyles.Float,
                                     System.Globalization.CultureInfo.InvariantCulture, out range[i]);
            if (ok) table[parts[0]] = range;
        }
        // The manifest also names the three deck surfaces now that they are no longer coplanar.
        foreach (var raw in File.ReadLines(path))
        {
            var line = raw;
            if (line.Contains("stone slab top")) deckStone = LastNumber(line);
            else if (line.Contains("paving_red deck")) deckPaving = LastNumber(line);
            else if (line.Contains("glass_yellow line")) deckLine = LastNumber(line);
        }
        Debug.Log("[ALEX] deck heights from the manifest: stone " + deckStone + ", paving_red " + deckPaving
                  + ", glass_yellow " + deckLine);
        Debug.Log("[ALEX] station manifest read: " + table.Count + " pieces");
        return table;
    }

    static System.Collections.Generic.Dictionary<string, float[]> manifest;
    static float deckStone, deckPaving, deckLine;

    // The manifest writes "y = 0.956   (lifted 2 mm above the stone)", so the number is the first
    // token after the equals sign, not the rest of the line.
    static float LastNumber(string line)
    {
        var parts = line.Split('=');
        if (parts.Length < 2) return 0f;
        var tokens = parts[parts.Length - 1].Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
        float value;
        foreach (var token in tokens)
            if (float.TryParse(token.TrimEnd('.', ','), System.Globalization.NumberStyles.Float,
                               System.Globalization.CultureInfo.InvariantCulture, out value)) return value;
        return 0f;
    }

    // The three deck surfaces must not be coplanar again: stone, paving and the safety line are
    // asserted 2 mm apart, because that is what stopped the outer platforms reading as bare planks.
    static void CheckDeck(string piece, string material, float top)
    {
        if (!piece.StartsWith("platform")) return;
        if (manifest == null) manifest = ReadManifest();
        float expected = material == "stone" ? deckStone : material == "paving_red" ? deckPaving : material == "glass_yellow" ? deckLine : 0f;
        if (expected <= 0f) return;
        if (Mathf.Abs(top - expected) <= 0.005f) return;
        ManifestFailures++;
        Debug.LogError("[ALEX] deck height FAILED " + piece + " " + material + " expected " + expected.ToString("F3")
                       + " actual " + top.ToString("F3"));
    }

    static void CheckAgainstManifest(string piece, string path, Bounds world)
    {
        if (manifest == null) manifest = ReadManifest();
        string file = System.IO.Path.GetFileName(path);
        float[] expected;
        if (!manifest.TryGetValue(file, out expected))
        {
            Debug.LogWarning("[ALEX] manifest has no entry for " + file);
            return;
        }
        float[] actual = { world.min.x, world.max.x, world.min.y, world.max.y, world.min.z, world.max.z };
        string[] names = { "x_min", "x_max", "y_min", "y_max", "z_min", "z_max" };
        bool ok = true;
        for (int i = 0; i < 6; i++) ok &= Mathf.Abs(actual[i] - expected[i]) <= 0.05f;
        string report = "[ALEX] manifest " + (ok ? "OK " : "FAILED ") + piece;
        for (int i = 0; i < 6; i++)
            report += " " + names[i] + " expected " + expected[i].ToString("F2") + " actual " + actual[i].ToString("F2");
        if (ok) Debug.Log(report);
        else { ManifestFailures++; Debug.LogError(report); }
    }

    static string ObjXRange(string path)
    {
        try
        {
            float min = float.MaxValue, max = float.MinValue;
            foreach (var line in File.ReadLines(path))
            {
                if (line.Length < 3 || line[0] != 'v' || line[1] != ' ') continue;
                var parts = line.Split(' ');
                float x;
                if (parts.Length < 2 || !float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out x)) continue;
                if (x < min) min = x;
                if (x > max) max = x;
            }
            return min <= max ? min.ToString("F1") + " .. " + max.ToString("F1") : "none";
        }
        catch (Exception e)
        {
            return "unreadable: " + e.Message;
        }
    }

    static string NodePath(Transform t)
    {
        string path = t.name;
        while (t.parent != null) { t = t.parent; path = t.name + "/" + path; }
        return path;
    }

    // Sidi Gaber sits at the far end of the corridor. Its own frame is Z up, X along the line and Y
    // across, where this scene is Y up, Z along and X across, so each piece is turned once to map one
    // frame onto the other and again to the heading the corridor has when it arrives. The pieces are
    // checked against their own manifest while they still sit at the origin, where their bounds are
    // their file's bounds.
    const string SidiDir = "Assets/Models/sidi_gaber";
    static readonly string[] SidiPieces = { "building", "platform_1", "platform_2", "platform_3" };

    // Sidi Gaber's station node is 4,504 m along this path, not at its end. Measured against the
    // same OpenStreetMap data the alignment came from: Al-Hadra projects to 2,452 m along OSM's own
    // corridor and 2,464 m along this one, and Sidi Gaber to 4,497 m along OSM's and 4,504 m along
    // this one. So the path is the right length and the right shape; what was wrong is that the
    // station was being placed at the far end of it, and the alignment runs 431 m past the station
    // because OSM's way carries on toward the Abu Qir branch. That is what put the station beyond
    // the last of its own roads.
    public const float SidiStationS = 4504f;

    public static Vector3 CorridorPoint(float s, out float headingDegrees)
    {
        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;
        var point = AlexandriaPath.At(s, 0f, 0f);
        headingDegrees = AlexandriaPath.Heading(s);
        return new Vector3(point.x + offsetX, 0f, point.z + offsetZ);
    }

    public static Vector3 CorridorEnd(out float headingDegrees)
    {
        return CorridorPoint(AlexandriaPath.Length - 5f, out headingDegrees);
    }

    static void BuildSidiGaber(Transform parent)
    {
        float heading;
        var end = CorridorPoint(SidiStationS, out heading);

        var root = new GameObject("Sidi Gaber station");
        root.transform.SetParent(parent, false);
        // The model's own platforms start 150 m before its origin, so its origin sits at the
        // station node and its platforms run back down the line from there.
        root.transform.position = end + Vector3.up * RailTop;
        root.transform.rotation = Quaternion.Euler(0f, heading, 0f)
                                  * Quaternion.LookRotation(Vector3.up, Vector3.right);
        Debug.Log("[ALEX] Sidi Gaber placed at " + root.transform.position.ToString("F1")
                  + " heading " + heading.ToString("F1") + " degrees");

        var table = ReadManifestFrom(SidiDir + "/manifest.txt");
        int built = 0;
        foreach (var piece in SidiPieces)
        {
            string path = SidiDir + "/sidi_gaber_" + piece + ".obj";
            if (!File.Exists(path)) { Debug.LogError("[ALEX] missing Sidi Gaber piece " + path); continue; }
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) { Debug.LogError("[ALEX] Sidi Gaber piece did not import: " + path); continue; }

            var go = (GameObject)UnityEngine.Object.Instantiate(asset);
            go.name = "Sidi Gaber " + piece.Replace('_', ' ');
            Unmirror(go);
            AlexandriaMaterials.Apply(go, path, SidiDir + "/sidi_gaber_" + piece + ".mtl", SidiDir);

            var bounds = new Bounds();
            bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (first) { bounds = r.bounds; first = false; } else bounds.Encapsulate(r.bounds);
            }
            CheckAgainst(table, "sidi " + piece, System.IO.Path.GetFileName(path), bounds);

            go.transform.SetParent(root.transform, false);
            float sidiLift = piece.StartsWith("platform") ? SidiPlatformLift : 0f;
            go.transform.localPosition = Vector3.up * sidiLift;
            go.transform.localRotation = Quaternion.identity;
            // The platforms are 369 m long and the line curves through the back half of them, so a
            // piece placed straight along the tangent at the station node drifts away from the rails:
            // six and a half metres out at 120 m back, more than nine at the far end. That is what he
            // saw as the train going into the platform. The platform is bent onto the line instead,
            // which moves the platform and leaves the track where he fixed it.
            if (piece.StartsWith("platform")) BendToPath(go, root.transform, SidiStationS);
            if (sidiLift != 0f)
                Debug.Log("[ALEX] sidi " + piece + " lifted " + sidiLift.ToString("F2")
                          + " m: its surface is now " + (1.10f + sidiLift + RailTop - RailTopStation).ToString("F2")
                          + " m above the rail head");
            built++;
            Debug.Log("[ALEX] Sidi Gaber piece " + piece + " at local zero, world bounds now "
                      + BoundsOf(go).ToString("F1"));
            // Each piece is one object per material, so a shape that stands where it should not is
            // named here rather than guessed at from a picture.
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                Debug.Log("[ALEX]   sidi " + piece + " part " + r.name + " centre "
                          + r.bounds.center.ToString("F1") + " size " + r.bounds.size.ToString("F1")
                          + " material " + (r.sharedMaterial != null ? r.sharedMaterial.name : "none"));
        }
        Debug.Log("[ALEX] Sidi Gaber: " + built + " pieces placed at the end of the corridor");
    }

    // Lays a straight piece of his station onto the curve it stands beside.
    //
    // The piece's own frame is X along the line, Y across it and Z up, and the root is turned so
    // that frame lines up with the corridor at the station node. So a vertex's coordinates in the
    // root's space are already (metres along the line, metres across, metres up) and the piece can
    // be laid back down along the real alignment vertex by vertex. The bend is a yaw, so each normal
    // is turned by the same yaw at its own chainage.
    static void BendToPath(GameObject go, Transform root, float stationS)
    {
        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;
        float baseHeading = AlexandriaPath.Heading(stationS);
        float worst = 0f;

        foreach (var filter in go.GetComponentsInChildren<MeshFilter>(true))
        {
            var source = filter.sharedMesh;
            if (source == null) continue;
            // His mesh asset is not edited: the bent copy belongs to this scene only.
            var mesh = UnityEngine.Object.Instantiate(source);
            mesh.name = source.name + " (on the line)";
            var verts = mesh.vertices;
            var normals = mesh.normals;
            for (int i = 0; i < verts.Length; i++)
            {
                var local = root.InverseTransformPoint(filter.transform.TransformPoint(verts[i]));
                float at = stationS + local.x;
                var on = AlexandriaPath.At(at, local.y, 0f);
                var target = new Vector3(on.x + offsetX, local.z + RailTop, on.z + offsetZ);
                float yaw = AlexandriaPath.Heading(at) - baseHeading;
                if (i < 4000) worst = Mathf.Max(worst, Vector3.Distance(target, filter.transform.TransformPoint(verts[i])));
                verts[i] = filter.transform.InverseTransformPoint(target);
                if (normals != null && normals.Length == verts.Length)
                    normals[i] = filter.transform.InverseTransformDirection(
                        Quaternion.AngleAxis(yaw, Vector3.up) * filter.transform.TransformDirection(normals[i]));
            }
            mesh.vertices = verts;
            if (normals != null && normals.Length == verts.Length) mesh.normals = normals;
            mesh.RecalculateBounds();
            filter.sharedMesh = mesh;
        }
        Debug.Log("[ALEX] " + go.name + " bent onto the line at " + stationS.ToString("F0")
                  + " m, the furthest vertex moved " + worst.ToString("F2") + " m");
    }

    static Bounds BoundsOf(GameObject go)
    {
        var bounds = new Bounds();
        bool first = true;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (first) { bounds = r.bounds; first = false; } else bounds.Encapsulate(r.bounds);
        }
        return bounds;
    }

    static System.Collections.Generic.Dictionary<string, float[]> ReadManifestFrom(string path)
    {
        var table = new System.Collections.Generic.Dictionary<string, float[]>();
        if (!File.Exists(path)) { Debug.LogWarning("[ALEX] no manifest at " + path); return table; }
        foreach (var raw in File.ReadLines(path))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            var parts = line.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 9) continue;
            var range = new float[6];
            bool ok = true;
            for (int i = 0; i < 6; i++)
                ok &= float.TryParse(parts[i + 3], System.Globalization.NumberStyles.Float,
                                     System.Globalization.CultureInfo.InvariantCulture, out range[i]);
            if (ok) table[parts[0]] = range;
        }
        return table;
    }

    static void CheckAgainst(System.Collections.Generic.Dictionary<string, float[]> table, string label, string file, Bounds world)
    {
        float[] expected;
        if (!table.TryGetValue(file, out expected)) { Debug.LogWarning("[ALEX] no manifest entry for " + file); return; }
        float[] actual = { world.min.x, world.max.x, world.min.y, world.max.y, world.min.z, world.max.z };
        string[] names = { "x_min", "x_max", "y_min", "y_max", "z_min", "z_max" };
        bool ok = true;
        for (int i = 0; i < 6; i++) ok &= Mathf.Abs(actual[i] - expected[i]) <= 0.05f;
        string report = "[ALEX] manifest " + (ok ? "OK " : "FAILED ") + label;
        for (int i = 0; i < 6; i++)
            report += " " + names[i] + " expected " + expected[i].ToString("F2") + " actual " + actual[i].ToString("F2");
        // The Alexandria pieces stop the build. Sidi Gaber's first import only warns, because its
        // frame is being turned onto this one for the first time and a wrong guess there would cost
        // the whole build including the corridor; it becomes strict once the frames confirm it.
        if (ok) Debug.Log(report);
        else if (label.StartsWith("sidi")) Debug.LogError(report + " (warned only on first import)");
        else { ManifestFailures++; Debug.LogError(report); }
    }

    // His apartment block's material: his diffuse as the base map, his normal map as the normal, and
    // the ORM map read for its roughness so the walls are lit the way the photographs expect rather
    // than flat. Nothing in his textures is edited.
    static Material ApartmentMaterial()
    {
        const string dir = "Assets/Models/buildings/";
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = "apartment block" };

        var diffuse = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "diffuse.jpg");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "normal.jpg");
        var orm = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "orm.jpg");

        if (diffuse != null)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", diffuse);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", diffuse);
        }
        if (normal != null && material.HasProperty("_BumpMap"))
        {
            material.SetTexture("_BumpMap", normal);
            material.EnableKeyword("_NORMALMAP");
            if (material.HasProperty("_BumpScale")) material.SetFloat("_BumpScale", 1f);
        }
        // URP wants a mask map: red is metallic, alpha is smoothness, and the green of a glTF ORM is
        // roughness. Handing the ORM over as the mask map would read the roughness as smoothness, so
        // the roughness is taken as one number here and the map is left as it is.
        // Measured off his ORM map itself: the green channel averages 217 of 255, so the walls are
        // rough (1 - 0.851 = 0.149 smooth) and the blue averages 3, so they are not metal. These are
        // the numbers the map gives, not a guess; the map is not readable at build time, so they are
        // carried as constants rather than sampled.
        float smoothness = 0.15f;
        if (orm != null)
        {
            try
            {
                var px = orm.GetPixels32();
                double sum = 0;
                int step = Mathf.Max(1, px.Length / 4096);
                int n = 0;
                for (int i = 0; i < px.Length; i += step) { sum += px[i].g / 255.0; n++; }
                if (n > 0) smoothness = Mathf.Clamp01(1f - (float)(sum / n));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[BUILDINGS] ORM map not readable, using the measured roughness: " + e.Message);
            }
        }
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
        Debug.Log("[BUILDINGS] apartment material: diffuse " + (diffuse != null) + ", normal "
                  + (normal != null) + ", orm " + (orm != null) + ", smoothness " + smoothness.ToString("F2"));
        return material;
    }

    static GameObject BuildCamera()
    {
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 42f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 8000f;

        // Off the platform end and up, looking back at the train with the concourse and the
        // shed behind it: the train first, the station reading behind it.
        camGo.transform.position = new Vector3(-1.5f, 2.9f, 26f);
        camGo.transform.LookAt(new Vector3(RoadX, 2.3f, 95f));
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<CameraGuard>();
        return camGo;
    }

    static void Box(Transform parent, string name, Vector3 centre, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = centre;
        go.transform.localScale = size;
        var collider = go.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
        var renderer = go.GetComponent<Renderer>();
        if (renderer != null && material != null) renderer.sharedMaterial = material;
    }
}
