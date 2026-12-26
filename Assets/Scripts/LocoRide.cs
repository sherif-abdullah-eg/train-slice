using UnityEngine;

// Rides a model along the line ahead of the cab camera, so the player watches their own
// locomotive running on the rails instead of a static prop standing beside the track.
// Waypoints are baked at build time from the same alignment the track uses, so the model
// follows the real curve rather than a straight guess between two points.
public class LocoRide : MonoBehaviour
{
    public Vector3[] waypoints;
    public float metresPerSecond = 16f;
    public float leadMetres = 45f;
    public float railTop = 0.585f;

    float total;
    float travelled;

    void Start()
    {
        if (waypoints == null) return;
        for (int i = 1; i < waypoints.Length; i++)
            total += Vector3.Distance(waypoints[i - 1], waypoints[i]);
    }

    void Update()
    {
        if (waypoints == null || waypoints.Length < 2 || total <= 0f) return;

        // Same clock as the cab camera: both start at zero and run at the same speed, so the
        // lead stays fixed and the model never drifts out of the frame.
        travelled += metresPerSecond * Time.deltaTime;
        if (travelled >= total) travelled = 0f;

        float s = Mathf.Min(total, travelled + leadMetres);
        Vector3 position = Sample(s);
        Vector3 ahead = Sample(Mathf.Min(total, s + 12f));

        transform.position = position + Vector3.up * railTop;
        var direction = ahead - position;
        if (direction.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
    }

    Vector3 Sample(float distance)
    {
        float walk = distance;
        for (int i = 1; i < waypoints.Length; i++)
        {
            float step = Vector3.Distance(waypoints[i - 1], waypoints[i]);
            if (walk <= step)
            {
                float t = step <= 0f ? 0f : walk / step;
                return Vector3.Lerp(waypoints[i - 1], waypoints[i], t);
            }
            walk -= step;
        }
        return waypoints[waypoints.Length - 1];
    }
}
