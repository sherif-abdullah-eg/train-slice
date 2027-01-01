using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The farm's own post stack, built at runtime.
//
// It lives here, in the same assembly as the station's LookSetup, because that assembly is the one
// that can see the post-processing types: the editor scripts cannot, which is why a version of this
// that lived in Assets/Editor did not compile.
//
// The station's profile is not reusable for the farm: it carries a post exposure of +1.5 and a
// vignette, which suits the inside of a trainshed and washes out an open field at dawn. This one
// keeps the part that matters when there is a sun in the frame - ACES tone mapping, so a bright
// surface rolls off instead of clipping - and leaves the exposure to the light.
public static class FarmPost
{
    public static void Ensure()
    {
        if (Object.FindObjectOfType<Volume>() != null) return;

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.name = "FarmPost";

        var tonemapping = profile.Add<Tonemapping>(true);
        tonemapping.mode.Override(TonemappingMode.ACES);

        var bloom = profile.Add<Bloom>(true);
        bloom.intensity.Override(0.12f);
        bloom.threshold.Override(1.05f);
        bloom.scatter.Override(0.60f);

        var grading = profile.Add<ColorAdjustments>(true);
        grading.contrast.Override(6f);
        grading.saturation.Override(5f);

        var go = new GameObject("farm post");
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        volume.profile = profile;
        Debug.Log("[FARMPOST] ACES tone mapping on, bloom 0.12, no exposure override");
    }
}
