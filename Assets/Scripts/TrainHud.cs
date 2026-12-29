using UnityEngine;

// The controls he approved, drawn in the game and wired to the train.
//
// The layout is the one in the mockup: أمام and خلف at the top left, بوق and كاميرا as round
// buttons at the bottom left, and one vertical lever down the right edge with قوة at the top
// and فرملة at the bottom. Every label is a rendered sprite rather than text, because Unity's
// built-in text cannot shape Arabic and would show the letters disconnected and backwards.
//
// Drawn with IMGUI on purpose: it needs no UI package, no canvas and no prefabs, so the scene
// builder stays the only thing that has to know about it. Input is read in Update and the
// drawing happens in OnGUI, so a single touch cannot fire a button twice through the several
// GUI events a frame delivers.
public class TrainHud : MonoBehaviour
{
    public TrainDrive drive;
    public TrainCameras cameras;

    const float VirtualWidth = 1600f;
    const float VirtualHeight = 900f;

    Texture2D forwardTex, reverseTex, hornTex, cameraTex, leverTex, knobTex, nightTex, headTex;

    // Where each control sits in the mockup's 1600 x 900 space, measured off the approved frame.
    static readonly Rect ForwardRect = new Rect(48f, 40f, 148f, 72f);
    static readonly Rect ReverseRect = new Rect(48f, 126f, 148f, 72f);
    static readonly Rect HornRect = new Rect(88f, 700f, 128f, 128f);
    static readonly Rect CameraRect = new Rect(244f, 706f, 116f, 116f);
    static readonly Rect LeverRect = new Rect(1400f, 360f, 176f, 560f);
    // Zoom in and out: a pinch needs two fingers and the event stream only carries one, so the same
    // job is also on two buttons he can reach with the thumb that is already on the glass.
    static readonly Rect ZoomInRect = new Rect(386f, 700f, 96f, 96f);
    static readonly Rect ZoomOutRect = new Rect(386f, 584f, 96f, 96f);
    // Two more buttons beside the zoom pair: day and night, and the locomotive's headlight. They
    // are labelled in Latin letters because Unity's built-in text cannot shape Arabic; every Arabic
    // label in this game is a rendered sprite instead.
    static readonly Rect NightRect = new Rect(500f, 700f, 96f, 96f);
    static readonly Rect HeadRect = new Rect(500f, 584f, 96f, 96f);

    // Inside the lever sprite the slot runs from y 70 to y 478, and the knob is 76 px tall.
    const float SlotTop = 70f;
    const float SlotBottom = 478f;
    const float KnobHeight = 76f;

    float ms, cpuMs, gpuMs;

    bool draggingLever;
    bool hornHeld;
    bool lastHornHeld;

    // The diagnostic lines (speed, notch, camera state, frame rate, track counters) are for my own
    // captures only. He asked for them out of the build: on his phone they read as an unfinished
    // game. Everything they printed still goes to the log through Debug.Log, so a capture loses
    // nothing. Flip this to true only while diagnosing a fault.
    public static bool ShowDiagnostics = false;

    // True while a touch that began on a control is still down: the camera leaves it alone.
    public static bool PointerCaptured;
    bool startedOnControl;
    Vector2 lastPointer;
    bool orbiting;

    // Read once per frame in Update, drawn in OnGUI.
    Vector2 pointer;
    bool pressedThisFrame;
    bool holding;

    void Start()
    {
        if (drive == null) drive = FindObjectOfType<TrainDrive>();
        if (cameras == null) cameras = FindObjectOfType<TrainCameras>();
        forwardTex = Load("TrainUI/ui_forward");
        reverseTex = Load("TrainUI/ui_reverse");
        hornTex = Load("TrainUI/ui_horn");
        cameraTex = Load("TrainUI/ui_camera");
        leverTex = Load("TrainUI/ui_lever");
        knobTex = Load("TrainUI/ui_knob");
        nightTex = Load("TrainUI/ui_night");
        headTex = Load("TrainUI/ui_headlight");
        Debug.Log("[HUD] controls loaded: forward=" + (forwardTex != null) + " reverse=" + (reverseTex != null)
                  + " horn=" + (hornTex != null) + " camera=" + (cameraTex != null)
                  + " lever=" + (leverTex != null) + " knob=" + (knobTex != null)
                  + " night=" + (nightTex != null) + " headlight=" + (headTex != null));
    }

    static Texture2D Load(string path)
    {
        var texture = Resources.Load<Texture2D>(path);
        if (texture == null) Debug.LogError("[HUD] missing sprite Resources/" + path);
        return texture;
    }

    // Input comes from the IMGUI event stream, not from Input.*: the buttons in this HUD answer his
    // finger while Input.mousePosition comes back as garbage on his phone, which is the signature
    // of a project whose active input handling is not the legacy Input Manager. The event stream
    // is the one path proven to work there, so the lever, the horn and the camera read it now.
    void Update()
    {
        ReadPinch();
        ms = Mathf.Lerp(ms <= 0f ? 100f : ms, Time.unscaledDeltaTime * 1000f, 0.08f);
        FrameTimingManager.CaptureFrameTimings();
        var timings = new FrameTiming[1];
        if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
        {
            cpuMs = (float)timings[0].cpuFrameTime;
            gpuMs = (float)timings[0].gpuFrameTime;
        }
    }

    void OnGUI()
    {
        if (drive == null) return;
        if (MainMenu.Blocking) { PointerCaptured = false; return; }
        HandleEvents();
        try
        {
            DrawHud();
        }
        catch (System.Exception e)
        {
            if (!reportedFault) { Diag.Fault("hud", e); reportedFault = true; }
        }
    }

    bool reportedFault;

    bool orbitDrag;
    int pointerEvents, downs, dragsSeen;

    float Scale { get { return Screen.height / VirtualHeight; } }
    float OffsetX { get { return (Screen.width - VirtualWidth * Scale) * 0.5f; } }

    // The event stream measures from the top of the screen, which is also how the rects are drawn
    // here, so the y axis is not flipped. It was flipped when the pointer came from the Input
    // class, which measures from the bottom.
    Vector2 ToVirtual(Vector2 screen)
    {
        return new Vector2((screen.x - OffsetX) / Scale, screen.y / Scale);
    }

    Rect LeverSlot { get { return new Rect(LeverRect.x + 40f, LeverRect.y + SlotTop, 96f, SlotBottom - SlotTop); } }

    bool OnAControl(Vector2 p)
    {
        return HornRect.Contains(p) || ForwardRect.Contains(p) || ReverseRect.Contains(p)
               || CameraRect.Contains(p) || LeverSlot.Contains(p)
               || ZoomInRect.Contains(p) || ZoomOutRect.Contains(p)
               || NightRect.Contains(p) || HeadRect.Contains(p);
    }

    public enum PointerKind { Down, Drag, Up }

    // The whole control set is driven from here. IMGUI delivers a touch as a mouse event, which is
    // why his buttons have always worked while the Input class has not.
    void HandleEvents()
    {
        var e = Event.current;
        if (e == null) return;
        if (e.type == EventType.MouseDown) FeedPointer(PointerKind.Down, e.mousePosition, Vector2.zero);
        else if (e.type == EventType.MouseDrag) FeedPointer(PointerKind.Drag, e.mousePosition, new Vector2(e.delta.x, -e.delta.y));
        else if (e.type == EventType.MouseUp) FeedPointer(PointerKind.Up, e.mousePosition, Vector2.zero);
        else if (e.type == EventType.KeyDown) drive.KeyPressed(e.keyCode);
        else if (e.type == EventType.KeyUp) drive.KeyReleased(e.keyCode);
        else pointer = ToVirtual(e.mousePosition);

        // The desktop editor has no second finger, so the wheel does the same job.
        if (cameras != null && e.type == EventType.ScrollWheel)
            cameras.ZoomBy(1f + Mathf.Clamp(e.delta.y, -3f, 3f) * 0.12f);
    }

    // Pinch cannot come from the IMGUI event: an Event carries one pointer and has no touch list. It
    // is read from the Input class instead, guarded, because that is the class that returned garbage
    // on his phone. If it throws or reports nothing, the zoom buttons still work.
    float lastPinch;
    int pinches;

    void ReadPinch()
    {
        if (cameras == null) return;
        try
        {
            int count = Input.touchCount;
            if (count < 2) { lastPinch = 0f; return; }
            var first = Input.GetTouch(0);
            var second = Input.GetTouch(1);
            float spread = (first.position - second.position).magnitude;
            if (lastPinch > 1f && spread > 1f) { cameras.ZoomBy(lastPinch / spread); pinches++; }
            lastPinch = spread;
        }
        catch (System.Exception)
        {
            lastPinch = 0f;
        }
    }

    // One pointer event, from whichever stream delivered it. OnGUI passes what Event.current says;
    // the capture passes the same calls from a script, so a build can prove this path before it
    // ships. Counting only real pointer events is what makes the probe line mean something: with
    // no finger on the screen ev stays at 0, and every touch raises it.
    public void FeedPointer(PointerKind kind, Vector2 screenPosition, Vector2 delta)
    {
        var p = ToVirtual(screenPosition);
        pointer = p;
        pointerEvents++;

        if (kind == PointerKind.Down)
        {
            downs++;
            if (OnAControl(p))
            {
                if (HornRect.Contains(p)) { hornHeld = true; drive.SetHorn(true); }
                if (ForwardRect.Contains(p) && drive.reverser < 0) drive.CycleReverser();
                if (ReverseRect.Contains(p) && drive.reverser > 0) drive.CycleReverser();
                if (CameraRect.Contains(p) && cameras != null) cameras.Cycle();
                if (ZoomInRect.Contains(p) && cameras != null) cameras.ZoomBy(0.78f);
                if (ZoomOutRect.Contains(p) && cameras != null) cameras.ZoomBy(1.28f);
                if (NightRect.Contains(p) && NightMode.Instance != null) NightMode.Instance.ToggleNight();
                if (HeadRect.Contains(p) && NightMode.Instance != null) NightMode.Instance.ToggleHeadlight();
                if (LeverSlot.Contains(p)) draggingLever = true;
            }
            else if (cameras != null)
            {
                orbitDrag = true;
                cameras.BeginOrbit();
            }
        }
        else if (kind == PointerKind.Drag)
        {
            if (draggingLever)
            {
                float t = Mathf.InverseLerp(LeverRect.y + SlotBottom, LeverRect.y + SlotTop, p.y);
                drive.SetLever(t);
            }
            else if (orbitDrag && cameras != null)
            {
                cameras.OrbitBy(delta);
                dragsSeen++;
                orbiting = true;
            }
        }
        else
        {
            if (hornHeld) { drive.SetHorn(false); hornHeld = false; }
            draggingLever = false;
            orbitDrag = false;
            orbiting = false;
        }

        PointerCaptured = draggingLever || hornHeld;
    }

    void DrawHud()
    {
        float scale = Screen.height / VirtualHeight;
        float offsetX = (Screen.width - VirtualWidth * scale) * 0.5f;
        var previous = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(new Vector3(offsetX, 0f, 0f), Quaternion.identity, new Vector3(scale, scale, 1f));

        Draw(ForwardRect, forwardTex);
        Draw(ReverseRect, reverseTex);
        Draw(HornRect, hornTex);
        Draw(CameraRect, cameraTex);
        DrawZoom(ZoomInRect, "+");
        DrawZoom(ZoomOutRect, "-");
        // Both labels are rendered sprites: Unity's built-in text cannot shape Arabic, so «نهار / ليل»
        // and «كشاف» are pictures like every other Arabic label in this game.
        Draw(NightRect, nightTex);
        var previousColour = GUI.color;
        if (NightMode.Instance != null && NightMode.Instance.headlightOn)
            GUI.color = new Color(1f, 0.93f, 0.72f, 1f);
        Draw(HeadRect, headTex);
        GUI.color = previousColour;
        DrawLever();
        DrawSpeed();
        if (ShowDiagnostics) DrawDiagnostics();

        GUI.matrix = previous;
    }

    void DrawZoom(Rect rect, string label)
    {
        GUI.color = new Color(0f, 0f, 0f, 0.45f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 56,
            fontStyle = FontStyle.Bold,
        };
        style.normal.textColor = new Color(1f, 0.95f, 0.85f, 0.95f);
        GUI.Label(rect, label, style);
    }

    void DrawLever()
    {
        if (leverTex != null) GUI.DrawTexture(LeverRect, leverTex, ScaleMode.StretchToFill, true);
        float knobCentreY = Mathf.Lerp(LeverRect.y + SlotBottom, LeverRect.y + SlotTop, drive.lever);
        var knob = new Rect(LeverRect.x + 46f, knobCentreY - KnobHeight * 0.5f, 84f, KnobHeight);
        if (knobTex != null) GUI.DrawTexture(knob, knobTex, ScaleMode.StretchToFill, true);
    }

    void DrawSpeed()
    {
        var plate = new Rect(LeverRect.x - 10f, LeverRect.y - 74f, 158f, 52f);
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 30,
            fontStyle = FontStyle.Bold,
        };
        style.normal.textColor = new Color(1f, 0.77f, 0.25f, 0.95f);
        GUI.Label(plate, Mathf.RoundToInt(drive.SpeedKmh) + " km/h", style);
    }

    // A line of plain latin text, so a screenshot from the phone says which part is alive: the
    // speed the drive thinks it has, the notch, which camera view is selected, the frame rate,
    // and whether the camera rig found its camera. Arabic is not used here on purpose: this has
    // to render even if everything else is broken.
    void DrawDiagnostics()
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = 20 };
        style.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
        int fps = Time.frameCount > 0 ? Mathf.RoundToInt(1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)) : 0;
        string line = "spd " + drive.SpeedKmh.ToString("F0") + "  n " + drive.notch
                      + "  view " + (cameras != null ? cameras.view : -1)
                      + "  fps " + fps
                      + "  cam " + (cameras != null && cameras.HasCamera ? "ok" : "none")
                      + "  lev " + drive.lever.ToString("F2")
                      + "  ms " + ms.ToString("F1") + " cpu " + cpuMs.ToString("F1") + " gpu " + gpuMs.ToString("F1")
                      + "  cam t" + TrainCameras.TouchesSeen + " d" + TrainCameras.LastDelta.ToString("F0")
                      + " y" + TrainCameras.Yaw.ToString("F0")
                      + "  trk " + TrackGuard.ImportedVisible + "/" + TrackGuard.Imported
                      + (TrackGuard.Rebuilt ? " own" : "");
        GUI.Label(new Rect(24f, VirtualHeight - 40f, 1500f, 30f), line, style);
        var probe = new GUIStyle(GUI.skin.label) { fontSize = 22 };
        probe.normal.textColor = new Color(0.6f, 1f, 0.7f, 0.95f);
        GUI.Label(new Rect(24f, VirtualHeight - 112f, 1500f, 30f),
                  "ev " + pointerEvents + " down " + downs + " drag " + dragsSeen
                  + " pinch " + pinches + " zoom " + TrainCameras.ZoomCount
                  + " lever " + draggingLever + " horn " + hornHeld + " orbit " + orbiting
                  + " ptr " + pointer.x.ToString("F0") + "," + pointer.y.ToString("F0")
                  + " yaw " + TrainCameras.Yaw.ToString("F0")
                  + " cam " + (cameras != null ? cameras.DebugState : "none")
                  + " light " + (NightMode.Instance != null && NightMode.Instance.headlightOn ? "on" : "off")
                  + " night " + (NightMode.Instance != null && NightMode.Instance.night ? "on" : "off")
                  + " sun " + (NightMode.Instance != null && NightMode.Instance.sun != null
                                ? NightMode.Instance.sun.intensity.ToString("F2") : "-"), probe);
        GUI.Label(new Rect(24f, VirtualHeight - 146f, 1500f, 30f),
                  cameras != null ? cameras.CameraState : "no cameras", probe);

        if (!string.IsNullOrEmpty(Diag.Last))
        {
            var warn = new GUIStyle(style) { fontSize = 22 };
            warn.normal.textColor = new Color(1f, 0.45f, 0.35f, 1f);
            GUI.Label(new Rect(24f, VirtualHeight - 76f, 1500f, 30f), Diag.Last, warn);
        }
    }

    static void Draw(Rect rect, Texture2D texture)
    {
        if (texture != null) GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
        else GUI.Box(rect, GUIContent.none);
    }
}
