using UnityEngine;

// Proof-of-life component: the cube must visibly turn on the phone.
public class Spin : MonoBehaviour
{
    public float degreesPerSecond = 45f;

    void Update()
    {
        transform.Rotate(Vector3.up, degreesPerSecond * Time.deltaTime, Space.World);
    }
}
