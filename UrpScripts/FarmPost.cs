using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The farm's own post stack.
//
// The station's profile is not reusable here: it carries a post exposure of +1.5 and a vignette,
// which is right for the inside of a trainshed and wrong for an open field at dawn. Applying it to
// the farm turned every light surface white. This one keeps the part that matters for a sky with a
// sun in it - ACES tone mapping, so a bright surface rolls off instead of clipping - and leaves the
// exposure alone.
public static class FarmPost
{
    public const string Path = "Assets/Settings/FarmPost.asset";

    public static string Create()
    {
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

        if (AssetDatabase.LoadAssetAtPath<Object>(Path) != null) AssetDatabase.DeleteAsset(Path);
        AssetDatabase.CreateAsset(profile, Path);
        AssetDatabase.SaveAssets();
        Debug.Log("[FARMPOST] wrote " + Path + " (ACES, bloom 0.12, no exposure override)");
        return Path;
    }
}
