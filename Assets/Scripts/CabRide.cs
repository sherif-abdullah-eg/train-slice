using UnityEngine;

// Rides the camera along the line so the corridor can be watched while it moves.
// Waypoints are baked into the scene at build time from the same alignment the track uses.
public class CabRide : MonoBehaviour
{
    public Vector3[] waypoints;
    public float metresPerSecond = 16f;
    public float height = 3.4f;
    public float lookAheadMetres = 45f;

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

        travelled += metresPerSecond * Time.deltaTime;
        if (travelled >= total) travelled = 0f;

        Vector3 position = Sample(travelled);
        Vector3 ahead = Sample(Mathf.Min(total, travelled + lookAheadMetres));
        transform.position = position + Vector3.up * height;
        var direction = ahead - position;
        if (direction.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
    }

    Vector3 Sample(float distance)
    {
        float walk = distance;
        for (int i = 1; i < waypoints.Length; i++)
        {
            float segment = Vector3.Distance(waypoints[i - 1], waypoints[i]);
            if (walk <= segment || i == waypoints.Length - 1)
                return Vector3.Lerp(waypoints[i - 1], waypoints[i], segment > 0.0001f ? Mathf.Clamp01(walk / segment) : 0f);
            walk -= segment;
        }
        return waypoints[waypoints.Length - 1];
    }
}
