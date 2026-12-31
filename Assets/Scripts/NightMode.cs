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
    Light[] lampSpill = new Light[0];
    float locoFront;
    Light[] poleLights = new Light[0];
    Material[] poleGlow = new Material[0];
    Material[] tubeGlow = new Material[0];
    readonly System.Collections.Generic.Dictionary<Material, Color> tubeColour =
        new System.Collections.Generic.Dictionary<Material, Color>();
    Material[] wetDeck = new Material[0];
    // The railheads, which are 0.9 metallic and 0.92 smooth: at night that mirrored the blue night
    // sun and drew two thin blue lines along every road, which he read as a path line drawn over
    // the track. They are knocked back to a rough metal after dark and restored in the day.
    Material[] railSteel = new Material[0];
    // Every material in the scene, so the environment reflection can be switched off wholesale after
    // dark. The custom reflection cube alone did not do it: the blue lines down the rails survived it
    // unchanged, and they are the same in the headlight-on and headlight-off frames, which means they
    // are the ambient environment reflection and nothing to do with the lamp.
    Material[] everyMaterial = new Material[0];
    readonly System.Collections.Generic.Dictionary<Camera, Vector2> cameraClearSaved =
        new System.Collections.Generic.Dictionary<Camera, Vector2>();
    Color dayBackground = new Color(0.62f, 0.72f, 0.85f);
    readonly System.Collections.Generic.Dictionary<Material, float> railSmoothness =
        new System.Collections.Generic.Dictionary<Material, float>();
    readonly System.Collections.Generic.Dictionary<Material, float> railMetallic =
        new System.Collections.Generic.Dictionary<Material, float>();
    readonly System.Collections.Generic.Dictionary<Material, float> drySmoothness =
        new System.Collections.Generic.Dictionary<Material, float>();

    Color daySun = new Color(1f, 0.96f, 0.89f);
    // Nearly neutral. It was (0.62, 0.70, 0.95), and that blue painted a specular line along every
    // rail and pushed the whole train towards white at night, which is the other thing he said.
    Color nightSun = new Color(0.80f, 0.82f, 0.88f);
    float daySunIntensity = 1.35f;
    float nightSunIntensity = 0.05f;

    bool fogAtStart = true;
    Material daySkybox;

    void Awake()
    {
        Instance = this;
        fogAtStart = RenderSettings.fog;
        if (Camera.main != null) dayBackground = Camera.main.backgroundColor;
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
        var rails = new System.Collections.Generic.List<Material>();
        foreach (var renderer in FindObjectsOfType<Renderer>())
        {
            if (renderer == null) continue;
            foreach (var material in renderer.sharedMaterials)
            {
                if (material == null || rails.Contains(material)) continue;
                if (material.name == "rail steel") rails.Add(material);
            }
        }
        railSteel = rails.ToArray();

        var all = new System.Collections.Generic.HashSet<Material>();
        foreach (var renderer in FindObjectsOfType<Renderer>())
        {
            if (renderer == null) continue;
            foreach (var material in renderer.sharedMaterials) if (material != null) all.Add(material);
        }
        everyMaterial = new Material[all.Count];
        all.CopyTo(everyMaterial);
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
        foreach (var material in railSteel)
        {
            if (material.HasProperty("_Smoothness")) railSmoothness[material] = material.GetFloat("_Smoothness");
            if (material.HasProperty("_Metallic")) railMetallic[material] = material.GetFloat("_Metallic");
        }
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
    // A one-pixel cube, almost black: what the scene reflects at night instead of the daytime sky.
    static Cubemap darkReflection;
    static Cubemap DarkReflection()
    {
        if (darkReflection != null) return darkReflection;
        darkReflection = new Cubemap(1, TextureFormat.RGBA32, false);
        var dark = new Color(0.015f, 0.016f, 0.020f, 1f);
        for (int face = 0; face < 6; face++) darkReflection.SetPixel((CubemapFace)face, 0, 0, dark);
        darkReflection.Apply();
        return darkReflection;
    }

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

    // Two spot lights on each of the locomotive's own two lamps.
    //
    // The model is one geometry mesh with five materials and no object, node or material called
    // lamp, light, lens or headlight. Read as geometry its nose carries exactly two lamps: two
    // round recesses 0.27 m across, centred 0.97 m either side of the centre line and 3.03 m above
    // rail, just under the windscreen at its outer ends. That is measured off the mesh, and there
    // is no lamp above the windscreen, none on the roof line and none anywhere else on the nose.
    //
    // So the emitters go in the two recesses the model already has, and nothing is added to it.
    // Each lamp carries a long narrow wedge that runs away down the line, and a wide short fan for
    // the ground just ahead of the nose.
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
        var pitches = new System.Collections.Generic.List<float>();
        var found = LampPositions();
        for (int i = 0; i < found.Count; i++)
        {
            var p = found[i];
            lampPoints.Add(loco.InverseTransformPoint(p));
            for (int k = 0; k < 2; k++)
            {
                var go = new GameObject("headlight " + (k == 0 ? "beam " : "near ")
                                        + (i == 0 ? "left" : "right"));
                go.transform.SetParent(loco, false);
                var light = go.AddComponent<Light>();
                light.type = LightType.Spot;
                if (k == 0)
                {
                    // The wedge: a tight cone with a long range rather than a wide wash, so it is
                    // still bright far down the line.
                    light.range = 520f;
                    light.spotAngle = 30f;
                    light.innerSpotAngle = 9f;
                    light.intensity = 5200f;
                    light.color = new Color(1f, 0.98f, 0.94f);
                    pitches.Add(2f);
                }
                else
                {
                    // The near fan: the ground and the platform edge just ahead, dying quickly so
                    // it never merges with the wedge into one pool. Kept close to white, because
                    // the warm tint it had is what turned the red face pink.
                    // The fan is what actually lights the rail under the nose: it was 55 over 45 m,
                    // which at the lamp's 3 m height put almost nothing on the ballast. He asked for
                    // the rails to be lit, not for a glowing lamp.
                    light.range = 130f;
                    light.spotAngle = 58f;
                    light.innerSpotAngle = 30f;
                    light.intensity = 430f;
                    light.color = new Color(1f, 0.93f, 0.86f);
                    pitches.Add(14f);
                }
                light.shadows = LightShadows.None;
                light.renderMode = LightRenderMode.ForcePixel;
                light.enabled = false;
                lights.Add(light);
                lampLocal.Add(loco.InverseTransformPoint(p));
            }
        }
        headlights = lights.ToArray();
        lampPitch = pitches.ToArray();
        BuildLampFaces();
        Debug.Log("[LIGHT] " + lights.Count + " headlights in the locomotive's own 2 lamp recesses: "
                  + (lampLocal.Count > 0 ? lampLocal[0].ToString("F2") : "-")
                  + ", beam "
                  + (headlights.Length > 0 ? headlights[0].spotAngle.ToString("F0") + " deg over "
                     + headlights[0].range.ToString("F0") + " m at " + headlights[0].intensity.ToString("F0") : "-")
                  + ", near fan "
                  + (headlights.Length > 1 ? headlights[1].spotAngle.ToString("F0") + " deg over "
                     + headlights[1].range.ToString("F0") + " m at " + headlights[1].intensity.ToString("F0") : "-")
                  + ", " + lampFaces.Length + " lit lamp lenses");
    }

    // The lamps themselves, not only what they light.
    //
    // Two lamps, in the model's own two recesses, each a lens 0.27 m across - the size of the
    // recess - so what lights up is the lamp the model carries. No painted glow: he looked at the
    // halo sprites and said so plainly, two glowing circles on the nose, not lamps.
    void BuildLampFaces()
    {
        var lens = LampMaterial("headlight lens", new Color(1f, 0.98f, 0.94f));
        var faces = new System.Collections.Generic.List<Transform>();
        var glasses = new System.Collections.Generic.List<Renderer>();
        // Sizes are given in metres and divided by the model's own scale before they are applied:
        // the model imports at its own scale, and a quad sized in its units came out metres wide.
        float modelScale = Mathf.Max(0.0001f, loco.lossyScale.x);
        for (int i = 0; i < lampPoints.Count; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = i == 0 ? "headlight lamp left" : "headlight lamp right";
            var collider = go.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
            go.transform.SetParent(loco, false);
            go.transform.localPosition = lampPoints[i];
            go.transform.localScale = Vector3.one * (FaceLampDiameter / modelScale);
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = lens;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
            faces.Add(go.transform);
            glasses.Add(renderer);
        }
        lampFaces = faces.ToArray();
        lampGlasses = glasses.ToArray();

        // A short range point light at each lamp, in front of the lens and a little below it, so
        // the face around the lamp catches the light. Short on purpose: the grey roof box sits
        // 0.6 m behind the nose tip and 1.0 m above these lamps, and the long range spill it had
        // lit that box up until it read as a third lamp on the nose.
        var spills = new System.Collections.Generic.List<Light>();
        var forward = loco.forward;
        for (int i = 0; i < lampPoints.Count; i++)
        {
            var go = new GameObject("headlight spill " + (i == 0 ? "left" : "right"));
            go.transform.SetParent(loco, false);
            go.transform.localPosition = lampPoints[i]
                + loco.InverseTransformDirection(forward * 0.20f - Vector3.up * 0.08f);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 1.3f;
            light.intensity = 1.2f;
            light.color = new Color(1f, 0.95f, 0.90f);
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
    readonly System.Collections.Generic.List<Vector3> lampPoints = new System.Collections.Generic.List<Vector3>();
    float[] lampPitch = new float[0];
    GameObject upperRoot;
    Light[] upperSpill = new Light[0];

    // The two lamps the locomotive actually carries, read off its own mesh.
    //
    // Measured off Assets/Models/loco_final.obj and checked against a head on render of the mesh:
    // the nose carries exactly two lamps, as two round recesses 0.27 m across, centred 0.97 m
    // either side of the centre line and 3.03 m above rail, just under the windscreen at its outer
    // ends. There is no lamp above the windscreen, on the roof line, or anywhere else on the nose.
    // Nothing is added to the model: the emitters go in the two recesses it already has.
    const float FaceLampLateral = 0.97f;
    const float FaceLampHeight = 3.03f;
    const float FaceLampDiameter = 0.27f;

    // How far forward the nose is at a given offset from the centre line and height above rail:
    // the furthest forward vertex within a lamp's width of that point. A lens put on the nose's
    // single furthest point would hang in the air, because at 0.97 m out the body has curved back.
    float NoseForward(float lateral, float height)
    {
        var forward = loco.forward;
        var right = Vector3.Cross(Vector3.up, forward).normalized;
        var origin = loco.position;
        float best = float.MinValue;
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
                if (Mathf.Abs(p.y - lateral) > 0.14f || Mathf.Abs(p.z - height) > 0.14f) continue;
                if (p.x > best) best = p.x;
            }
        }
        return best;
    }

    System.Collections.Generic.List<Vector3> LampPositions()
    {
        var result = new System.Collections.Generic.List<Vector3>();
        var forward = loco.forward;
        var right = Vector3.Cross(Vector3.up, forward).normalized;
        var origin = loco.position;

        foreach (float side in new[] { -1f, 1f })
        {
            float lateral = side * FaceLampLateral;
            float front = NoseForward(lateral, FaceLampHeight);
            if (front < -1000f) front = 4.5f;   // no vertex found: fall back to the nose, never NaN
            result.Add(origin + forward * (front + 0.01f)
                       + right * lateral + Vector3.up * FaceLampHeight);
        }
        return result;
    }

    // The pair he says the locomotive carries above the windscreen.
    //
    // The model does not have them: read as geometry, its nose has two lamps and nothing above the
    // windscreen. He says the real locomotive has four, two above and two on the face, and Main is
    // asking him to choose between what his mesh has and what he remembers, so both are rendered
    // and he picks. This pair is built only when it is switched on, it adds no beams - the beams
    // stay in the model's own two recesses - and it is never left on by default.
    // Above the windscreen, on the red band under the roof, and proud of it. At 4.05 m the pair sat
    // inside the model's own grey roof box, which is 0.78 m wide and reaches 4.44 m forward, so in
    // the head on frame they were completely hidden and the two frames came out identical.
    // Frozen by him on 30 Dec 2026: the upper pair plus the reflecting windscreen is the chosen
    // configuration and it does not change until the game is finished. See NOTES.md, "Settled:
    // the headlights". Do not move, resize or remove them, and do not touch the glass.
    const float UpperLampLateral = 0.42f;
    const float UpperLampHeight = 3.85f;
    const float UpperLampDiameter = 0.20f;

    public void SetUpperLamps(bool on)
    {
        if (loco == null) return;
        if (upperRoot == null)
        {
            if (!on) return;
            BuildUpperLamps();
            if (upperRoot == null) return;
        }
        upperRoot.SetActive(on);
        foreach (var light in upperSpill) if (light != null) light.enabled = on && headlightOn;
        Debug.Log("[LIGHT] upper pair " + (on ? "on" : "off"));
    }

    void BuildUpperLamps()
    {
        upperRoot = new GameObject("headlight upper pair");
        upperRoot.transform.SetParent(loco, false);
        float modelScale = Mathf.Max(0.0001f, loco.lossyScale.x);
        var forward = loco.forward;
        var right = Vector3.Cross(Vector3.up, forward).normalized;
        var origin = loco.position;
        var housing = LampMaterial("headlight housing", new Color(0.12f, 0.12f, 0.13f));
        var lens = LampMaterial("headlight lens", new Color(1f, 0.98f, 0.94f));
        var spills = new System.Collections.Generic.List<Light>();
        for (int i = 0; i < 2; i++)
        {
            float lateral = (i == 0 ? -1f : 1f) * UpperLampLateral;
            float front = NoseForward(lateral, UpperLampHeight);
            if (front < -1000f) front = 4.35f;
            var at = origin + forward * front + right * lateral + Vector3.up * UpperLampHeight;

            // A short can on the roof front with the lens in its mouth, rather than a disc on the
            // paint: at this size a bare disc reads as a sticker.
            var can = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            can.name = "headlight upper can " + i;
            var canCollider = can.GetComponent<Collider>();
            if (canCollider != null) Object.DestroyImmediate(canCollider);
            can.transform.SetParent(upperRoot.transform, true);
            can.transform.position = at + forward * 0.12f;
            can.transform.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(90f, 0f, 0f);
            can.transform.localScale = new Vector3(0.28f, 0.05f, 0.28f) / modelScale;
            var canRenderer = can.GetComponent<Renderer>();
            canRenderer.sharedMaterial = housing;
            canRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var face = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            face.name = "headlight upper lens " + i;
            var faceCollider = face.GetComponent<Collider>();
            if (faceCollider != null) Object.DestroyImmediate(faceCollider);
            face.transform.SetParent(upperRoot.transform, true);
            face.transform.position = at + forward * 0.20f;
            face.transform.localScale = Vector3.one * (UpperLampDiameter / modelScale);
            var faceRenderer = face.GetComponent<Renderer>();
            faceRenderer.sharedMaterial = lens;
            faceRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            faceRenderer.receiveShadows = false;

            var spillGo = new GameObject("headlight upper spill " + i);
            spillGo.transform.SetParent(upperRoot.transform, true);
            spillGo.transform.position = at + forward * 0.34f - Vector3.up * 0.06f;
            var spill = spillGo.AddComponent<Light>();
            spill.type = LightType.Point;
            spill.range = 1.2f;
            spill.intensity = 1.0f;
            spill.color = new Color(1f, 0.95f, 0.90f);
            spill.shadows = LightShadows.None;
            spill.enabled = false;
            spills.Add(spill);
        }
        upperSpill = spills.ToArray();
        Debug.Log("[LIGHT] upper pair built at " + UpperLampLateral.ToString("F2") + " m either side, "
                  + UpperLampHeight.ToString("F2") + " m up, no beams");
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
            // The lamps are children of the locomotive, so they travel and turn with it. The
            // wedge looks a little down the line; the near fan a little more, because its job is
            // the rail just ahead of the nose.
            light.transform.localPosition = i < lampLocal.Count ? lampLocal[i] : Vector3.zero;
            light.transform.localRotation = Quaternion.Euler(i < lampPitch.Length ? lampPitch[i] : 2f, 0f, 0f);
        }
    }

    public void ToggleNight() { SetNight(!night); }
    public void ToggleHeadlight() { SetHeadlight(!headlightOn); }

    public void SetHeadlight(bool on)
    {
        headlightOn = on;
        foreach (var light in headlights) if (light != null) light.enabled = on;
        foreach (var glass in lampGlasses) if (glass != null) glass.enabled = on;
        foreach (var spill in lampSpill) if (spill != null) spill.enabled = on;
        foreach (var spill in upperSpill) if (spill != null) spill.enabled = on && upperRoot != null && upperRoot.activeSelf;
    }

    public void SetNight(bool on)
    {
        night = on;

        if (sun == null) sun = FindSun();
        if (sun != null)
        {
            sun.intensity = on ? nightSunIntensity : daySunIntensity;
            sun.color = on ? nightSun : daySun;
            // The day sun sits where the scene's own Daylight pass puts it, so a still and the phone
            // light the line the same way. At 38 degrees it was low enough that the shadows fell long
            // across the platforms and the far end of the station was in its own shade.
            sun.transform.rotation = Quaternion.Euler(on ? 52f : 52f, 140f, 0f);
        }

        if (on)
        {
            // Night as he described it: the ground and the buildings go dark, and the poles are what
            // is lit. Ambient at 0.03 is what makes the station's own buildings read as shadow
            // rather than as a dimmed daytime model.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            // Low enough to be night, high enough that the locomotive's livery still reads: at 0.03
            // everything that was not under a lamp came out white or black, and he said the train had
            // lost its colours.
            // Neutral, not blue. The blue tint I put here first was what turned the pale ends of the
            // sleepers into two dotted blue lines running along the track at night - he read them as a
            // debug overlay, and at 0.085 they were bright enough to look like one.
            RenderSettings.ambientLight = new Color(0.085f, 0.084f, 0.080f);
            RenderSettings.fog = true;
            // Neutral, not blue. A blue fog colour is the third candidate for the two thin blue
            // lines: it is the only other blue left in the night scene once the sun and the
            // reflections are neutral, and it is what every distant surface is tinted towards.
            RenderSettings.fogColor = new Color(0.022f, 0.022f, 0.024f);
            RenderSettings.fogDensity = 0.0022f;
        }
        else
        {
            // Daylight is three colours, not one. A single flat ambient value lit the shaded side of
            // every wall to the same brightness as the sunlit side, which is most of why the scene
            // read as a drawing however much detail went into it.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.44f, 0.53f, 0.66f);
            RenderSettings.ambientEquatorColor = new Color(0.56f, 0.52f, 0.44f);
            RenderSettings.ambientGroundColor = new Color(0.34f, 0.30f, 0.25f);
            RenderSettings.ambientIntensity = 0.62f;
            // His visual budget decides whether there is fog at all in daylight, so day puts it back
            // the way the budget left it rather than switching it on. Warm and dusty, not blue-grey:
            // the air over the Delta is what the far end of the line fades into.
            RenderSettings.fog = fogAtStart;
            RenderSettings.fogColor = new Color(0.74f, 0.72f, 0.66f);
            RenderSettings.fogDensity = 0.0016f;
        }

        // The camera was rendering the skybox, so a dimmed sun still sat under a bright daytime
        // sky and the frames read as daylight. At night the sky is switched off and the camera
        // clears to a dark colour; in daylight the skybox comes back.
        // The reflections are the other half of the blue line, and the half that the rail smoothness
        // could not touch: a surface seen edge on reflects the environment at nearly 100 per cent
        // whatever its smoothness, so the rail sides went on mirroring the DAY sky all night and drew
        // two thin blue lines down every road. After dark the environment reflection is a near-black
        // cube instead of the sky, so there is nothing blue left to reflect.
        RenderSettings.defaultReflectionMode = on
            ? UnityEngine.Rendering.DefaultReflectionMode.Custom
            : UnityEngine.Rendering.DefaultReflectionMode.Skybox;
        if (on) RenderSettings.customReflectionTexture = DarkReflection();
        UnityEngine.DynamicGI.UpdateEnvironment();

        // And the switch that does not depend on the probe being regenerated, which in a built player
        // it may not be: environment reflections off on every material for the night. Without this the
        // rails went on mirroring the daytime sky cube at grazing angles and drew two blue lines down
        // every road, on both our track and his swept section, headlight on or off.
        foreach (var material in everyMaterial)
        {
            if (material == null) continue;
            if (on)
            {
                material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                material.EnableKeyword("_GLOSSYREFLECTIONS_OFF");
            }
            else
            {
                material.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                material.DisableKeyword("_GLOSSYREFLECTIONS_OFF");
            }
        }

        RenderSettings.skybox = on ? null : daySkybox;

        // With the skybox off the camera clears to its background colour, and a one-pixel crack
        // anywhere in the track then shows that colour as a thin line along the rails. Black
        // background, so a crack is black and the same as the ballast beside it.
        foreach (var camera in Camera.allCameras)
        {
            if (camera == null) continue;
            if (on)
            {
                if (!cameraClearSaved.ContainsKey(camera))
                    cameraClearSaved[camera] = new Vector2((float)camera.clearFlags, 0f);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.004f, 0.004f, 0.005f);
            }
            else if (cameraClearSaved.ContainsKey(camera))
            {
                camera.clearFlags = (CameraClearFlags)(int)cameraClearSaved[camera].x;
                camera.backgroundColor = dayBackground;
            }
        }

        // Counted in the log so the next frame can say whether the switch actually reached the
        // materials, rather than being assumed to have worked.
        int reflectionsOff = 0;
        foreach (var material in everyMaterial)
            if (material != null && material.IsKeywordEnabled("_ENVIRONMENTREFLECTIONS_OFF")) reflectionsOff++;
        Debug.Log("[NIGHT] environment reflections off on " + reflectionsOff + " of "
                  + everyMaterial.Length + " materials, night " + on);
        // This loop used to paint the night background a dark navy - 0.03, 0.04, 0.09 in linear,
        // which is the (48, 62, 90) measured on the two thin blue lines down every road. They are not
        // reflections and not a material: they are the camera background showing through a one-pixel
        // crack where the rail meets the ballast. That is why nothing done to the materials, the sun,
        // the fog or the reflections moved them, and why switching our plain track off took them away
        // with it. Black instead, so a crack reads as the shadow it is.
        foreach (var camera in FindObjectsOfType<Camera>())
        {
            camera.clearFlags = on ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
            if (on) camera.backgroundColor = new Color(0.004f, 0.004f, 0.005f);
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
                material.SetColor("_EmissionColor", on ? tint * 0.95f : Color.black);
            }
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", on ? tint : new Color(0.55f, 0.56f, 0.54f));
        }

        // Railheads after dark: a rough metal, so the blue night sun cannot paint two bright blue
        // lines down every road. The headlight still finds them, because it is 5200 and they are
        // 2 m from it.
        foreach (var material in railSteel)
        {
            if (material == null) continue;
            float smooth, metal;
            // Found by probe: the two thin blue lines along every road were the rail steel itself.
            // Flattening that one submesh to matte took the blue pixels from 2,215 to zero in the same
            // frame, while the other four submeshes of the track changed nothing. At 0.18 smoothness
            // and 0.40 metallic the rail heads still mirrored the night sky at a grazing angle, and a
            // polished steel rail seen from a train is exactly that: a mirror along its whole length.
            // Matte at night instead, and the bright rail head is put back by the headlight, not by
            // the sky.
            if (material.HasProperty("_Smoothness") && railSmoothness.TryGetValue(material, out smooth))
                material.SetFloat("_Smoothness", on ? 0.06f : smooth);
            if (material.HasProperty("_Metallic") && railMetallic.TryGetValue(material, out metal))
                material.SetFloat("_Metallic", on ? 0.04f : metal);
        }
        // And again on the renderers themselves. Setting the shared material was not enough: the
        // track chunks hold their own material instances, so the rail heads went on mirroring the sky
        // and the blue lines survived a change that looked like it had been made. Counted in the log
        // so the next frame can say whether it reached them.
        int railsTouched = 0;
        foreach (var renderer in FindObjectsOfType<Renderer>())
        {
            if (renderer == null) continue;
            // Only the track chunks: touching every renderer's materials would instance the whole
            // scene's materials on every call.
            bool candidate = false;
            foreach (var shared in renderer.sharedMaterials)
            {
                if (shared == null || shared.name == null) continue;
                if (shared.name.ToLowerInvariant().Contains("rail steel")) { candidate = true; break; }
            }
            if (!candidate) continue;
            var mats = renderer.materials;
            bool touched = false;
            foreach (var material in mats)
            {
                if (material == null || material.name == null) continue;
                if (!material.name.ToLowerInvariant().Contains("rail steel")) continue;
                if (material.HasProperty("_Smoothness"))
                {
                    if (on && !railSmoothness.ContainsKey(material)) railSmoothness[material] = material.GetFloat("_Smoothness");
                    float saved;
                    material.SetFloat("_Smoothness", on ? 0.06f : (railSmoothness.TryGetValue(material, out saved) ? saved : 0.92f));
                }
                if (material.HasProperty("_Metallic"))
                {
                    if (on && !railMetallic.ContainsKey(material)) railMetallic[material] = material.GetFloat("_Metallic");
                    float saved;
                    material.SetFloat("_Metallic", on ? 0.04f : (railMetallic.TryGetValue(material, out saved) ? saved : 0.9f));
                }
                touched = true;
            }
            if (touched) railsTouched++;
        }
        Debug.Log("[NIGHT] rail steel matte on " + railsTouched + " renderers, night " + on);

        // Wet platform at night: the deck catches the tube light instead of sitting flat.
        foreach (var material in wetDeck)
        {
            if (material == null || !material.HasProperty("_Smoothness")) continue;
            float dry;
            if (drySmoothness.TryGetValue(material, out dry))
                material.SetFloat("_Smoothness", on ? Mathf.Max(dry, 0.62f) : dry);
        }

        foreach (var material in poleGlow)
        {
            if (material == null) continue;
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", on ? new Color(1f, 0.94f, 0.72f) : new Color(0.72f, 0.72f, 0.70f));
            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", on ? new Color(1f, 0.88f, 0.55f) * 1.6f : Color.black);
            }
        }

        Debug.Log("[NIGHT] " + (on ? "night" : "day") + ": sun intensity "
                  + (sun != null ? sun.intensity.ToString("F2") : "-") + ", ambient "
                  + RenderSettings.ambientLight.ToString("F2") + ", pole lights " + poleLights.Length
                  + ", headlight " + (headlightOn ? "on" : "off"));
    }
}
