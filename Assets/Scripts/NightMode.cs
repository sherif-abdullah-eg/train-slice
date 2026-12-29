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
                light.range = 380f;
                light.spotAngle = 38f;
                light.innerSpotAngle = 10f;
                light.intensity = 4600f;
                light.color = new Color(1f, 0.98f, 0.94f);
            }
            else
            {
                // The lower pair, wide apart at buffer beam height: warmer, dimmer, and spread wide,
                // which is how they look on the real locomotive.
                light.range = 150f;
                light.spotAngle = 78f;
                light.innerSpotAngle = 36f;
                light.intensity = 1300f;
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
        Debug.Log("[LIGHT] " + lights.Count + " headlights on the locomotive's own lamps: "
                  + (lampLocal.Count > 0 ? lampLocal[0].ToString("F2") : "-")
                  + " and three more, in the locomotive's own frame");
    }

    // The four emitters, on the locomotive's front face.
    //
    // He sent the photograph of the real thing, WABTEC 2675: two bright lamps high on the face,
    // close together either side of the centre line just under the windscreen, and two warmer ones
    // lower down and much wider apart, near the outer edges. All four are in the face; none are on
    // the roof. The model has no lamp meshes to find, so the face itself is found - the furthest
    // point forward on the locomotive - and the four emitters are placed on that plane at those
    // relative positions, taken from the face's own width and the body's own height.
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

        // Upper pair: close to the centre line, just under the windscreen. These read at distance,
        // so they get the long throw.
        result.Add(At(-0.24f * faceHalfWidth, 0.70f));
        result.Add(At(0.24f * faceHalfWidth, 0.70f));
        // Lower pair: wide apart near the outer edges, at buffer beam height. Warmer and wider.
        result.Add(At(-0.74f * faceHalfWidth, 0.42f));
        result.Add(At(0.74f * faceHalfWidth, 0.42f));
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
            light.transform.localRotation = Quaternion.Euler(i < 2 ? 4.5f : 8f, 0f, 0f);
        }
    }

    public void ToggleNight() { SetNight(!night); }
    public void ToggleHeadlight() { SetHeadlight(!headlightOn); }

    public void SetHeadlight(bool on)
    {
        headlightOn = on;
        foreach (var light in headlights) if (light != null) light.enabled = on;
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
