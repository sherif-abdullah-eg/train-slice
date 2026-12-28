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

    Texture2D forwardTex, reverseTex, hornTex, cameraTex, leverTex, knobTex;

    // Where each control sits in the mockup's 1600 x 900 space, measured off the approved frame.
    static readonly Rect ForwardRect = new Rect(48f, 40f, 148f, 72f);
    static readonly Rect ReverseRect = new Rect(48f, 126f, 148f, 72f);
    static readonly Rect HornRect = new Rect(88f, 700f, 128f, 128f);
    static readonly Rect CameraRect = new Rect(244f, 706f, 116f, 116f);
    static readonly Rect LeverRect = new Rect(1400f, 360f, 176f, 560f);

    // Inside the lever sprite the slot runs from y 70 to y 478, and the knob is 76 px tall.
    const float SlotTop = 70f;
    const float SlotBottom = 478f;
    const float KnobHeight = 76f;

    float ms, cpuMs, gpuMs;

    bool draggingLever;
    bool hornHeld;
    bool lastHornHeld;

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
        Debug.Log("[HUD] controls loaded: forward=" + (forwardTex != null) + " reverse=" + (reverseTex != null)
                  + " horn=" + (hornTex != null) + " camera=" + (cameraTex != null)
                  + " lever=" + (leverTex != null) + " knob=" + (knobTex != null));
    }

    static Texture2D Load(string path)
    {
        var texture = Resources.Load<Texture2D>(path);
        if (texture == null) Debug.LogError("[HUD] missing sprite Resources/" + path);
        return texture;
    }

    void Update()
    {
        if (drive == null) return;
        if (MainMenu.Blocking) { PointerCaptured = false; startedOnControl = false; return; }
        float scale = Screen.height / VirtualHeight;
        float offsetX = (Screen.width - VirtualWidth * scale) * 0.5f;
        var mouse = Input.mousePosition;
        pointer = new Vector2((mouse.x - offsetX) / scale, (Screen.height - mouse.y) / scale);
        pressedThisFrame = Input.GetMouseButtonDown(0);
        holding = Input.GetMouseButton(0);

        // The camera turns whenever a finger is down and that finger is not working the lever or
        // the horn. Nothing else can veto it: the earlier version asked whether the touch had
        // started on a control, and if that question was ever answered wrongly the orbit could
        // never begin. Only a drag that is actually moving the lever or holding the horn is
        // excluded now, and both of those are states this script sets itself.
        if (pressedThisFrame && cameras != null) cameras.BeginOrbit();
        bool workingAControl = draggingLever || hornHeld;
        if (holding && !workingAControl && cameras != null)
        {
            var delta = pointer - lastPointer;
            if (delta.sqrMagnitude > 0.01f)
            {
                cameras.OrbitBy(delta);
                orbiting = true;
            }
        }
        if (!holding) orbiting = false;
        lastPointer = pointer;

        if (pressedThisFrame)
        {
            startedOnControl = HornRect.Contains(pointer) || ForwardRect.Contains(pointer)
                || ReverseRect.Contains(pointer) || CameraRect.Contains(pointer)
                || new Rect(LeverRect.x + 40f, LeverRect.y + SlotTop, 96f, SlotBottom - SlotTop).Contains(pointer);
            if (HornRect.Contains(pointer)) hornHeld = true;
            if (ForwardRect.Contains(pointer) && drive.reverser < 0) drive.CycleReverser();
            if (ReverseRect.Contains(pointer) && drive.reverser > 0) drive.CycleReverser();
            if (CameraRect.Contains(pointer) && cameras != null) cameras.Cycle();
            var slot = new Rect(LeverRect.x + 40f, LeverRect.y + SlotTop, 96f, SlotBottom - SlotTop);
            if (slot.Contains(pointer)) draggingLever = true;
        }
        if (!holding)
        {
            hornHeld = false;
            draggingLever = false;
            startedOnControl = false;
        }
        PointerCaptured = startedOnControl && holding;

        // Frame cost, so the number can be seen moving instead of guessed at. cpu and gpu come
        // from the frame timing manager, which is the only way to tell which side is the wall.
        ms = Mathf.Lerp(ms <= 0f ? 100f : ms, Time.unscaledDeltaTime * 1000f, 0.08f);
        FrameTimingManager.CaptureFrameTimings();
        var timings = new FrameTiming[1];
        if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
        {
            cpuMs = (float)timings[0].cpuFrameTime;
            gpuMs = (float)timings[0].gpuFrameTime;
        }
        if (draggingLever)
        {
            float t = Mathf.InverseLerp(LeverRect.y + SlotBottom, LeverRect.y + SlotTop, pointer.y);
            drive.SetLever(t);
        }
        if (hornHeld != lastHornHeld)
        {
            drive.SetHorn(hornHeld);
            lastHornHeld = hornHeld;
        }
    }

    void OnGUI()
    {
        if (drive == null) return;
        if (MainMenu.Blocking) { PointerCaptured = false; startedOnControl = false; return; }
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
        DrawLever();
        DrawSpeed();
        DrawDiagnostics();

        GUI.matrix = previous;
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
                  "touch " + Input.touchCount + " press " + pressedThisFrame + " hold " + holding
                  + " lever " + draggingLever + " horn " + hornHeld + " orbit " + orbiting
                  + " ptr " + pointer.x.ToString("F0") + "," + pointer.y.ToString("F0")
                  + " yaw " + TrainCameras.Yaw.ToString("F0")
                  + " cam " + (cameras != null ? cameras.DebugState : "none"), probe);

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
