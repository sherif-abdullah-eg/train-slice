using System.Collections.Generic;
using UnityEngine;

// The Egyptian farm: the player on his own two feet, the dawn light, and one field he can cut by hand.
//
// Two things are learned from the train game and kept here. The look is applied at runtime, because
// the pipeline stage that sets the sky runs before this and a dawn palette has to win over it. And
// the controls are drawn with IMGUI and read from the IMGUI event stream, not from Input.*: on his
// phone Input.mousePosition came back as garbage, while the HUD's own events answered his finger.
public class FarmGame : MonoBehaviour
{
    public static FarmGame Instance;

    public Transform eye;                 // the camera, at eye height
    public float eyeHeight = 1.66f;
    public float walkSpeed = 3.1f;
    public int wheatCount;
    public int wheatSheaves = 24;         // how many cuts this field gives

    const float VirtualWidth = 1600f;
    const float VirtualHeight = 900f;

    float yaw = 180f;
    float pitch = -3f;
    Vector3 feet;

    bool goForward, goBack, goLeft, goRight;

    List<WheatTile> tiles = new List<WheatTile>();
    float logTimer;
    int frames;
    float worstMs;

    void Awake()
    {
        Instance = this;
        feet = transform.position;
        Apply();
    }

    void Start()
    {
        Dawn();
        tiles.Clear();
        foreach (var t in FindObjectsOfType<WheatTile>()) tiles.Add(t);
        Debug.Log("[FARM] wheat tiles " + tiles.Count + ", sheaves " + wheatSheaves
                  + ", player at " + feet.ToString("F1"));
    }

    // Dawn: the sun low in the east, so every palm and every bund throws a long shadow across the
    // road, warm air near the ground, and the sky still cool above it.
    void Dawn()
    {
        foreach (var light in FindObjectsOfType<Light>())
        {
            if (light.type != LightType.Directional) continue;
            // Twenty-four degrees, not nine. Nine is what dawn looks like in a photograph and it is
            // unplayable: the ground takes a sixth of the light, and the first build came back almost
            // black with only the sky lit. At twenty-four the sun still runs long shadows across the
            // field and the road, and everything in the frame can be seen.
            light.transform.rotation = Quaternion.Euler(24f, 258f, 0f);
            light.color = new Color(1f, 0.80f, 0.58f);
            light.intensity = 2.15f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.92f;
            light.shadowBias = 0.06f;
            light.shadowNormalBias = 0.6f;
            break;
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.46f, 0.55f, 0.70f);
        RenderSettings.ambientEquatorColor = new Color(0.64f, 0.53f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.34f, 0.29f, 0.24f);
        RenderSettings.ambientIntensity = 0.85f;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = new Color(0.84f, 0.78f, 0.68f);
        RenderSettings.fogDensity = 0.0012f;

        var sky = Shader.Find("Skybox/Procedural");
        if (sky != null)
        {
            var material = new Material(sky) { name = "farm dawn sky" };
            material.SetFloat("_SunSize", 0.030f);
            material.SetFloat("_SunSizeConvergence", 3f);
            material.SetFloat("_AtmosphereThickness", 1.05f);
            material.SetColor("_SkyTint", new Color(0.60f, 0.62f, 0.72f));
            material.SetColor("_GroundColor", new Color(0.40f, 0.33f, 0.26f));
            material.SetFloat("_Exposure", 1.05f);
            RenderSettings.skybox = material;
        }
        RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = 0.55f;
    }

    // The capture can put the camera anywhere it likes, for a frame the player cannot walk to.
    public bool freeCam;

    public void FreeCam(Vector3 position, Vector3 target, float fov)
    {
        freeCam = true;
        if (eye == null) return;
        eye.position = position;
        var look = target - position;
        if (look.sqrMagnitude > 0.0001f) eye.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
        var cam = eye.GetComponent<Camera>();
        if (cam != null) cam.fieldOfView = fov;
    }

    void Apply()
    {
        transform.position = new Vector3(feet.x, 0f, feet.z);
        if (freeCam) return;
        if (eye == null) return;
        eye.position = new Vector3(feet.x, eyeHeight, feet.z);
        eye.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    // Used by the capture: place the player exactly, without touching the controls.
    public void Teleport(Vector3 position, float yawDegrees, float pitchDegrees)
    {
        feet = new Vector3(position.x, 0f, position.z);
        yaw = yawDegrees;
        pitch = pitchDegrees;
        Apply();
    }

    public Vector3 Feet { get { return feet; } }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        var rot = Quaternion.Euler(0f, yaw, 0f);
        Vector3 move = Vector3.zero;
        if (goForward) move += rot * Vector3.forward;
        if (goBack) move += rot * Vector3.back;
        if (goLeft) move += rot * Vector3.left;
        if (goRight) move += rot * Vector3.right;
        if (move.sqrMagnitude > 0.0001f)
        {
            move.Normalize();
            feet += move * walkSpeed * dt;
        }
        Apply();

        frames++;
        worstMs = Mathf.Max(worstMs, Time.unscaledDeltaTime * 1000f);
        logTimer += Time.unscaledDeltaTime;
        if (logTimer >= 5f)
        {
            Debug.Log("[FARM] fps " + (frames / logTimer).ToString("F1") + ", worst frame " + worstMs.ToString("F0") + " ms");
            frames = 0;
            logTimer = 0f;
            worstMs = 0f;
        }
    }

    // ---- harvest -----------------------------------------------------------------------------

    public bool HarvestNearest()
    {
        WheatTile best = null;
        float bestDist = 6.0f;
        foreach (var t in tiles)
        {
            if (t == null || t.cut) continue;
            float d = Vector3.Distance(new Vector3(feet.x, 0f, feet.z), t.NearestPointTo(feet));
            if (d < bestDist) { bestDist = d; best = t; }
        }
        if (best == null) return false;
        best.Cut();
        wheatCount++;
        Debug.Log("[FARM] cut " + best.name + " at " + bestDist.ToString("F1") + " m, wheat " + wheatCount);
        return true;
    }

    // ---- the controls he actually touches -----------------------------------------------------

    void OnGUI()
    {
        var e = Event.current;
        if (e == null) return;
        float s = Screen.height / VirtualHeight;
        float ox = (Screen.width - VirtualWidth * s) * 0.5f;

        // Walking: four keys bottom left, held rather than tapped.
        goForward = Held(new Rect(ox + 190f * s, 640f * s, 120f * s, 120f * s), goForward, "^");
        goBack = Held(new Rect(ox + 190f * s, 780f * s, 120f * s, 120f * s), goBack, "v");
        goLeft = Held(new Rect(ox + 50f * s, 710f * s, 120f * s, 120f * s), goLeft, "<");
        goRight = Held(new Rect(ox + 330f * s, 710f * s, 120f * s, 120f * s), goRight, ">");

        // Harvest: one press, once.
        if (Tapped(new Rect(ox + 1310f * s, 690f * s, 240f * s, 150f * s), "HARVEST"))
            HarvestNearest();

        // Keyboard, for the desktop: the event stream carries keys too, so no Input.* anywhere.
        if (e.type == EventType.KeyDown || e.type == EventType.KeyUp)
        {
            bool down = e.type == EventType.KeyDown;
            if (e.keyCode == KeyCode.W || e.keyCode == KeyCode.UpArrow) goForward = down;
            if (e.keyCode == KeyCode.S || e.keyCode == KeyCode.DownArrow) goBack = down;
            if (e.keyCode == KeyCode.A || e.keyCode == KeyCode.LeftArrow) goLeft = down;
            if (e.keyCode == KeyCode.D || e.keyCode == KeyCode.RightArrow) goRight = down;
            if (down && (e.keyCode == KeyCode.Space || e.keyCode == KeyCode.Return)) HarvestNearest();
        }

        // The count. Digits only: Unity's built-in text cannot shape Arabic, so an Arabic label here
        // would come out as disconnected letters.
        var style = new GUIStyle(GUI.skin.label);
        style.fontSize = Mathf.RoundToInt(34f * s);
        style.normal.textColor = new Color(1f, 0.97f, 0.90f);
        style.alignment = TextAnchor.MiddleLeft;
        var box = new Rect(ox + 46f * s, 40f * s, 400f * s, 60f * s);
        var shadow = new Rect(box.x + 2f * s, box.y + 2f * s, box.width, box.height);
        var shadowStyle = new GUIStyle(style);
        shadowStyle.normal.textColor = new Color(0f, 0f, 0f, 0.55f);
        GUI.Label(shadow, wheatCount + " / " + wheatSheaves, shadowStyle);
        GUI.Label(box, wheatCount + " / " + wheatSheaves, style);
    }

    bool Held(Rect r, bool state, string label)
    {
        var e = Event.current;
        if (e.type == EventType.MouseDown && r.Contains(e.mousePosition)) { state = true; e.Use(); }
        else if (e.type == EventType.MouseUp) state = false;
        var previous = GUI.color;
        GUI.color = state ? new Color(1f, 0.85f, 0.45f, 0.55f) : new Color(1f, 1f, 1f, 0.22f);
        GUI.Box(r, label);
        GUI.color = previous;
        return state;
    }

    bool Tapped(Rect r, string label)
    {
        var e = Event.current;
        bool fired = e.type == EventType.MouseDown && r.Contains(e.mousePosition);
        if (fired) e.Use();
        var previous = GUI.color;
        GUI.color = fired ? new Color(1f, 0.80f, 0.35f, 0.75f) : new Color(0.55f, 0.42f, 0.18f, 0.45f);
        GUI.Box(r, label);
        GUI.color = previous;
        return fired;
    }
}

// One patch of standing wheat. Cutting it drops it to stubble and says so, which is what the player
// sees change when the count goes up.
public class WheatTile : MonoBehaviour
{
    public bool cut;
    public int sheavesLeft = 3;      // a patch gives three armfuls before it is stubble
    Renderer[] parts;

    // The closest point of this patch to the player, so "reach the field" means the edge of the crop
    // and not the middle of a thirteen metre tile.
    public Vector3 NearestPointTo(Vector3 p)
    {
        var r = GetComponentInChildren<Renderer>();
        if (r == null) return transform.position;
        var b = r.bounds;
        return new Vector3(Mathf.Clamp(p.x, b.min.x, b.max.x), 0f, Mathf.Clamp(p.z, b.min.z, b.max.z));
    }

    public void Cut()
    {
        if (cut) return;
        if (parts == null) parts = GetComponentsInChildren<Renderer>();
        sheavesLeft--;
        if (sheavesLeft > 0)
        {
            // Cut back but still standing: the crop goes down in stages, so a patch is worth walking to.
            float h = 0.22f + 0.22f * sheavesLeft;
            transform.localScale = new Vector3(1f, h, 1f);
            return;
        }
        cut = true;
        transform.localScale = new Vector3(1f, 0.13f, 1f);
        var straw = new Color(0.62f, 0.52f, 0.30f);
        foreach (var r in parts)
        {
            if (r == null) continue;
            foreach (var m in r.materials)
            {
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", straw);
                if (m.HasProperty("_Color")) m.SetColor("_Color", straw);
            }
        }
    }
}
