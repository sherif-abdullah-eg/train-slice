using System;
using System.Collections.Generic;
using UnityEngine;

// The farm, Happy Farm style: a fixed camera over the land, plots you tap to plant, crops that grow
// on their own timers, a store, and money. There is no walking: the whole farm is one view and every
// action is a tap on the thing you want.
//
// Two lessons from the train game and the walkable build are kept here. The look is applied at
// runtime, because the pipeline stage that sets the sky runs before this and a dawn palette has to
// win over it. And the controls are drawn with IMGUI and read from the IMGUI event stream, not from
// Input.*: on his phone Input.mousePosition came back as garbage, while the HUD's own events
// answered his finger.
public class FarmGame : MonoBehaviour
{
    public static FarmGame Instance;

    public Camera cam;
    public FarmPlot[] plots;

    // The economy of the first build: one seed, one crop, one price. Enough for the loop to be real.
    public int money = 500;
    public int wheat;
    public int capacity = 100;
    public int seedCost = 10;
    public int sellPrice = 12;
    public int yieldPerHarvest = 5;
    public int growSeconds = 90;

    // The fixed camera. He never moves it himself beyond dragging and zooming, so these are the
    // numbers that decide what the game looks like.
    // Looking north up the field, so the house, the palms and the village stand behind the plots
    // instead of behind the camera. At yaw 18 the camera faced south and the frame was a wall of
    // wheat with the farm behind it.
    public Vector3 focus = new Vector3(14f, 0f, -26f);
    public float pitch = 38f;
    public float yaw = 198f;
    public float distance = 34f;
    public float minDistance = 10f;
    public float maxDistance = 58f;

    const float VirtualWidth = 1600f;
    const float VirtualHeight = 900f;

    float logTimer;
    int frames;
    float worstMs;

    bool dragging;
    bool tapPending;
    Vector2 dragFrom;

    void Awake()
    {
        Instance = this;
        Dawn();
    }

    void Start()
    {
        if (plots == null || plots.Length == 0) plots = FindObjectsOfType<FarmPlot>();
        foreach (var p in plots)
        {
            if (p == null) continue;
            p.growSeconds = growSeconds;
            p.yieldPerHarvest = yieldPerHarvest;
        }
        Load();
        long now = NowTicks();
        foreach (var p in plots) if (p != null) p.Refresh(now);
        ApplyCamera();
        Debug.Log("[FARM] plots " + plots.Length + ", money " + money + ", store " + wheat + "/" + capacity
                  + ", grow " + growSeconds + "s");
    }

    public static long NowTicks() { return DateTime.UtcNow.Ticks; }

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
        RenderSettings.ambientIntensity = 1.05f;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = new Color(0.84f, 0.78f, 0.68f);
        RenderSettings.fogDensity = 0.0012f;

        // The scene carries a real HDRI sky; only generate one if it is missing.
        var sky = RenderSettings.skybox == null ? Shader.Find("Skybox/Procedural") : null;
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

    // ---- the camera ---------------------------------------------------------------------------

    void ApplyCamera()
    {
        if (cam == null) return;
        var rotation = Quaternion.Euler(pitch, yaw, 0f);
        cam.transform.position = focus + rotation * Vector3.back * distance;
        cam.transform.LookAt(focus + Vector3.up * 0.8f);
    }

    void Pan(Vector2 screenDelta)
    {
        if (cam == null) return;
        var right = cam.transform.right; right.y = 0f; right.Normalize();
        var forward = cam.transform.forward; forward.y = 0f; forward.Normalize();
        float scale = distance * 0.0019f;
        focus -= (right * screenDelta.x + forward * screenDelta.y) * scale;
        focus.x = Mathf.Clamp(focus.x, -34f, 46f);
        focus.z = Mathf.Clamp(focus.z, -70f, 30f);
        ApplyCamera();
    }

    // ---- the loop -----------------------------------------------------------------------------

    FarmPlot PlotAt(Vector2 screenFromTop)
    {
        if (cam == null) return null;
        var ray = cam.ScreenPointToRay(new Vector2(screenFromTop.x, Screen.height - screenFromTop.y));
        // The plots sit on one flat plane, so the tap is solved against that plane directly rather
        // than through a collider: no physics, nothing to keep in sync with the meshes.
        if (Mathf.Abs(ray.direction.y) < 0.0001f) return null;
        float t = (0.24f - ray.origin.y) / ray.direction.y;
        if (t <= 0f) return null;
        var hit = ray.origin + ray.direction * t;
        FarmPlot best = null;
        float bestDistance = 2.4f;
        foreach (var p in plots)
        {
            if (p == null) continue;
            float dd = Vector2.Distance(new Vector2(p.transform.position.x, p.transform.position.z),
                                        new Vector2(hit.x, hit.z));
            if (dd < bestDistance) { bestDistance = dd; best = p; }
        }
        return best;
    }

    public bool Tap(FarmPlot plot)
    {
        if (plot == null) return false;
        long now = NowTicks();
        if (plot.state == FarmPlot.Empty)
        {
            if (money < seedCost) { Debug.Log("[FARM] tap plot " + plot.index + ": no money for a seed"); return false; }
            money -= seedCost;
            plot.Plant(now, 0);
            plot.Refresh(now);
            Debug.Log("[FARM] planted plot " + plot.index + ", money " + money + ", ready in " + plot.SecondsLeft(now) + "s");
            Save();
            return true;
        }
        if (plot.state == FarmPlot.Ready)
        {
            int grown = plot.Harvest();
            int room = Mathf.Max(0, capacity - wheat);
            int stored = Mathf.Min(grown, room);
            wheat += stored;
            plot.Refresh(now);
            Debug.Log("[FARM] harvested plot " + plot.index + " for " + stored + ", store " + wheat + "/" + capacity
                      + (stored < grown ? " (store full)" : ""));
            Save();
            return true;
        }
        Debug.Log("[FARM] plot " + plot.index + " still growing: " + plot.SecondsLeft(now) + "s left");
        return false;
    }

    public int Sell()
    {
        if (wheat <= 0) return 0;
        int earned = wheat * sellPrice;
        money += earned;
        Debug.Log("[FARM] sold " + wheat + " for " + earned + ", money " + money);
        wheat = 0;
        Save();
        return earned;
    }

    // ---- saving -------------------------------------------------------------------------------

    [Serializable]
    class SaveData
    {
        public int money;
        public int wheat;
        public int[] state;
        public long[] planted;
    }

    const string SaveKey = "farm.save.v1";

    void Save()
    {
        if (plots == null) return;
        var data = new SaveData
        {
            money = money,
            wheat = wheat,
            state = new int[plots.Length],
            planted = new long[plots.Length],
        };
        for (int i = 0; i < plots.Length; i++)
        {
            if (plots[i] == null) continue;
            data.state[i] = plots[i].state;
            data.planted[i] = plots[i].PlantedTicks;
        }
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    void Load()
    {
        if (!PlayerPrefs.HasKey(SaveKey)) return;
        var text = PlayerPrefs.GetString(SaveKey);
        if (string.IsNullOrEmpty(text)) return;
        SaveData data = null;
        try { data = JsonUtility.FromJson<SaveData>(text); }
        catch (Exception e) { Debug.LogWarning("[FARM] save could not be read: " + e.Message); return; }
        if (data == null) return;
        money = data.money;
        wheat = data.wheat;
        if (data.state == null || data.planted == null) return;
        for (int i = 0; i < plots.Length && i < data.state.Length && i < data.planted.Length; i++)
            if (plots[i] != null) plots[i].LoadState(data.state[i], data.planted[i]);
        Debug.Log("[FARM] save loaded: money " + money + ", store " + wheat);
    }

    void OnApplicationPause(bool paused) { if (paused) Save(); }
    void OnApplicationQuit() { Save(); }

    // ---- the capture --------------------------------------------------------------------------
    // The build machine has no finger, so the frames are driven from here: a known starting state, a
    // plot planted a known number of seconds ago, and the same actions a tap would take.

    public void CaptureReset()
    {
        money = 500;
        wheat = 0;
        long now = NowTicks();
        foreach (var p in plots)
        {
            if (p == null) continue;
            p.state = FarmPlot.Empty;
            p.Refresh(now);
        }
        Save();
    }

    public void CapturePlant(int index, int secondsAgo)
    {
        if (plots == null || index < 0 || index >= plots.Length || plots[index] == null) return;
        money -= seedCost;
        plots[index].Plant(NowTicks(), secondsAgo);
    }

    public int CaptureHarvestReady()
    {
        int taken = 0;
        long now = NowTicks();
        foreach (var p in plots)
        {
            if (p == null || p.state != FarmPlot.Ready) continue;
            int grown = p.Harvest();
            int stored = Mathf.Min(grown, Mathf.Max(0, capacity - wheat));
            wheat += stored;
            taken += stored;
            p.Refresh(now);
        }
        Debug.Log("[FARM] capture harvested " + taken + ", store " + wheat + "/" + capacity);
        return taken;
    }

    public void CaptureView(Vector3 newFocus, float newPitch, float newYaw, float newDistance)
    {
        focus = newFocus;
        pitch = newPitch;
        yaw = newYaw;
        distance = newDistance;
        ApplyCamera();
    }

    // ---- what he sees and touches -------------------------------------------------------------

    void Update()
    {
        long now = NowTicks();
        foreach (var p in plots) if (p != null) p.Refresh(now);
        ApplyCamera();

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

    void OnGUI()
    {
        var e = Event.current;
        if (e == null) return;
        float s = Screen.height / VirtualHeight;
        float ox = (Screen.width - VirtualWidth * s) * 0.5f;

        var sellRect = new Rect(ox + 1230f * s, 760f * s, 320f * s, 110f * s);
        var zoomIn = new Rect(ox + 1452f * s, 40f * s, 96f * s, 96f * s);
        var zoomOut = new Rect(ox + 1452f * s, 150f * s, 96f * s, 96f * s);
        bool overHud = sellRect.Contains(e.mousePosition) || zoomIn.Contains(e.mousePosition) || zoomOut.Contains(e.mousePosition);

        // Dragging pans the farm; a press that does not drag is a tap on whatever is under it.
        if (e.type == EventType.MouseDown && !overHud)
        {
            dragging = true;
            tapPending = true;
            dragFrom = e.mousePosition;
        }
        else if (e.type == EventType.MouseDrag && dragging && !overHud)
        {
            if ((e.mousePosition - dragFrom).sqrMagnitude > 36f) tapPending = false;
            Pan(e.delta);
            e.Use();
        }
        else if (e.type == EventType.MouseUp && dragging)
        {
            if (tapPending && !overHud) Tap(PlotAt(e.mousePosition));
            dragging = false;
            tapPending = false;
        }
        else if (e.type == EventType.ScrollWheel && !overHud)
        {
            distance = Mathf.Clamp(distance + e.delta.y * 1.8f, minDistance, maxDistance);
            ApplyCamera();
            e.Use();
        }

        DrawHud(s, ox, sellRect, zoomIn, zoomOut);
        DrawPlotTimers(s);
    }

    void DrawHud(float s, float ox, Rect sellRect, Rect zoomIn, Rect zoomOut)
    {
        var style = new GUIStyle(GUI.skin.label);
        style.fontSize = Mathf.RoundToInt(34f * s);
        style.normal.textColor = new Color(1f, 0.97f, 0.90f);
        style.alignment = TextAnchor.MiddleLeft;

        // Money, top left. Digits and Latin words only: Unity's built-in text cannot shape Arabic,
        // so an Arabic label here comes out as disconnected letters.
        Label(new Rect(ox + 44f * s, 34f * s, 420f * s, 56f * s), "EGP " + money, style, s);
        // The store, top right, with what is in it and how much it holds.
        var right = new GUIStyle(style);
        right.alignment = TextAnchor.MiddleRight;
        Label(new Rect(ox + 1050f * s, 34f * s, 500f * s, 56f * s), "STORE " + wheat + " / " + capacity, right, s);

        if (Button(sellRect, "SELL  " + wheat + " x " + sellPrice, s)) Sell();
        if (Button(zoomIn, "+", s)) { distance = Mathf.Clamp(distance - 4f, minDistance, maxDistance); ApplyCamera(); }
        if (Button(zoomOut, "-", s)) { distance = Mathf.Clamp(distance + 4f, minDistance, maxDistance); ApplyCamera(); }
    }

    void DrawPlotTimers(float s)
    {
        if (cam == null || plots == null) return;
        var style = new GUIStyle(GUI.skin.label);
        style.fontSize = Mathf.RoundToInt(30f * s);
        style.alignment = TextAnchor.MiddleCenter;
        foreach (var p in plots)
        {
            if (p == null || p.state == FarmPlot.Empty) continue;
            var world = p.transform.position + Vector3.up * 1.7f;
            var sp = cam.WorldToScreenPoint(world);
            if (sp.z <= 0f) continue;
            var rect = new Rect(sp.x - 90f * s, Screen.height - sp.y - 30f * s, 180f * s, 60f * s);
            if (p.state == FarmPlot.Ready)
            {
                style.normal.textColor = new Color(1f, 0.92f, 0.35f);
                Label(rect, "READY", style, s);
            }
            else
            {
                style.normal.textColor = new Color(1f, 0.97f, 0.90f);
                Label(rect, p.SecondsLeft(NowTicks()) + "s", style, s);
            }
        }
    }

    void Label(Rect rect, string text, GUIStyle style, float s)
    {
        var shadow = new GUIStyle(style);
        shadow.normal.textColor = new Color(0f, 0f, 0f, 0.65f);
        GUI.Label(new Rect(rect.x + 2f * s, rect.y + 2f * s, rect.width, rect.height), text, shadow);
        GUI.Label(rect, text, style);
    }

    bool Button(Rect rect, string label, float s)
    {
        var e = Event.current;
        bool fired = e.type == EventType.MouseDown && rect.Contains(e.mousePosition);
        if (fired) e.Use();
        var previous = GUI.color;
        GUI.color = fired ? new Color(1f, 0.80f, 0.35f, 0.85f) : new Color(0.42f, 0.31f, 0.14f, 0.72f);
        var style = new GUIStyle(GUI.skin.box);
        style.fontSize = Mathf.RoundToInt(32f * s);
        style.normal.textColor = new Color(1f, 0.96f, 0.86f);
        GUI.Box(rect, label, style);
        GUI.color = previous;
        return fired;
    }
}
