using UnityEngine;

// Day and night for the corridor, and the locomotive's headlight.
//
// Two rules from him decide how this is built. One sun only in daylight, and at night that same
// sun drops to moonlight rather than more lights being added: the five fill lights he complained
// about came from adding light to fix darkness. And the headlight has to be a real light aimed
// down the rails, not a glowing disc: at night, with it on, the track ahead is lit.
public class NightMode : MonoBehaviour
{
    public static NightMode Instance;

    public Light sun;
    public bool night;
    public bool headlightOn;

    TrainDrive drive;
    Transform loco;
    Light[] headlights = new Light[0];
    Transform[] lampFaces = new Transform[0];
    Renderer[] lampGlasses = new Renderer[0];
    Transform[] lampHalos = new Transform[0];
    Renderer[] lampHaloRenderers = new Renderer[0];
    Light[] lampSpill = new Light[0];
    float locoFront;
    Light[] poleLights = new Light[0];
    Material[] poleGlow = new Material[0];
    Material[] tubeGlow = new Material[0];
    readonly System.Collections.Generic.Dictionary<Material, Color> tubeColour =
        new System.Collections.Generic.Dictionary<Material, Color>();
    Material[] wetDeck = new Material[0];
    readonly System.Collections.Generic.Dictionary<Material, float> drySmoothness =
        new System.Collections.Generic.Dictionary<Material, float>();

    Color daySun = new Color(1f, 0.96f, 0.89f);
    Color nightSun = new Color(0.62f, 0.70f, 0.95f);
    float daySunIntensity = 1.15f;
    float nightSunIntensity = 0.05f;

    bool fogAtStart = true;
    Material daySkybox;

    void Awake()
    {
        Instance = this;
        fogAtStart = RenderSettings.fog;
        daySkybox = RenderSettings.skybox;
        drive = FindObjectOfType<TrainDrive>();

        if (sun == null) sun = FindSun();

        var found = new System.Collections.Generic.List<Light>();
        foreach (var light in FindObjectsOfType<Light>())
            if (light.name == "lamp light") found.Add(light);
        poleLights = found.ToArray();

        var glows = new System.Collections.Generic.List<Material>();
        foreach (var renderer in FindObjectsOfType<Renderer>())
        {
            if (renderer.name != "lamp head") continue;
            foreach (var material in renderer.sharedMaterials)
                if (material != null && !glows.Contains(material)) glows.Add(material);
        }
        poleGlow = glows.ToArray();

        var tubes = new System.Collections.Generic.List<Material>();
        var decks = new System.Collections.Generic.List<Material>();
        foreach (var renderer in FindObjectsOfType<Renderer>())
        {
            if (renderer.name == "platform tube")
            {
                foreach (var material in renderer.sharedMaterials)
                    if (material != null && !tubes.Contains(material)) tubes.Add(material);
                continue;
            }
            // The platform deck: the video's floor is wet and throws a long streak of the tube
            // light. A smoothness raise is the cheap version of that, with no reflection probe.
            var n = renderer.name.ToLowerInvariant();
            if (n.Contains("platform") || n.Contains("paving"))
            {
                foreach (var material in renderer.sharedMaterials)
                {
                    if (material == null || decks.Contains(material)) continue;
                    var mn = material.name.ToLowerInvariant();
                    if (mn.Contains("paving") || mn.Contains("platbrown") || mn.Contains("stone"))
                        decks.Add(material);
                }
            }
        }
        tubeGlow = tubes.ToArray();
        foreach (var material in tubeGlow)
            if (material.HasProperty("_BaseColor")) tubeColour[material] = material.GetColor("_BaseColor");
        wetDeck = decks.ToArray();
        foreach (var material in wetDeck)
            if (material.HasProperty("_Smoothness")) drySmoothness[material] = material.GetFloat("_Smoothness");

        BuildHeadlights();
        SetNight(false);
        Debug.Log("[NIGHT] day and night ready: one sun " + (sun != null ? sun.name : "MISSING")
                  + ", " + poleLights.Length + " pole lights, " + poleGlow.Length
                  + " lamp materials, " + tubeGlow.Length + " tube materials, " + wetDeck.Length
                  + " deck materials, " + headlights.Length + " headlights built");
    }

    // The first directional light in the scene was a fill light called "Fill across platforms", not
    // the sun, so the sun is looked up by name first and only then by brightness. It is looked up
    // again whenever it is needed, because the scene strips stray lights at start and a reference
    // taken in Awake can end up pointing at something that no longer exists.
    Light FindSun()
    {
        Light best = null;
        foreach (var light in FindObjectsOfType<Light>())
        {
            if (light.type != LightType.Directional) continue;
            if (light.gameObject.name == "Sun" || light.name == "Sun") return light;
            if (best == null || light.intensity > best.intensity) best = light;
        }
        return best;
    }

    // Two spot lights, one on each of the locomotive's own headlamps.
    //
    // The model does not name its lamps: it is one geometry mesh with five materials and no object,
    // node or material called lamp, light, lens or headlight. So the lights are put on the nose
    // where the night frame shows the two lamp lenses, symmetric about the centreline at two thirds
    // of the body height, and their forward offset is taken from the model's own bounds rather than
    // from a number picked by hand.
    // Four lamps, where the model has them.
    //
    // He counted them: two on the roof above the cab and two in the front face, and he wants light
    // out of all four rather than a pair of spots somewhere near the nose. The model names none of
    // them, so they are found in its own geometry: the front of the locomotive is the furthest
    // point forward, the roof lamps are the vertices at the front of the roof, and the face lamps
    // are the vertices on the front plane at lamp height. Each side is then the mean of the
    // vertices that fall in that region, so the emitters sit where the geometry is, not where we
    // would have put them.
    void BuildHeadlights()
    {
        if (drive == null || drive.consist == null) return;

        foreach (var t in drive.consist.GetComponentsInChildren<Transform>())
        {
            var name = t.name.ToLowerInvariant();
            if (name.Contains("loco")) { loco = t; break; }
        }
        if (loco == null) loco = drive.consist;

        var lights = new System.Collections.Generic.List<Light>();
        var found = LampPositions();
        for (int i = 0; i < found.Count; i++)
        {
            var p = found[i];
            bool roof = i < 2;
            var go = new GameObject(roof ? (i == 0 ? "headlight upper left" : "headlight upper right")
                                         : (i == 2 ? "headlight lower left" : "headlight lower right"));
            go.transform.SetParent(loco, false);
            var light = go.AddComponent<Light>();
            light.type = LightType.Spot;
            if (roof)
            {
                // The upper pair, just under the windscreen: bright, white and long. In his
                // photograph these are the ones that carry at distance.
                // A long narrow wedge: it has to run away down the line and still be bright far
                // out, so it is a tight cone with a long range rather than a wide wash.
                light.range = 460f;
                light.spotAngle = 26f;
                light.innerSpotAngle = 8f;
                light.intensity = 3000f;
                light.color = new Color(1f, 0.98f, 0.94f);
            }
            else
            {
                // The lower pair, wide apart at buffer beam height: warmer, dimmer, and spread wide,
                // which is how they look on the real locomotive. A wide short fan: the near ground and the platform edge, dying quickly so it
                // never merges with the upper pair's wedge into one pool.
                light.range = 45f;
                light.spotAngle = 95f;
                light.innerSpotAngle = 58f;
                light.intensity = 70f;
                light.color = new Color(1f, 0.86f, 0.66f);
            }
            // Four shadow casting spots is too much for a phone; the shape of the beams does the
            // work the shadows would have done.
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            light.enabled = false;
            lights.Add(light);
            lampLocal.Add(loco.InverseTransformPoint(p));
        }
        headlights = lights.ToArray();
        BuildLampFaces();
        Debug.Log("[LIGHT] " + lights.Count + " headlights on the locomotive's own lamps: "
                  + (lampLocal.Count > 0 ? lampLocal[0].ToString("F2") : "-")
                  + " and three more, in the locomotive's own frame; upper pair "
                  + (headlights.Length > 0 ? headlights[0].spotAngle.ToString("F0") + " deg over "
                     + headlights[0].range.ToString("F0") + " m at " + headlights[0].intensity.ToString("F0") : "-")
                  + ", lower pair "
                  + (headlights.Length > 2 ? headlights[2].spotAngle.ToString("F0") + " deg over "
                     + headlights[2].range.ToString("F0") + " m at " + headlights[2].intensity.ToString("F0") : "-")
                  + ", " + lampFaces.Length + " lit lamp lenses");
    }

    // The four emitters, on the locomotive's front face.
    //
    // He sent the photograph of the real thing, WABTEC 2675: two bright lamps high on the face,
    // close together either side of the centre line just under the windscreen, and two warmer ones
    // lower down and much wider apart, near the outer edges. All four are in the face; none are on
    // the roof. The model has no lamp meshes to find, so the face itself is found - the furthest
    // point forward on the locomotive - and the four emitters are placed on that plane at those
    // relative positions, taken from the face's own width and the body's own height.
    // The lamps themselves, not only what they light.
    //
    // He judges the arrangement by looking at the front of the locomotive, and in his photograph the
    // four lamps are the subject: four tight bright discs readable as four separate lights from
    // across a platform. Four spot lights alone put nothing at all on the face, because a spot light
    // has no body. So every emitter also carries a small bright lens of its own, in the lamp's own
    // colour, switched with the lights.
    void BuildLampFaces()
    {
        var upper = LampMaterial("headlight lens upper", new Color(1f, 0.99f, 0.96f));
        var lower = LampMaterial("headlight lens lower", new Color(1f, 0.88f, 0.68f));
        var faces = new System.Collections.Generic.List<Transform>();
        var glasses = new System.Collections.Generic.List<Renderer>();
        // The quads were sized in the model's own scale and came out four metres wide, so the size
        // here is given in metres and divided by the model's scale before it is applied.
        float modelScale = Mathf.Max(0.0001f, loco.lossyScale.x);
        for (int i = 0; i < lampLocal.Count; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = i < 2 ? "headlight lamp upper " + i : "headlight lamp lower " + i;
            var collider = go.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
            go.transform.SetParent(loco, false);
            go.transform.localPosition = lampLocal[i];
            go.transform.localScale = Vector3.one * ((i < 2 ? 0.34f : 0.16f) / modelScale);
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = i < 2 ? upper : lower;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
            faces.Add(go.transform);
            glasses.Add(renderer);
        }
        lampFaces = faces.ToArray();
        lampGlasses = glasses.ToArray();

        // His reference has a halo round each lamp that visibly lights the nose and the air around
        // it. There is no bloom in this pipeline, so the halo is a painted sprite: a tight bright
        // core and a wide faint one, both turned to the camera, which reads the same way on a phone
        // and costs two transparent quads per lamp.
        var halo = HaloTexture();
        var haloTransforms = new System.Collections.Generic.List<Transform>();
        var haloRenderers = new System.Collections.Generic.List<Renderer>();
        for (int i = 0; i < lampLocal.Count; i++)
        {
            var colour = i < 2 ? new Color(1f, 0.97f, 0.90f) : new Color(1f, 0.80f, 0.55f);
            float scale = Mathf.Max(0.0001f, loco.lossyScale.x);
            Halo(loco, lampLocal[i], halo, colour, (i < 2 ? 1.5f : 0.7f) / scale, 1f, haloTransforms, haloRenderers);
            Halo(loco, lampLocal[i], halo, colour, (i < 2 ? 4.2f : 1.8f) / scale, 0.42f, haloTransforms, haloRenderers);
        }
        lampHalos = haloTransforms.ToArray();
        lampHaloRenderers = haloRenderers.ToArray();

        // A short range point light at each lamp, so the nose itself and the face around the lamps
        // catch the light the way his reference shows, instead of the lamps floating as flat discs.
        var spills = new System.Collections.Generic.List<Light>();
        for (int i = 0; i < lampLocal.Count; i++)
        {
            var go = new GameObject(i < 2 ? "headlight spill upper " + i : "headlight spill lower " + i);
            go.transform.SetParent(loco, false);
            go.transform.localPosition = lampLocal[i] + Vector3.forward * 0.25f;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = i < 2 ? 9f : 5f;
            light.intensity = i < 2 ? 5f : 2.5f;
            light.color = i < 2 ? new Color(1f, 0.96f, 0.88f) : new Color(1f, 0.78f, 0.52f);
            light.shadows = LightShadows.None;
            light.enabled = false;
            spills.Add(light);
        }
        lampSpill = spills.ToArray();
        for (int i = 0; i < faces.Count; i++)
            Debug.Log("[LIGHT] lens " + i + " at world " + faces[i].position.ToString("F2")
                      + " scale " + faces[i].lossyScale.ToString("F2")
                      + " shader " + (glasses[i].sharedMaterial != null && glasses[i].sharedMaterial.shader != null
                                      ? glasses[i].sharedMaterial.shader.name : "none")
                      + " colour " + (glasses[i].sharedMaterial != null && glasses[i].sharedMaterial.HasProperty("_BaseColor")
                                      ? glasses[i].sharedMaterial.GetColor("_BaseColor").ToString("F2") : "n/a"));
    }

    // A lamp lens that is lit, rather than a light that has no body.
    //
    // The lens material is called "headlight lens", not "headlight glass", and that is not a
    // preference: MainMenu's visual budget swaps every material whose name contains "glass" for an
    // opaque dark stand-in on LOW quality, and it runs after these are built, so the lenses were
    // being swapped for a dark material and came out as four dark balls on the face.
    //
    // The first attempt drew each lamp as a transparent quad and came out as an opaque grey square
    // four metres across: the particle shader took no texture and the quad took the model's own
    // scale. The second attempt made the lens a small sphere with an emissive lit material, and the
    // four spheres sat on the face as dark grey balls, because emission on a material made at run
    // time did not light up. An unlit shader cannot fail that way: the lens shows its own colour
    // whatever the light in the scene is doing, which is what a lit lamp looks like.
    // One halo sprite: a soft round photograph of a lamp glow, drawn on a quad that faces the camera.
    static void Halo(Transform loco, Vector3 localPosition, Texture2D texture, Color colour, float size,
                     float strength, System.Collections.Generic.List<Transform> transforms,
                     System.Collections.Generic.List<Renderer> renderers)
    {
        var go = new GameObject("headlight halo");
        go.transform.SetParent(loco, false);
        go.transform.localPosition = localPosition + Vector3.forward * 0.08f;
        var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                                   new Vector2(0.5f, 0.5f), texture.width);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = new Color(colour.r, colour.g, colour.b, strength);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.enabled = false;
        go.transform.localScale = Vector3.one * size;
        transforms.Add(go.transform);
        renderers.Add(renderer);
    }

    // A soft round glow: white in the middle, gone at the rim, with a long shoulder so the halo has
    // the size his reference has without a post processing bloom.
    static Texture2D HaloTexture()
    {
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true);
        var pixels = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f;
                float dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float core = Mathf.Clamp01(1f - d / 0.18f);
                core *= core;
                float halo = Mathf.Clamp01(1f - d);
                halo = halo * halo * halo * halo;
                float a = Mathf.Clamp01(core + halo);
                pixels[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(true);
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    static Material LampMaterial(string name, Color tint)
    {
        // Unlit/Color is a flat colour with no texture in it at all, which is what a lit lens is.
        // URP's Unlit samples its base map, and a material made at run time has none, so the first
        // unlit attempt came out dark: the sample was black however white the colour was.
        var shader = Shader.Find("Unlit/Color");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
        var material = new Material(shader) { name = name };
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", Texture2D.whiteTexture);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
        if (material.HasProperty("_Color")) material.SetColor("_Color", tint);
        if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 0f);
        material.renderQueue = 2000;
        return material;
    }

    readonly System.Collections.Generic.List<Vector3> lampLocal = new System.Collections.Generic.List<Vector3>();

    System.Collections.Generic.List<Vector3> LampPositions()
    {
        var result = new System.Collections.Generic.List<Vector3>();
        var forward = loco.forward;
        var right = Vector3.Cross(Vector3.up, forward).normalized;
        var origin = loco.position;

        float maxForward = float.MinValue, maxUp = float.MinValue, minUp = float.MaxValue;
        float faceHalfWidth = 0f;
        var points = new System.Collections.Generic.List<Vector3>();   // forward, lateral, height
        foreach (var filter in loco.GetComponentsInChildren<MeshFilter>())
        {
            var mesh = filter.sharedMesh;
            if (mesh == null) continue;
            var m = filter.transform.localToWorldMatrix;
            var verts = mesh.vertices;
            for (int i = 0; i < verts.Length; i++)
            {
                var d = m.MultiplyPoint3x4(verts[i]) - origin;
                var p = new Vector3(Vector3.Dot(d, forward), Vector3.Dot(d, right), Vector3.Dot(d, Vector3.up));
                points.Add(p);
                if (p.x > maxForward) maxForward = p.x;
                if (p.z > maxUp) maxUp = p.z;
                if (p.z < minUp) minUp = p.z;
            }
        }
        if (points.Count == 0) return result;

        foreach (var p in points)
            if (p.x > maxForward - 0.6f && Mathf.Abs(p.y) > faceHalfWidth) faceHalfWidth = Mathf.Abs(p.y);
        if (faceHalfWidth < 0.5f) faceHalfWidth = 1.5f;
        float bodyHeight = Mathf.Max(0.5f, maxUp - minUp);

        Vector3 At(float lateral, float height) => origin + forward * (maxForward + 0.06f)
                                                 + right * lateral + Vector3.up * (minUp + bodyHeight * height);

        // The main pair sits at the top of the nose, above the screen band, close to the centre
        // line: that is where his reference puts them, and where they stop reading as a pair of eyes.
        result.Add(At(-0.26f * faceHalfWidth, 0.94f));
        result.Add(At(0.26f * faceHalfWidth, 0.94f));
        // The lower pair are small warm points at the outer corners of the face, well below and
        // outboard of the main pair.
        result.Add(At(-0.86f * faceHalfWidth, 0.28f));
        result.Add(At(0.86f * faceHalfWidth, 0.28f));
        return result;
    }

    // How far in front of the locomotive's centre its nose is, from the model's own bounds.
    float FrontOffset(Vector3 forward)
    {
        if (locoFront > 0f) return locoFront;
        float best = 0f;
        foreach (var renderer in loco.GetComponentsInChildren<Renderer>())
        {
            var b = renderer.bounds;
            float centre = Vector3.Dot(b.center, forward);
            float reach = Mathf.Abs(b.extents.x * forward.x) + Mathf.Abs(b.extents.z * forward.z);
            if (centre + reach > best) best = centre + reach;
        }
        var origin = Vector3.Dot(loco.position, forward);
        locoFront = Mathf.Max(best - origin, 0f);
        if (locoFront < 1f) locoFront = 4f;
        return locoFront;
    }

    void LateUpdate()
    {
        if (headlights.Length == 0) return;
        for (int i = 0; i < headlights.Length; i++)
        {
            var light = headlights[i];
            if (light == null) continue;
            // The lamps are children of the locomotive, so they travel and turn with it. The roof
            // pair looks a little down the line, the face pair a little more, because it sits lower
            // and its job is the rail just ahead of the nose.
            light.transform.localPosition = i < lampLocal.Count ? lampLocal[i] : Vector3.zero;
            light.transform.localRotation = Quaternion.Euler(i < 2 ? 2f : 14f, 0f, 0f);
        }
        // The halos face the camera, so they read as round from wherever the frame is taken.
        var cam = Camera.main;
        if (cam != null)
            for (int i = 0; i < lampHalos.Length; i++)
                if (lampHalos[i] != null) lampHalos[i].rotation = cam.transform.rotation;
    }

    public void ToggleNight() { SetNight(!night); }
    public void ToggleHeadlight() { SetHeadlight(!headlightOn); }

    public void SetHeadlight(bool on)
    {
        headlightOn = on;
        foreach (var light in headlights) if (light != null) light.enabled = on;
        foreach (var glass in lampGlasses) if (glass != null) glass.enabled = on;
        foreach (var halo in lampHaloRenderers) if (halo != null) halo.enabled = on;
        foreach (var spill in lampSpill) if (spill != null) spill.enabled = on;
    }

    public void SetNight(bool on)
    {
        night = on;

        if (sun == null) sun = FindSun();
        if (sun != null)
        {
            sun.intensity = on ? nightSunIntensity : daySunIntensity;
            sun.color = on ? nightSun : daySun;
            sun.transform.rotation = Quaternion.Euler(on ? 52f : 38f, -34f, 0f);
        }

        if (on)
        {
            // Night as he described it: the ground and the buildings go dark, and the poles are what
            // is lit. Ambient at 0.03 is what makes the station's own buildings read as shadow
            // rather than as a dimmed daytime model.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.030f, 0.034f, 0.048f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.02f, 0.025f, 0.045f);
            RenderSettings.fogDensity = 0.0022f;
        }
        else
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.47f);
            // His visual budget decides whether there is fog at all in daylight, so day puts it back
            // the way the budget left it rather than switching it on.
            RenderSettings.fog = fogAtStart;
            RenderSettings.fogColor = new Color(0.62f, 0.66f, 0.72f);
            RenderSettings.fogDensity = 0.0007f;
        }

        // The camera was rendering the skybox, so a dimmed sun still sat under a bright daytime
        // sky and the frames read as daylight. At night the sky is switched off and the camera
        // clears to a dark colour; in daylight the skybox comes back.
        RenderSettings.skybox = on ? null : daySkybox;
        foreach (var camera in FindObjectsOfType<Camera>())
        {
            camera.clearFlags = on ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
            if (on) camera.backgroundColor = new Color(0.03f, 0.04f, 0.09f);
        }

        foreach (var light in poleLights)
            if (light != null) light.enabled = on;

        // The tubes are the dominant light at the station at night: bright white, and dark in day.
        foreach (var material in tubeGlow)
        {
            if (material == null) continue;
            // Each run keeps its own colour: Misr's tubes are yellow, Sidi Gaber's white.
            Color tint;
            if (!tubeColour.TryGetValue(material, out tint)) tint = new Color(1f, 1f, 0.94f);
            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", on ? tint * 1.15f : Color.black);
            }
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", on ? tint : new Color(0.55f, 0.56f, 0.54f));
        }

        // Wet platform at night: the deck catches the tube light instead of sitting flat.
        foreach (var material in wetDeck)
        {
            if (material == null || !material.HasProperty("_Smoothness")) continue;
            float dry;
            if (drySmoothness.TryGetValue(material, out dry))
                material.SetFloat("_Smoothness", on ? Mathf.Max(dry, 0.82f) : dry);
        }

        foreach (var material in poleGlow)
        {
            if (material == null) continue;
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", on ? new Color(1f, 0.94f, 0.72f) : new Color(0.72f, 0.72f, 0.70f));
            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", on ? new Color(1f, 0.88f, 0.55f) * 2.2f : Color.black);
            }
        }

        Debug.Log("[NIGHT] " + (on ? "night" : "day") + ": sun intensity "
                  + (sun != null ? sun.intensity.ToString("F2") : "-") + ", ambient "
                  + RenderSettings.ambientLight.ToString("F2") + ", pole lights " + poleLights.Length
                  + ", headlight " + (headlightOn ? "on" : "off"));
    }
}
