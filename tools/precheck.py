#!/usr/bin/env python3
"""A cheap static check for the two mistakes that cost this project whole builds:
a call to a method that does not exist (because an edit deleted or renamed it), and
unbalanced braces from a bad edit.

There is no C# compiler in this environment, so this is what stands in for one before a push.
It is deliberately simple: it collects every method name defined anywhere in Assets/**/*.cs,
plus the Unity and BCL names we call, and reports call sites whose name is in neither.
"""
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "Assets")

# Names we call that are not defined in our own sources.
ALLOWED = set("""
Vector2 Vector3 Vector4 Quaternion Color Color32 Rect RectInt Matrix4x4 Mathf Debug GameObject Transform
Material Mesh MeshFilter MeshRenderer Renderer SkinnedMeshRenderer Light Camera RenderTexture Texture2D
Texture3D Cubemap Shader Resources Object Component Behaviour MonoBehaviour ScriptableObject Time Input
Screen ScreenCapture GUI GUIStyle GUISkin GUIUtility Event EventType KeyCode TextAnchor Font AudioSource
AudioClip AudioListener Physics RaycastHit Collider Rigidbody CharacterController Animation Animator
PlayerPrefs QualitySettings RenderSettings GraphicsSettings Application SystemInfo File Directory Path
StreamReader StreamWriter FileStream MemoryStream BinaryReader BinaryWriter Encoding Convert String
StringBuilder List Dictionary HashSet Queue Stack Array Enum Type Activator Console Environment
Mathf Physics2D LayerMask LayerName NavMeshAgent ParticleSystem TrailRenderer LineRenderer
CameraClearFlags LightType LightShadows LightRenderMode FogMode ShadowQuality ShadowResolution
RenderTextureFormat TextureFormat FilterMode TextureWrapMode ColorSpace RenderingPath
MaterialGlobalIlluminationFlags AmbientMode DefaultReflectionMode ShadowCastingMode IndexFormat
FindObjectOfType FindObjectsOfType FindAnyObjectByType FindFirstObjectByType GetComponent GetComponents
GetComponentInChildren GetComponentsInChildren AddComponent Instantiate Destroy DestroyImmediate
SetParent SetActive SetTexture SetColor SetFloat SetInt SetVector SetMatrix GetTexture HasProperty
EnableKeyword DisableKeyword SetFloatArray SetVectorArray ToString ToArray ToList Add Remove Contains
Sort OrderBy Where Select First Last Count Length Clear Copy Insert IndexOf Normalize Clamp Clamp01
Lerp LerpUnclamped Slerp Min Max Abs Sqrt Pow Sin Cos Tan Atan2 Sign Round Floor Ceil Repeat PingPong
Exp Log SmoothStep MoveTowards InverseLerp Approximately PerlinNoise Distance Dot Cross Project
SetVertices SetNormals SetUVs SetTriangles SetColors RecalculateBounds RecalculateNormals RecalculateTangents
Clear UploadMeshData GetVertexCount SetIndices CombineMeshes Raycast OverlapSphere Linecast
CreatePrimitive CreateAsset SaveAssets LoadAssetAtPath AssetDatabase EditorUtility EditorApplication
EditorSceneManager EditorSettings Selection Undo RecordPrefabInstancePropertyModifications
NewScene OpenScene SaveScene MarkSceneDirty GetActiveScene SetActiveScene CloseScene
ExecuteMenuItem BuildPipeline BuildPlayer PlayerSettings TextureImporter AssetImporter
FindObjectsByType FindObjectsSortMode GetProperty GetField SetValue GetValue GetType
Invoke Repeating CancelInvoke StartCoroutine StopCoroutine StopAllCoroutines WaitForSeconds
WriteAllBytes WriteAllText ReadAllText ReadAllBytes Exists CreateDirectory Delete Move Copy
GetFiles GetDirectories Combine GetFileName GetExtension GetFileNameWithoutExtension
ImportAsset Refresh CreateFolder TryGetValue AddRange ForEach Find FindAll Exists TrueForAll
GetEnumerator MoveNext Dispose BeginFrameRendering endCameraRendering
Render BeginRender Submit CommandBuffer Blit SetRenderTarget
Bounds Phase Range Gradient TerrainData TerrainLayer TerrainCollider Terrain Vector2Int Vector3Int GradientAlphaKey GradientColorKey GUIContent SerializedObject MaterialPropertyBlock
InvalidOperationException ArgumentException NotSupportedException FileInfo DirectoryInfo EditorBuildSettingsScene
EditorBuildSettings AssetImporter TextureImporter ModelImporter AnimationClip Avatar Bone TransformAccessArray

""".split())

CALL = re.compile(r"(?<![\w.])([A-Z][A-Za-z0-9_]*)\s*\(")
# A definition needs its modifiers and a return type before the name, or the pattern also matches a
# plain call site and the check quietly passes everything.
DEF = re.compile(r"^\s*(?:\[[^\]]*\]\s*)*"
                 r"(?:(?:public|private|protected|internal|static|virtual|override|sealed|async|"
                 r"partial|extern|unsafe|new)\s+)+"
                 r"[\w<>\[\],\.\?]+\s+([A-Z][A-Za-z0-9_]*)\s*\(", re.M)

# Methods written without a modifier are still definitions, and must not be mistaken for call sites.
DEF2 = re.compile(r"^\s{2,}(?!return|new|if|for|foreach|while|switch|using|else|do|try|catch|finally|"
                  r"throw|yield|case|break|continue|goto|await)"
                  r"[\w<>\[\],\.\?]+\s+([A-Z][A-Za-z0-9_]*)\s*\(", re.M)


def strip_code(text):
    """Remove comments and string literals so they cannot produce fake names."""
    out = []
    i = 0
    n = len(text)
    while i < n:
        c = text[i]
        if c == '/' and i + 1 < n and text[i + 1] == '/':
            while i < n and text[i] != '\n':
                i += 1
        elif c == '/' and i + 1 < n and text[i + 1] == '*':
            i += 2
            while i + 1 < n and not (text[i] == '*' and text[i + 1] == '/'):
                i += 1
            i += 2
        elif c == '"':
            if text.startswith('"""', i):
                i += 3
                while i + 2 < n and not text.startswith('"""', i):
                    i += 1
                i += 3
            else:
                i += 1
                while i < n:
                    if text[i] == '\\':
                        i += 2
                        continue
                    if text[i] == '"':
                        i += 1
                        break
                    i += 1
        elif c == "'":
            i += 1
            while i < n:
                if text[i] == '\\':
                    i += 2
                    continue
                if text[i] == "'":
                    i += 1
                    break
                i += 1
        else:
            out.append(c)
            i += 1
    return ''.join(out)


def main():
    files = []
    for base, _dirs, names in os.walk(ASSETS):
        for name in names:
            if name.endswith('.cs'):
                files.append(os.path.join(base, name))
    if not files:
        print("precheck: no C# files found")
        return 1

    cleaned = {}
    defined = set(ALLOWED)
    # Generic type arguments are written with a space after the comma; closing that up lets the
    # definition pattern see "Dictionary<string,object>" as one token.
    def tidy(text):
        return re.sub(r",\s+", ",", text)
    for path in files:
        with open(path, encoding='utf-8', errors='replace') as handle:
            code = tidy(strip_code(handle.read()))
        cleaned[path] = code
        for match in DEF.finditer(code):
            defined.add(match.group(1))
        for match in DEF2.finditer(code):
            defined.add(match.group(1))
        # constructors, classes, structs, enums count as names too
        for match in re.finditer(r"\b(?:class|struct|enum|interface)\s+([A-Za-z0-9_]+)", code):
            defined.add(match.group(1))

    problems = 0
    for path in sorted(cleaned):
        code = cleaned[path]
        if code.count('{') != code.count('}'):
            print("BRACES %s: %d open, %d close" % (os.path.relpath(path, ROOT),
                                                    code.count('{'), code.count('}')))
            problems += 1
        if code.count('(') != code.count(')'):
            print("PARENS %s: %d open, %d close" % (os.path.relpath(path, ROOT),
                                                    code.count('('), code.count(')')))
            problems += 1
        for match in CALL.finditer(code):
            name = match.group(1)
            if name in defined:
                continue
            line = code.count('\n', 0, match.start()) + 1
            print("UNKNOWN %s:%d: %s(" % (os.path.relpath(path, ROOT), line, name))
            problems += 1

    print("precheck: %d file(s), %d problem(s)" % (len(files), problems))
    return 1 if problems else 0


if __name__ == '__main__':
    sys.exit(main())
