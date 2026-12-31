using UnityEditor;
using UnityEngine;

// Proof that the controls drive the train, run in CI after the scene is built.
//
// It builds the smallest possible consist, puts a TrainDrive on it and works the lever the way
// a player would: full power for five seconds, then the brake. If the train does not move, or
// does not stop, the build log says so instead of leaving it to be discovered on the phone.
public static class DriveCheck
{
    public static void Run()
    {
        int exit = 0;
        try
        {
            var consist = new GameObject("Consist");
            consist.transform.position = new Vector3(10.85f, 0.257f, 270f);
            var vehicle = new GameObject("test vehicle");
            vehicle.transform.SetParent(consist.transform, false);
            var wheels = vehicle.AddComponent<RollingStockView>();
            wheels.wheels.Add(new RollingStockView.Wheel { pivot = vehicle.transform, radius = 0.48f, driven = true });

            var driver = new GameObject("Driver");
            var drive = driver.AddComponent<TrainDrive>();
            drive.consist = consist.transform;
            drive.Start();   // the scene's Start would do this on the device

            float startZ = consist.transform.position.z;

            // Full power: the lever at the top of its travel.
            drive.SetLever(1f);
            for (int i = 0; i < 300; i++) drive.Simulate(1f / 60f);
            float speed = drive.speed;
            float ran = consist.transform.position.z - startZ;
            Debug.Log("[CHECK] 5 s at full power: notch " + drive.notch + ", " + speed.ToString("F2")
                      + " m/s, ran " + ran.ToString("F1") + " m, wheels turned "
                      + wheels.distanceTravelled.ToString("F1") + " m");

            // Full brake: the lever at the bottom.
            drive.SetLever(0f);
            for (int i = 0; i < 600; i++) drive.Simulate(1f / 60f);
            Debug.Log("[CHECK] 10 s at full brake: " + drive.speed.ToString("F2") + " m/s, distance "
                      + drive.distance.ToString("F1") + " m");

            bool moved = ran > 5f && speed > 2f;
            bool stopped = Mathf.Abs(drive.speed) < 0.2f;
            bool wheel = wheels.distanceTravelled > 5f;

            if (!moved) { Debug.LogError("[CHECK] FAIL: the train did not move under power"); exit = 1; }
            if (!stopped) { Debug.LogError("[CHECK] FAIL: the train did not stop under the brake"); exit = 1; }
            if (!wheel) { Debug.LogError("[CHECK] FAIL: the wheels did not turn"); exit = 1; }
            if (exit == 0) Debug.Log("[CHECK] PASS: the lever drives the train, the brake stops it, the wheels roll");

            Object.DestroyImmediate(driver);
            Object.DestroyImmediate(consist);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[CHECK] threw: " + e);
            exit = 1;
        }
        EditorApplication.Exit(exit);
    }
}
