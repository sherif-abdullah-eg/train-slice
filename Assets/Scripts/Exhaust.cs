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
        main.startSize = new ParticleSystem.MinMaxCurve(1.1f, 2.2f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.22f, 0.22f, 0.23f, 0.55f),
                                                           new Color(0.42f, 0.42f, 0.42f, 0.35f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 140;
        main.gravityModifier = -0.06f;   // it rises, slowly
        main.playOnAwake = true;

        var emission = system.emission;
        emission.enabled = true;
        emission.rateOverTime = 10f;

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
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                var material = new Material(shader) { name = "diesel exhaust" };
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
                if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
                renderer.sharedMaterial = material;
            }
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        system.Play();
        Debug.Log("[EXHAUST] diesel exhaust attached to the locomotive");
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
