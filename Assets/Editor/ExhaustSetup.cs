using System.IO;
using UnityEditor;
using UnityEngine;

// The locomotive's exhaust material, saved as an asset so the player has it.
//
// He said the smoke was "cartoon, there is no smoke at all". The particles were there and the code
// built a soft round puff for them at runtime, but the shader was found with Shader.Find in a build:
// URP's particle shader is not referenced by anything in the scene, so the build stripped it, the
// lookup returned null, and every puff fell back to the default particle material, which has no
// texture. A stack of hard grey squares is exactly what that looks like.
//
// A material in Resources is always carried into the build, together with the shader and the texture
// it references, so this writes both and the runtime loads the material instead of assembling it.
public static class ExhaustSetup
{
    const string TexturePath = "Assets/Textures/exhaust_puff.png";
    const string MaterialPath = "Assets/Resources/DieselExhaust.mat";

    public static void Apply()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Textures"))
            AssetDatabase.CreateFolder("Assets", "Textures");

        var puff = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        if (puff == null)
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f;
                    float dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    float lump = Mathf.PerlinNoise(x * 0.085f + 3.1f, y * 0.085f + 7.7f);
                    a = Mathf.Clamp01(a * (0.55f + 0.7f * lump));
                    pixels[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(TexturePath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(TexturePath);
            puff = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            Debug.Log("[EXHAUST] wrote the soft puff texture to " + TexturePath);
        }

        // Sprites/Default is alpha blended by construction: no surface type to set, no keyword to
        // enable, nothing that can come out opaque in a player. The URP particle shader is the one
        // that rendered as hard squares, because its blend state is set by the inspector, not by
        // the properties a script writes.
        var shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) { Debug.LogWarning("[EXHAUST] no particle shader found"); return; }

        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            material = new Material(shader) { name = "DieselExhaust" };
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        else
        {
            material.shader = shader;
        }
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", puff);
        if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", puff);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
        if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
        if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
        if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.DisableKeyword("_ALPHATEST_ON");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        Debug.Log("[EXHAUST] exhaust material at " + MaterialPath + " with shader " + shader.name);
    }
}
