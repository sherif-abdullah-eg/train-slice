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

    static readonly string[] Names = { "platform", "cab", "behind" };
    bool reportedMissing;

    void Start()
    {
        if (drive == null) drive = FindObjectOfType<TrainDrive>();
        if (cam == null) cam = Camera.main;
        if (cam == null) Debug.LogWarning("[CAM] no main camera for the train views");
    }

    public bool HasCamera { get { return cam != null; } }

    public void Cycle()
    {
        view = (view + 1) % Names.Length;
        Debug.Log("[CAM] view " + Names[view]);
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

    void Place()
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
                var from = centre + new Vector3(8.5f, 3.2f, 14f * dir);
                var at = centre + new Vector3(0f, 2.2f, -60f * dir);
                cam.transform.position = from;
                cam.transform.rotation = Quaternion.LookRotation((at - from).normalized, Vector3.up);
                break;
            }
        }
    }
}
