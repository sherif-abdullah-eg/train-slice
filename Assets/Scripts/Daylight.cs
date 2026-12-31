using UnityEngine;
using UnityEngine.Rendering;

// The sun, the shade and the air, set once for the whole line.
//
// He asked for a realistic game and then named the look: the raw Egyptian one, hard sun, dust,
// faded asphalt. What made the scene read as a drawing was not the number of parts in it. It was
// that almost nothing in the scene cast a shadow (every big mesh had its shadow switched off for
// the phone's sake) and that the ambient light was a single flat value, so a wall in shade was the
// same brightness as a wall in sun and every surface came out evenly lit and weightless.
//
// So: one warm hard sun with cast shadows from the things whose shadow a passenger actually sees,
// a three-colour ambient that leaves the shaded side shaded, a dusty haze in the distance, and the
// sky feeding the reflections. The ground and the track keep their shadows off: they are hundreds
// of metres across and their shadow pass is the one a phone cannot pay for.
public static class Daylight
{
    // What casts. Matched on the object's name, lower case.
    static readonly string[] Casters =
    {
        "sidi gaber", "hadra", "platform", "canopy", "shed", "pole", "lamp head", "signal",
        "gantry", "egyptian diesel", "coach", "relay", "cabin", "house", "station", "bridge",
        "buffer stop", "village",
    };

    // What never casts, whatever else its name says.
    static readonly string[] Never =
    {
        "verge", "farmland", "hill", "embankment", "ground", "track", "rail", "ballast",
        "sky", "glass", "smoke", "exhaust", "lamp light",
    };

    public static void Apply(Transform root)
    {
        Light sun = null;
        foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (light.type != LightType.Directional) continue;
            sun = light;
            break;
        }
        if (sun != null)
        {
            // Warm and strong, high enough that shadows fall short and hard, which is how the sun
            // reads at midday in Egypt. The bias values are there because the station platforms are
            // large flat slabs and a default bias puts shadow acne stripes across them.
            sun.intensity = 1.35f;
            sun.color = new Color(1f, 0.945f, 0.835f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.86f;
            sun.shadowBias = 0.05f;
            sun.shadowNormalBias = 0.5f;
            sun.transform.rotation = Quaternion.Euler(52f, 140f, 0f);
        }

        // Sky above, warm bounce at eye level, dust below. A flat ambient was what flattened the
        // shaded faces; three colours cost nothing and give the shade somewhere to sit.
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.44f, 0.53f, 0.66f);
        RenderSettings.ambientEquatorColor = new Color(0.56f, 0.52f, 0.44f);
        RenderSettings.ambientGroundColor = new Color(0.34f, 0.30f, 0.25f);
        RenderSettings.ambientIntensity = 0.62f;

        // The sky is the reflection: metal and glass pick up its colour instead of a grey default.
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = 0.65f;

        // Dust in the air. Light, so the far end of the line still reads, warm, so it belongs to the
        // sun rather than to a grey fog bank.
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.74f, 0.72f, 0.66f);
        RenderSettings.fogDensity = 0.0016f;

        int casters = 0, received = 0;
        foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (renderer == null) continue;
            renderer.receiveShadows = true;
            received++;
            var name = renderer.gameObject.name.ToLowerInvariant();
            bool never = false;
            foreach (var token in Never)
                if (name.Contains(token)) { never = true; break; }
            if (never) continue;
            bool cast = false;
            foreach (var token in Casters)
                if (name.Contains(token)) { cast = true; break; }
            if (!cast) continue;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            casters++;
        }
        Debug.Log("[DAYLIGHT] sun " + (sun != null ? sun.intensity.ToString("F2") : "missing")
                  + ", ambient " + RenderSettings.ambientIntensity.ToString("F2")
                  + ", shadow casters " + casters + " of " + received + " renderers receiving");
    }
}
