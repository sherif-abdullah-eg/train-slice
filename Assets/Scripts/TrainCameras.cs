using UnityEngine;

// Three views the player can cycle with the camera button: standing beside the train at the
// platform, looking over the driver's shoulder out of the cab, and following behind the tail.
// Each one reads the consist every frame, so the view travels with the train instead of
// watching it leave.
public class TrainCameras : MonoBehaviour
{
    public TrainDrive drive;
    public Camera cam;
    public int view;

    static readonly string[] Names = { "platform", "cab", "behind", "coach" };
    bool reportedMissing;

    // Free look: a drag orbits the camera around the train from wherever the last view left it,
    // which is what he meant by the camera turning. The button still snaps between the four views.
    public static int TouchesSeen;
    public static float LastDelta;
    public static float Yaw;

    bool freeLook;
    bool dragging;
    bool candidate;
    float yaw, pitch, distance = 34f;

    void Start()
    {
        if (drive == null) drive = FindObjectOfType<TrainDrive>();
        if (cam == null) cam = Camera.main;
        if (cam == null) Debug.LogWarning("[CAM] no main camera for the train views");
    }

    public bool HasCamera { get { return cam != null; } }

    public string DebugState
    {
        get
        {
            return (freeLook ? "free" : "preset") + " yaw " + yaw.ToString("F0")
                   + " pitch " + pitch.ToString("F0") + " d " + distance.ToString("F0");
        }
    }

    public string ViewName { get { return Names[Mathf.Clamp(view, 0, Names.Length - 1)]; } }

    // Driven by the HUD's pointer, which is the input path that works on the phone.
    public void BeginOrbit()
    {
        if (drive == null || drive.consist == null || cam == null) return;
        AdoptCurrentPose(drive.consist.position);
    }

    public void OrbitBy(Vector2 delta)
    {
        yaw += delta.x * 0.22f;
        pitch = Mathf.Clamp(pitch - delta.y * 0.18f, 4f, 78f);
        freeLook = true;
        Yaw = yaw;
        LastDelta = delta.magnitude;
        TouchesSeen++;
    }

    // Used by the capture to prove the orbit path itself, without a finger.
    public void SimulateDrag(float dx, float dy)
    {
        if (drive == null || drive.consist == null) return;
        BeginOrbit();
        OrbitBy(new Vector2(dx, dy));
        Place();
        Debug.Log("[CAM] simulated drag: yaw now " + yaw.ToString("F1") + ", pitch " + pitch.ToString("F1")
                  + ", camera at " + cam.transform.position.ToString("F1"));
    }

    public void Cycle()
    {
        view = (view + 1) % Names.Length;
        freeLook = false;          // the view preset takes over until the next drag
        Debug.Log("[CAM] view " + Names[view]);
    }

    Vector3 Focus(Vector3 centre) { return centre + Vector3.up * 2.2f; }

    void Update()
    {
        if (MainMenu.Blocking) return;
        if (drive == null) drive = FindObjectOfType<TrainDrive>();
        if (drive == null || drive.consist == null || cam == null) return;
        var centre = drive.consist.position;

        // Pinch: two fingers change the distance. Cheap here because it only reads touches.
        if (Input.touchCount == 2)
        {
            var a = Input.GetTouch(0);
            var b = Input.GetTouch(1);
            float now = (a.position - b.position).magnitude;
            if (lastPinch > 0f)
            {
                distance = Mathf.Clamp(distance - (now - lastPinch) * 0.06f, 10f, 70f);
                freeLook = true;
            }
            lastPinch = now;
            return;
        }
        lastPinch = 0f;

        // A touch that starts on a HUD control belongs to that control, not to the camera. The
        // orbit starts on the first movement rather than on the touch itself, so the HUD has a
        // frame to claim the touch before the camera can take it.
        if (Input.touchCount == 1)
        {
            var touch = Input.GetTouch(0);
            TouchesSeen++;
            LastDelta = touch.deltaPosition.magnitude;
            if (touch.phase == TouchPhase.Began)
            {
                candidate = !TrainHud.PointerCaptured;
                AdoptCurrentPose(centre);
            }
            else if (touch.phase == TouchPhase.Moved && candidate && !TrainHud.PointerCaptured)
            {
                dragging = true;
                yaw += touch.deltaPosition.x * 0.22f;
                pitch = Mathf.Clamp(pitch - touch.deltaPosition.y * 0.18f, 4f, 78f);
                freeLook = true;
                Yaw = yaw;
            }
            else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
            {
                candidate = false;
                dragging = false;
            }
            return;
        }

        if (Input.GetMouseButtonDown(0) && !TrainHud.PointerCaptured)
        {
            dragging = true;
            AdoptCurrentPose(centre);
        }
        if (Input.GetMouseButtonUp(0)) dragging = false;

        if (dragging)
        {
            float dx = Input.GetAxis("Mouse X");
            float dy = Input.GetAxis("Mouse Y");
            if (Mathf.Abs(dx) + Mathf.Abs(dy) > 0.0005f)
            {
                yaw += dx * 4.0f;
                pitch = Mathf.Clamp(pitch - dy * 3.0f, 4f, 78f);
                freeLook = true;
            }
        }

        float wheel = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(wheel) > 0.001f)
        {
            distance = Mathf.Clamp(distance - wheel * 25f, 10f, 70f);
            freeLook = true;
        }
    }

    float lastPinch;

    // Start the orbit from where the camera already stands, so a drag takes over from the view
    // the button left instead of jumping.
    void AdoptCurrentPose(Vector3 centre)
    {
        if (cam == null) return;
        var rel = cam.transform.position - Focus(centre);
        distance = Mathf.Clamp(rel.magnitude, 10f, 70f);
        pitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(rel.y / Mathf.Max(0.01f, rel.magnitude), -1f, 1f)) * Mathf.Rad2Deg, 4f, 78f);
        yaw = Mathf.Atan2(-rel.x, -rel.z) * Mathf.Rad2Deg;
    }

    void LateUpdate()
    {
        try
        {
            Place();
        }
        catch (System.Exception e)
        {
            if (!reportedMissing) { Diag.Fault("cameras", e); reportedMissing = true; }
        }
    }

    // Public so the build's proof renderer places the camera with this exact code instead of a
    // second copy of the numbers: the still is then the game's own view by construction.
    public void Place()
    {
        if (drive == null) drive = FindObjectOfType<TrainDrive>();
        if (cam == null) cam = Camera.main;
        if (cam == null)
        {
            foreach (var c in FindObjectsOfType<Camera>()) { cam = c; break; }
        }
        if (cam == null)
        {
            if (!reportedMissing) { Diag.Note("cameras: no camera to drive"); reportedMissing = true; }
            return;
        }
        if (drive == null || drive.consist == null) return;
        Vector3 centre = drive.consist.position;
        float dir = drive.reverser >= 0 ? 1f : -1f;

        if (freeLook)
        {
            var focus = Focus(centre);
            var rotation = Quaternion.Euler(pitch, yaw, 0f);
            var position = focus + rotation * new Vector3(0f, 0f, -distance);
            position.y = Mathf.Max(position.y, 1.2f);      // never under the ground
            cam.transform.position = position;
            cam.transform.rotation = Quaternion.LookRotation(focus - position, Vector3.up);
            return;
        }

        switch (view)
        {
            case 1: // over the driver's shoulder, looking down the line
            {
                // Just ahead of the locomotive's nose rather than inside it: the cab camera at
                // 9 m sat in the body and showed nothing.
                cam.transform.position = centre + new Vector3(0f, 3.6f, 12.2f * dir);
                cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, -0.04f, dir), Vector3.up);
                break;
            }
            case 3: // alongside a coach, low and close: the bogies and the wheels
            {
                var from = centre + new Vector3(9f, 1.9f, -60f * dir);
                var at = centre + new Vector3(0f, 1.3f, -62f * dir);
                cam.transform.position = from;
                cam.transform.rotation = Quaternion.LookRotation((at - from).normalized, Vector3.up);
                break;
            }
            case 2: // behind the tail, following
            {
                // Beyond the tail, not inside it: the train is 276 m long behind the locomotive.
                var from = centre + new Vector3(0f, 13f, -330f * dir);
                cam.transform.position = from;
                cam.transform.rotation = Quaternion.LookRotation((centre + Vector3.up * 2.5f) - from, Vector3.up);
                break;
            }
            default: // standing on the platform beside the train, looking along it
            {
                // Chosen from Blender previews: on the platform at x = 14.5, eye height, a little
                // ahead of the locomotive looking back down the train under the shed.
                // Beside the locomotive, a little ahead of it, looking back down the coaches:
                // the classic platform view, with the station behind the train.
                // Backed off to a front three-quarter: at 14 m ahead of the nose the whole
                // train sat outside the frame and the view read as an empty station.
                // Further back and higher, looking down the train toward the station, so the
                // platform frame shows the train AT the platform rather than empty track with
                // the station out of shot behind the camera.
                var from = centre + new Vector3(26f, 9f, 62f * dir);
                var at = centre + new Vector3(0f, 2.2f, -70f * dir);
                cam.transform.position = from;
                cam.transform.rotation = Quaternion.LookRotation((at - from).normalized, Vector3.up);
                break;
            }
        }
    }
}
