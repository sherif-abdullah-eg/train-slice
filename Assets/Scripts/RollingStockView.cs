using System.Collections.Generic;
using UnityEngine;

// The contract every vehicle in the game honours, whoever modelled it and wherever it came
// from. A vehicle is a body plus a set of wheels; the game talks to this component and never
// to the model itself, so a licensed model can replace a scan without touching game code.
//
// A wheel is a pivot transform plus the radius it rolls on. The pivot's axis is the axle.
public class RollingStockView : MonoBehaviour
{
    [System.Serializable]
    public class Wheel
    {
        public Transform pivot;
        public Vector3 axis = Vector3.right;
        public float radius = 0.5f;
        public bool driven;
    }

    public List<Wheel> wheels = new List<Wheel>();
    public float lengthMetres;
    public float distanceTravelled;

    // Called with the metres the vehicle moved this frame; the wheels turn by the distance
    // they would actually roll, so the rotation matches the speed instead of being a guess.
    public void Advance(float metres)
    {
        distanceTravelled += metres;
        for (int i = 0; i < wheels.Count; i++)
        {
            var wheel = wheels[i];
            if (wheel.pivot == null || wheel.radius <= 0.01f) continue;
            float degrees = metres / wheel.radius * Mathf.Rad2Deg;
            wheel.pivot.Rotate(wheel.axis, degrees, Space.Self);
        }
    }

    public int DrivenWheelCount()
    {
        int count = 0;
        for (int i = 0; i < wheels.Count; i++) if (wheels[i].driven) count++;
        return count;
    }
}
