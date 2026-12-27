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

    void Start()
    {
        if (drive == null) drive = FindObjectOfType<TrainDrive>();
        if (cam == null) cam = Camera.main;
        if (cam == null) Debug.LogWarning("[CAM] no main camera for the train views");
    }

    public void Cycle()
    {
        view = (view + 1) % Names.Length;
        Debug.Log("[CAM] view " + Names[view]);
    }

    void LateUpdate()
    {
        if (drive == null || drive.consist == null || cam == null) return;
        Vector3 centre = drive.consist.position;
        float yaw = drive.reverser >= 0 ? 0f : 180f;

        switch (view)
        {
            case 1: // over the driver's shoulder, looking down the line
            {
                Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                cam.transform.position = centre + forward * 9.0f + Vector3.up * 3.9f;
                cam.transform.rotation = Quaternion.LookRotation(forward + Vector3.down * 0.04f, Vector3.up);
                break;
            }
            case 2: // behind the tail, following
            {
                Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                cam.transform.position = centre - forward * 150f + Vector3.up * 26f;
                cam.transform.rotation = Quaternion.LookRotation((centre + Vector3.up * 2f) - cam.transform.position, Vector3.up);
                break;
            }
            default: // standing on the platform, train first, station behind it
            {
                Vector3 side = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                cam.transform.position = centre + side * 34f + Vector3.up * 7.5f - Vector3.forward * 16f;
                cam.transform.rotation = Quaternion.LookRotation((centre + Vector3.up * 1.5f) - cam.transform.position, Vector3.up);
                break;
            }
        }
    }
}
