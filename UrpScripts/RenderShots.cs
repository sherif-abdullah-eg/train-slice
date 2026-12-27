using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Renders PNG frames from the Main scene without a phone.
//   xvfb-run -a Unity -batchmode -executeMethod RenderShots.RenderAll -force-glcore
// The capture runs on the built-in pipeline with Standard-shader copies of the URP
// materials, because scriptable-pipeline lighting does not resolve headless here
// (ambient probe and light budget both came out black). Geometry, textures and the
// HDRI sky are identical to the build; only the shading path differs for the capture.
public static class RenderShots
{
    const int Width = 1600;
    const int Height = 900;
    const string OutDir = "renders";

    public static void RenderAll()
    {
        int exitCode = 0;
        try
        {
            bool station = Environment.GetEnvironmentVariable("STATION_SCENE") == "1";
            string scenePath = station ? "Assets/Scenes/Alexandria.unity" : "Assets/Scenes/Main.unity";
            if (!File.Exists(scenePath))
            {
                Debug.LogError("[RENDER] no scene at " + scenePath);
                EditorApplication.Exit(1);
                return;
            }

            var scene = EditorSceneManager.OpenScene(scenePath);

            // Built-in pipeline for the capture.
            GraphicsSettings.defaultRenderPipeline = null;
            QualitySettings.renderPipeline = null;
            ConvertMaterialsToStandard();
            ApplyBuiltInLighting();
            if (station) LightTheShed();
            if (Environment.GetEnvironmentVariable("RAMSES_GREY_PROBE") == "1") ForceGreyProbe();

            Directory.CreateDirectory(OutDir);
            Camera cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[RENDER] scene has no MainCamera");
                EditorApplication.Exit(1);
                return;
            }

            cam.allowHDR = true;
            cam.renderingPath = RenderingPath.Forward;
            if (QualitySettings.activeColorSpace != ColorSpace.Linear)
                throw new InvalidOperationException("Capture requires linear project color space.");
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            rt.Create();
            cam.targetTexture = rt;

            // Run mode: the train moves along road 5 and the capture writes a numbered sequence,
            // which ffmpeg turns into the clip. No stills in this mode, so the frames land first.
            if (station && Environment.GetEnvironmentVariable("STATION_CLIP") == "1")
            {
                RenderClip(cam, rt);
                cam.targetTexture = null;
                rt.Release();
                EditorApplication.Exit(exitCode);
                return;
            }

            // Every frame is at eye or cab height: what a person standing or driving there sees.
            float centre = LineExtension.PairCentreX;
            // Corridor cameras sit on the line looking along it, so nothing can block them.
            // Corridor cameras sit on the line looking along it. The open middle of the run
            // comes first, so the frames a person most needs are the ones rendered earliest.
            // Two frames on the line looking along it, inside the built stretch only.
            // Between the two roads, so both parallel tracks are in the picture.
            // The third frame is the vehicle still: standing off the west road, looking along the
            // flank of whatever is parked at 3062, so the window line, the doors and the bogies
            // are what the picture is about instead of the end of the car.
            float coachHeading = LineExtension.HeadingDeg(3075f) * Mathf.Deg2Rad;
            Vector3 coachSide = new Vector3(Mathf.Cos(coachHeading), 0f, -Mathf.Sin(coachHeading));
            Vector3 coachCamera = LineExtension.PointOnLine(3045f, 1, 18f) + coachSide * 20f;
            Vector3 coachTarget = LineExtension.PointOnLine(3085f, -1, 2.0f);

            // Alexandria: the station the user modelled, the train at the second island platform
            // on road 5 (x = +6.25). Frame 0 is on the platform itself, looking along the train
            // under the shed, so the platform, the canopy and the name boards read.
            Vector3[] stationPositions =
            {
                new Vector3(-1.5f, 2.9f, 26f),
                new Vector3(-45f, 14f, -55f),
                new Vector3(0f, 3.0f, 120f)
            };
            Vector3[] stationTargets =
            {
                new Vector3(6.25f, 2.3f, 95f),
                new Vector3(0f, 9f, 10f),
                new Vector3(6.25f, 2.5f, 55f)
            };

            Vector3[] positions = station ? stationPositions : new[]
            {
                LineExtension.OnCentreline(3040f, 3.6f),
                LineExtension.OnCentreline(3040f, 2.4f),
                coachCamera
            };
            Vector3[] targets = station ? stationTargets : new[]
            {
                LineExtension.OnCentreline(3290f, 2.2f),
                LineExtension.OnCentreline(3140f, 1.4f),
                coachTarget
            };

            // Where the track actually is, in numbers, so a frame with no track in it can be
            // answered without guessing from pixels.
            foreach (var meshName in new[] { "Ballast crown east", "Ballast crown west", "Formation ground", "Extension ground", "Sleepers concrete east" })
            {
                var go = GameObject.Find(meshName);
                if (go == null) { Debug.Log("[RENDER] no object named " + meshName); continue; }
                var mr = go.GetComponent<Renderer>();
                if (mr == null) { Debug.Log("[RENDER] " + meshName + " has no renderer"); continue; }
                Debug.Log("[RENDER] " + meshName + " bounds " + mr.bounds.min.ToString("F1") + " .. " + mr.bounds.max.ToString("F1") +
                          " enabled=" + mr.enabled + " material=" + (mr.sharedMaterial ? mr.sharedMaterial.name : "none"));
            }
            // Distance from the frame 0 camera to the nearest vertex of the ballast mesh: if it is
            // metres the camera is on the track, if it is tens of metres the two disagree.
            {
                var ballastGo = GameObject.Find("Ballast crown east");
                var mf = ballastGo ? ballastGo.GetComponent<MeshFilter>() : null;
                if (mf != null && mf.sharedMesh != null)
                {
                    var vs = mf.sharedMesh.vertices;
                    var toWorld = mf.transform.localToWorldMatrix;
                    float best = float.MaxValue; Vector3 bestV = Vector3.zero;
                    var camXZ = new Vector2(positions[0].x, positions[0].z);
                    for (int v = 0; v < vs.Length; v++)
                    {
                        var wp = toWorld.MultiplyPoint3x4(vs[v]);
                        float d = Vector2.Distance(camXZ, new Vector2(wp.x, wp.z));
                        if (d < best) { best = d; bestV = wp; }
                    }
                    Debug.Log("[RENDER] nearest ballast vertex to frame 0 camera: " + best.ToString("F2") +
                              " m at " + bestV.ToString("F1") + " (mesh has " + vs.Length + " verts)");
                }
                else Debug.Log("[RENDER] ballast mesh filter missing");
            }

            Debug.Log("[RENDER] frame 0 camera " + positions[0].ToString("F1") + " target " + targets[0].ToString("F1"));
            Debug.Log("[RENDER] PointOnLine(3050,1,0) = " + LineExtension.PointOnLine(3050f, 1, 0f).ToString("F1"));

            // Why a mesh under the camera can still be missing from the picture: shader state,
            // frustum test, and one frame with only the ballast visible.
            {
                var go = GameObject.Find("Ballast crown east");
                var mr = go ? go.GetComponent<Renderer>() : null;
                if (mr != null && mr.sharedMaterial != null)
                {
                    var sh = mr.sharedMaterial.shader;
                    Debug.Log("[RENDER] ballast shader=" + (sh ? sh.name : "null") + " supported=" + (sh ? sh.isSupported.ToString() : "n/a") +
                              " passes=" + (sh ? sh.passCount.ToString() : "n/a") + " color=" + mr.sharedMaterial.color);
                }
                cam.transform.position = positions[0];
                cam.transform.LookAt(targets[0]);
                var planes = GeometryUtility.CalculateFrustumPlanes(cam);
                if (mr != null)
                    Debug.Log("[RENDER] ballast bounds in frame 0 frustum: " + GeometryUtility.TestPlanesAABB(planes, mr.bounds));
            }

            // What is standing on the track near 3,300 m, named, so a blocking object can be found.
            {
                var near = LineExtension.PointOnLine(3300f, 1, 0f);
                foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    var b = r.bounds;
                    if (Vector2.Distance(new Vector2(b.center.x, b.center.z), new Vector2(near.x, near.z)) < 90f)
                        Debug.Log("[RENDER] near 3300: " + r.gameObject.name + " centre " + b.center.ToString("F1") +
                                  " size " + b.size.ToString("F1"));
                }
            }

            for (int i = 0; i < positions.Length; i++)
            {
                cam.transform.position = positions[i];
                cam.transform.LookAt(targets[i]);
                cam.Render();

                RenderTexture.active = rt;
                var linear = new Texture2D(Width, Height, TextureFormat.RGBAHalf, false, true);
                linear.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                linear.Apply();
                var px = linear.GetPixels();
                var output = new Color32[px.Length];
                float peak = 0f;
                int aboveWhite = 0, outputNearWhite = 0;
                for (int n = 0; n < px.Length; n++)
                {
                    var c = px[n];
                    var max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                    peak = Mathf.Max(peak, max);
                    if (max > 1f) aboveWhite++;
                    // Display transform: a simple luminance-preserving shoulder and explicit sRGB encoding.
                    float luminance = Mathf.Max(0f, 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b);
                    const float exposure = 1.6f;
                    float scale = exposure / (1f + exposure * luminance);
                    output[n] = new Color(Mathf.LinearToGammaSpace(Mathf.Max(0f, c.r * scale)),
                        Mathf.LinearToGammaSpace(Mathf.Max(0f, c.g * scale)),
                        Mathf.LinearToGammaSpace(Mathf.Max(0f, c.b * scale)), 1f);
                    if (output[n].r >= 250 && output[n].g >= 250 && output[n].b >= 250) outputNearWhite++;
                }
                var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false, true);
                tex.SetPixels32(output);
                tex.Apply();
                string file = string.Format("{0}/frame_{1:00}.png", OutDir, i);
                File.WriteAllBytes(file, tex.EncodeToPNG());
                Debug.Log($"[RENDER] frame {i}: linear peak {peak:F2}, above 1.0 {aboveWhite}/{px.Length}, output near-white {outputNearWhite}/{px.Length}");
                UnityEngine.Object.DestroyImmediate(tex);
                UnityEngine.Object.DestroyImmediate(linear);
                RenderTexture.active = null;
                Debug.Log("[RENDER] wrote " + file + " from " + positions[i]);
            }

            // Internal check frame, never sent to anyone: straight down on the corridor, so a
            // frame with no track in it can be told apart from a camera standing in the wrong place.
            cam.transform.position = LineExtension.PointOnLine(3200f, 1, 70f);
            cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            cam.Render();
            RenderTexture.active = rt;
            var top = new Texture2D(Width, Height, TextureFormat.RGB24, false, false);
            top.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            top.Apply();
            File.WriteAllBytes(OutDir + "/debug_top.png", top.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(top);
            RenderTexture.active = null;
            Debug.Log("[RENDER] wrote debug_top.png over s=3200");

            // Internal only: straight down from just above the rail, so the bed under the
            // camera is either there or it is not.
            cam.transform.position = LineExtension.PointOnLine(3050f, 1, 6f);
            cam.transform.rotation = Quaternion.Euler(90f, LineExtension.HeadingDeg(3050f), 0f);
            cam.Render();
            RenderTexture.active = rt;
            var down = new Texture2D(Width, Height, TextureFormat.RGB24, false, false);
            down.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            down.Apply();
            File.WriteAllBytes(OutDir + "/debug_down.png", down.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(down);
            RenderTexture.active = null;
            Debug.Log("[RENDER] wrote debug_down.png from 6 m above the rail at s=3050");

            // Internal only: the same frame with everything except the ballast switched off.
            {
                var all = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
                var wasOn = new System.Collections.Generic.List<Renderer>();
                foreach (var r in all)
                {
                    if (!r.enabled) continue;
                    if (r.gameObject.name.StartsWith("Ballast crown", System.StringComparison.Ordinal)) continue;
                    r.enabled = false; wasOn.Add(r);
                }
                cam.transform.position = positions[0];
                cam.transform.LookAt(targets[0]);
                cam.Render();
                RenderTexture.active = rt;
                var iso = new Texture2D(Width, Height, TextureFormat.RGB24, false, false);
                iso.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                iso.Apply();
                File.WriteAllBytes(OutDir + "/debug_ballast.png", iso.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(iso);
                RenderTexture.active = null;
                foreach (var r in wasOn) r.enabled = true;
                Debug.Log("[RENDER] wrote debug_ballast.png with only the ballast crown visible");
            }

            cam.targetTexture = null;
            rt.Release();
            Debug.Log("[RENDER] graphics device: " + SystemInfo.graphicsDeviceType + " / " + SystemInfo.graphicsDeviceName);
        }
        catch (Exception e)
        {
            Debug.LogError("[RENDER] threw: " + e);
            exitCode = 1;
        }

        EditorApplication.Exit(exitCode);
    }

    // Writes renders/clip_000.jpg ... as JPEG: 144 frames as PNG would be a 150 MB push to the
    // frames branch, and these are video frames, not pictures to look at one by one.
    //
    // The clip is two shots on one continuous run: three seconds from the platform as the train
    // comes in and passes the camera, then three seconds travelling alongside it, so the station
    // sliding past carries the speed.
    static void RenderClip(Camera cam, RenderTexture rt)
    {
        // The clip renders at 1280 x 720 rather than the stills' 1600 x 900: ten coaches is 1.4
        // million triangles and the rasteriser is software, so a third fewer pixels is a third
        // less time, and 720p is what a phone plays anyway.
        const int clipWidth = 1280;
        const int clipHeight = 720;
        rt = new RenderTexture(clipWidth, clipHeight, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
        rt.Create();
        cam.targetTexture = rt;

        var consist = GameObject.Find("Consist");
        if (consist == null) { Debug.LogError("[CLIP] no Consist object in the scene"); return; }

        // Ten coaches are 265 m behind the locomotive, so the clip watches the train draw away
        // rather than pass in one piece: 18 fps for eight seconds, which a slow train carries
        // without strobing, and which the software renderer can do with 1.4 million triangles.
        const int shotFrames = 60;
        const int frames = shotFrames * 2;
        const float fps = 15f;
        const float speed = 8f;         // m/s, 29 km/h: a calm departure, not a sprint
        const float z0 = 300f;          // the locomotive starts out beyond the shed end

        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < frames; i++)
        {
            float t = i / fps;
            float z = z0 + speed * t;    // out of the station, through the throat, away
            consist.transform.position = new Vector3(consist.transform.position.x, consist.transform.position.y, z);

            if (i < shotFrames)
            {
                // At the tail end of the train, on the platform, looking up the line: the coaches
                // come past the camera one after another and the train draws away down the platform.
                cam.transform.position = new Vector3(-1.5f, 2.9f, 30f);
                cam.transform.LookAt(new Vector3(6.25f, 2.6f, 150f));
            }
            else
            {
                // Travelling alongside, level with the first coach and looking forward, so the
                // locomotive leads and the line runs away ahead of it.
                cam.transform.position = new Vector3(6.25f - 14f, 3.6f, z - 8f);
                cam.transform.LookAt(new Vector3(6.25f, 2.4f, z + 30f));
            }
            cam.Render();

            RenderTexture.active = rt;
            var linear = new Texture2D(clipWidth, clipHeight, TextureFormat.RGBAHalf, false, true);
            linear.ReadPixels(new Rect(0, 0, clipWidth, clipHeight), 0, 0);
            linear.Apply();
            var px = linear.GetPixels();
            var output = new Color32[px.Length];
            for (int n = 0; n < px.Length; n++)
            {
                var c = px[n];
                float luminance = Mathf.Max(0f, 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b);
                const float exposure = 1.6f;
                float scale = exposure / (1f + exposure * luminance);
                output[n] = new Color(Mathf.LinearToGammaSpace(Mathf.Max(0f, c.r * scale)),
                    Mathf.LinearToGammaSpace(Mathf.Max(0f, c.g * scale)),
                    Mathf.LinearToGammaSpace(Mathf.Max(0f, c.b * scale)), 1f);
            }
            var tex = new Texture2D(clipWidth, clipHeight, TextureFormat.RGB24, false, true);
            tex.SetPixels32(output);
            tex.Apply();
            File.WriteAllBytes(string.Format("{0}/clip_{1:000}.jpg", OutDir, i), tex.EncodeToJPG(88));
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(linear);
            RenderTexture.active = null;

            if (i % 12 == 0)
                Debug.Log("[CLIP] frame " + i + "/" + frames + " t=" + t.ToString("F2") + "s consist z=" + z.ToString("F1")
                          + (i < shotFrames ? " fixed" : " travelling")
                          + " elapsed " + watch.Elapsed.TotalSeconds.ToString("F0") + "s");
        }
        Debug.Log("[CLIP] wrote " + frames + " frames, " + (shotFrames / fps).ToString("F1") + "s fixed then "
                  + (shotFrames / fps).ToString("F1") + "s travelling, " + speed + " m/s, z " + z0.ToString("F0")
                  + " to " + (z0 - speed * frames / fps).ToString("F0")
                  + ", total " + watch.Elapsed.TotalSeconds.ToString("F0") + "s");
    }

    static readonly Dictionary<Material, Material> converted = new Dictionary<Material, Material>();

    static void ConvertMaterialsToStandard()
    {
        var standard = Shader.Find("Standard");
        if (standard == null)
        {
            Debug.LogWarning("[RENDER] Standard shader missing");
            return;
        }

        foreach (var renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            var slots = renderer.sharedMaterials;
            for (int slot = 0; slot < slots.Length; slot++)
            {
            var source = slots[slot];
            if (source == null) continue;
            if (renderer.gameObject.name == "Roof glazing pane")
            {
                if (!converted.TryGetValue(source, out Material glazing))
                {
                    var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/PreviewGlazing.shader");
                    if (shader == null || !shader.isSupported)
                        throw new InvalidOperationException("Preview glazing shader unavailable");
                    glazing = new Material(shader);
                    glazing.SetColor("_Color", new Color(0.48f, 0.65f, 0.77f, 0.32f));
                    converted[source] = glazing;
                }
                slots[slot] = glazing;
                continue;
            }


            if (!converted.TryGetValue(source, out Material copy))
            {
                copy = new Material(standard);
                copy.name = source.name + " (capture)";

                var baseMap = source.HasProperty("_BaseMap") ? source.GetTexture("_BaseMap") : null;
                if (baseMap == null && source.HasProperty("_MainTex")) baseMap = source.GetTexture("_MainTex");
                if (baseMap != null)
                {
                    copy.SetTexture("_MainTex", baseMap);
                    copy.SetTextureScale("_MainTex", source.GetTextureScale("_BaseMap"));
                }

                var color = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.color;
                copy.SetColor("_Color", color);

                var bump = source.HasProperty("_BumpMap") ? source.GetTexture("_BumpMap") : null;
                if (bump != null)
                {
                    copy.SetTexture("_BumpMap", bump);
                    copy.EnableKeyword("_NORMALMAP");
                }

                // The station's roof panels are single-sided quads with outward normals. The
                // capture must keep the source's cull mode, or the roof disappears from below
                // and the shed reads as open sky from the platform.
                float cull = 2f;
                if (source.HasProperty("_Cull")) cull = source.GetFloat("_Cull");
                else if (source.HasProperty("_CullMode")) cull = source.GetFloat("_CullMode");
                copy.SetFloat("_Cull", cull);

                float smoothness = source.HasProperty("_Smoothness") ? source.GetFloat("_Smoothness") : 0.4f;
                float metallic = source.HasProperty("_Metallic") ? source.GetFloat("_Metallic") : 0f;
                copy.SetFloat("_Glossiness", Mathf.Clamp01(smoothness) * 0.12f);
                copy.SetFloat("_Metallic", 0f);
                copy.SetFloat("_Metallic", Mathf.Clamp01(metallic));

                if (source.HasProperty("_EmissionColor") && source.IsKeywordEnabled("_EMISSION"))
                {
                    copy.EnableKeyword("_EMISSION");
                    copy.SetColor("_EmissionColor", source.GetColor("_EmissionColor"));
                    copy.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
                }

                bool transparent = color.a < 0.95f;
                if (transparent)
                {
                    copy.SetFloat("_Mode", 3f);                       // Transparent
                    copy.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                    copy.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                    copy.SetInt("_ZWrite", 0);
                    copy.DisableKeyword("_ALPHATEST_ON");
                    copy.EnableKeyword("_ALPHABLEND_ON");
                    copy.renderQueue = (int)RenderQueue.Transparent;
                }

                converted[source] = copy;
            }

            slots[slot] = copy;
            }
            renderer.sharedMaterials = slots;
        }

        Debug.Log("[RENDER] converted " + converted.Count + " materials for the built-in capture");
    }

    // Diagnostic: the deck, ballast and ground render white no matter what light is removed.
    // Forcing them to a plain mid-grey Standard material separates the material path from
    // the capture path: grey here means the textures or their import are at fault.
    static void ForceGreyProbe()
    {
        var standard = Shader.Find("Standard");
        if (standard == null) return;

        var grey = new Material(standard);
        grey.name = "GreyProbe";
        grey.SetColor("_Color", new Color(0.45f, 0.45f, 0.45f));
        grey.SetFloat("_Glossiness", 0.1f);
        grey.SetFloat("_Metallic", 0f);

        int forced = 0;
        foreach (var renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            string n = renderer.gameObject.name;
            if (n.Contains("Deck") || n.Contains("Ballast") || n.Contains("Ground") || n.Contains("Fascia"))
            {
                renderer.sharedMaterial = grey;
                forced++;
            }
        }

        Debug.Log("[RENDER] grey probe applied to " + forced + " surfaces");
    }

    // Under the shed the only light on the roof underside and the platform soffits is ambient,
    // so the capture adds a broad bounce off the paving and lifts the ambient a little. This is
    // the capture's light, not the game's.
    static void LightTheShed()
    {
        RenderSettings.ambientLight = new Color(0.40f, 0.42f, 0.45f);
        RenderSettings.reflectionIntensity = 0.20f;
        AddBuiltInFill("Shed bounce up", 0.55f, new Vector3(-78f, 20f, 0f));
        AddBuiltInFill("Shed bounce west", 0.22f, new Vector3(10f, 250f, 0f));
        Debug.Log("[RENDER] shed lighting: ambient 0.40 flat, two bounces");
    }

    static void ApplyBuiltInLighting()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.23f, 0.21f, 0.19f);
        RenderSettings.reflectionIntensity = 0.12f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.87f, 0.81f, 0.71f);
        // Light haze, and only far away. The heavy fog is what made the corridor read as a
        // wash; the user's rule is that the track stays crisp, so the fade starts late.
        RenderSettings.fogStartDistance = 700f;
        RenderSettings.fogEndDistance = 6500f;

        // The capture is not saved back to the scene. Isolate it from the existing URP light rig.
        var sun = RenderSettings.sun;
        int disabled = 0;
        foreach (var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (light != sun && light.enabled) { light.enabled = false; disabled++; }
        }
        // Reflection probes stay on: without them the shed steel and the glass go flat.
        foreach (var probe in UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None))
            probe.enabled = true;
        QualitySettings.pixelLightCount = 6;
        Debug.Log($"[RENDER] disabled {disabled} scene lights before adding capture fills");
        if (sun != null)
        {
            sun.intensity = 1.55f;
            sun.color = new Color(1f, 0.88f, 0.72f);
            sun.enabled = true;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 1f;
            sun.transform.rotation = Quaternion.Euler(24f, 100f, 0f);
        }

        AddBuiltInFill("Capture fill down", 0.34f, new Vector3(85f, 10f, 0f));
        AddBuiltInFill("Capture fill front", 0.24f, new Vector3(30f, 180f, 0f));
        AddBuiltInFill("Capture fill side", 0.18f, new Vector3(22f, 285f, 0f));

        // Broad bounce from the platform and glazed ends, aimed at the faces that stayed dark.
        AddBuiltInFill("Platform bounce east", 0.30f, new Vector3(-34f, 90f, 0f));
        AddBuiltInFill("Platform bounce west", 0.36f, new Vector3(-32f, 270f, 0f));

        var sky = RenderSettings.skybox;
        if (sky != null && sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", 0.72f);
    }

    static void AddBuiltInFill(string name, float intensity, Vector3 euler)
    {
        var go = new GameObject(name);
        var light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = intensity;
        light.color = new Color(1f, 0.96f, 0.88f);
        light.shadows = LightShadows.None;
        go.transform.rotation = Quaternion.Euler(euler);
    }
}
