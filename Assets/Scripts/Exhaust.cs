using UnityEngine;

// Diesel exhaust from the locomotive.
//
// He asked for smoke that moves with the train and trails behind it, thinning as it goes. The
// particles are simulated in world space, so once one is born it stays where it was and the
// locomotive pulls away from it: that is what makes the trail, and it costs nothing to do.
//
// Low count, no shadow casting, and the rate follows the throttle, because a train standing still
// with a full plume looks wrong in the same way a train with no exhaust looks dead.
public class Exhaust : MonoBehaviour
{
    public TrainDrive drive;

    ParticleSystem system;
    float lastRate = -1f;

    void Start()
    {
        if (drive == null) drive = FindObjectOfType<TrainDrive>();

        var go = new GameObject("exhaust");
        go.transform.SetParent(transform, false);
        // The stack sits high on the body and a little forward of centre on a diesel of this shape.
        go.transform.localPosition = new Vector3(0f, 3.3f, 0.8f);
        go.transform.localRotation = Quaternion.identity;

        system = go.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = system.main;
        main.duration = 1f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        // Smoke between the locomotive's own grime and the sky: a warm grey, never a flat mid grey,
        // and light enough that it thins into the air instead of reading as a solid shape.
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.50f, 0.50f, 0.52f, 0.42f),
                                                           new Color(0.62f, 0.62f, 0.64f, 0.28f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 140;
        main.gravityModifier = -0.06f;   // it rises, slowly
        main.playOnAwake = true;

        var emission = system.emission;
        emission.enabled = true;
        emission.rateOverTime = 14f;

        var shape = system.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 10f;
        shape.radius = 0.35f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        // Thins as it goes: full alpha at birth, nothing at the end, and it grows as it disperses.
        var colour = system.colorOverLifetime;
        colour.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.35f, 0.35f), new GradientAlphaKey(0f, 1f) });
        colour.color = new ParticleSystem.MinMaxGradient(gradient);

        var size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 2.4f));

        var renderer = system.GetComponent<ParticleSystemRenderer>();
        if (renderer != null)
        {
            // The saved material comes first: it is in Resources, so the build carries the shader and
            // the texture with it. The runtime assembly below is only the fallback for the editor.
            var saved = Resources.Load<Material>("DieselExhaust");
            if (saved != null)
            {
                renderer.sharedMaterial = saved;
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.sortMode = ParticleSystemSortMode.Distance;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                system.Play();
                Debug.Log("[EXHAUST] diesel exhaust attached with the saved material");
                return;
            }
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                var material = new Material(shader) { name = "diesel exhaust" };
                // The default particle material has no texture, so every puff was a hard opaque
                // square: a stack of flat grey quads over the locomotive, which is exactly the kind
                // of thing that reads as cartoon. A soft round puff with a transparent blend turns
                // the same particles into smoke.
                var puff = SoftPuff();
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", puff);
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", puff);
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
                if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
                // URP's particle shader is opaque until it is told otherwise.
                if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
                if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
                if (material.HasProperty("_SrcBlend"))
                    material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (material.HasProperty("_DstBlend"))
                    material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.DisableKeyword("_ALPHATEST_ON");
                material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                renderer.sharedMaterial = material;
            }
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortMode = ParticleSystemSortMode.Distance;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        system.Play();
        Debug.Log("[EXHAUST] diesel exhaust attached to the locomotive");
    }

    // One soft round puff, built here rather than loaded: white in the middle, gone at the rim,
    // with a little lumpiness so a plume of them never reads as a row of circles.
    static Texture2D SoftPuff()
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
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);                       // smooth shoulder, no hard rim
                float lump = Mathf.PerlinNoise(x * 0.085f + 3.1f, y * 0.085f + 7.7f);
                a = Mathf.Clamp01(a * (0.55f + 0.7f * lump));
                pixels[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(true);
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    void Update()
    {
        if (system == null || drive == null) return;
        // Idle keeps a light plume; pulling away thickens it. Two states are enough to read as
        // working and the change is what the eye notices, not the absolute rate.
        float load = Mathf.Clamp01(Mathf.Abs(drive.SpeedKmh) / 90f);
        float rate = Mathf.Lerp(7f, 34f, load);
        if (Mathf.Abs(rate - lastRate) < 0.5f) return;
        var emission = system.emission;
        emission.rateOverTime = rate;
        lastRate = rate;
    }
}
