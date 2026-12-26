using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// One contract for rolling stock, so swapping the vehicle model is an asset change and not a
// rebuild. Anything with wheels in it can be dropped in: the contract fits the body to a
// known length, finds the wheels by name, and spins them by their own radius.
//
// What a model must provide to drop in cleanly:
//   * one mesh hierarchy under a single root, any scale, any up-axis
//   * wheel nodes named with the prefix "wheel" (wheel_00, wheel_10-0.72, ...), one per wheel
//   * the axle is the wheel node's thinnest axis; the other two give the radius
// A model with no wheel nodes is still accepted: the contract builds wheels to the spec and
// hangs them under the body, which is what the scanned loco needs.
public static class RollingStock
{
    public const float RailTop = 0.585f;   // rail head above the formation, the project's datum
    const string WheelPrefix = "wheel";

    public class Spec
    {
        public string Name = "vehicle";
        public float LengthMetres = 20.5f;
        public float WheelRadius = 0.52f;
        public float AxleSpacing = 2.4f;      // between the two axles of one bogie
        public float BogieOffset = 3.6f;      // bogie centre from the vehicle centre
        public bool BuildWheelsWhenMissing = true;
        public bool Driven = true;
    }

    // Fits the body inside the contract: length along Z, bottom on the rail, centred on X and Z.
    // Returns the length it was fitted to, which is the spec's length by construction.
    public static float Fit(GameObject model, float lengthMetres)
    {
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        Bounds first = Measure(model);
        if (first.size.z <= 0.0001f && first.size.x <= 0.0001f)
        {
            Debug.LogError("[STOCK] model has no measurable bounds: " + model.name);
            return 0f;
        }

        // Longest horizontal side becomes the length axis. Vehicles are authored either along
        // X or along Z; nothing in the pack is authored along Y.
        if (first.size.x > first.size.z)
            model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

        Bounds second = Measure(model);
        float longest = Mathf.Max(second.size.x, second.size.z);
        if (longest <= 0.0001f)
        {
            Debug.LogError("[STOCK] model length is zero: " + model.name);
            return 0f;
        }

        float scale = lengthMetres / longest;
        model.transform.localScale = Vector3.one * scale;

        Bounds fitted = Measure(model);
        model.transform.localPosition = new Vector3(-fitted.center.x, -fitted.min.y, -fitted.center.z);
        Debug.Log("[STOCK] " + model.name + " fitted: " + fitted.size.ToString("F2") + " -> " + lengthMetres.ToString("F1") + " m, scale " + scale.ToString("F3"));
        return lengthMetres;
    }

    // Attaches the contract to a fitted vehicle: wheels found by name, or built from the spec.
    public static RollingStockView Attach(GameObject root, Spec spec)
    {
        var view = root.GetComponent<RollingStockView>();
        if (view == null) view = root.AddComponent<RollingStockView>();
        view.lengthMetres = spec.LengthMetres;
        view.wheels.Clear();

        foreach (var child in root.GetComponentsInChildren<Transform>(true))
        {
            if (!IsWheelName(child.name)) continue;
            var wheel = Describe(child);
            if (wheel != null) view.wheels.Add(wheel);
        }

        if (view.wheels.Count == 0 && spec.BuildWheelsWhenMissing)
            BuildWheels(root, view, spec);

        Debug.Log("[STOCK] " + spec.Name + ": " + view.wheels.Count + " wheels, " + view.DrivenWheelCount() + " driven");
        return view;
    }

    static bool IsWheelName(string name)
    {
        return !string.IsNullOrEmpty(name) && name.Length >= WheelPrefix.Length
               && name.Substring(0, WheelPrefix.Length).ToLowerInvariant() == WheelPrefix;
    }

    // A wheel node's axle is its thinnest axis, and its radius is half its largest other side.
    static RollingStockView.Wheel Describe(Transform node)
    {
        Bounds bounds = Measure(node.gameObject);
        Vector3 size = bounds.size;
        if (size.sqrMagnitude <= 0.0000001f) return null;

        Vector3 axis = Vector3.right;
        float radius;
        if (size.x <= size.y && size.x <= size.z)
        {
            axis = Vector3.right;
            radius = 0.5f * Mathf.Max(size.y, size.z);
        }
        else if (size.y <= size.x && size.y <= size.z)
        {
            axis = Vector3.up;
            radius = 0.5f * Mathf.Max(size.x, size.z);
        }
        else
        {
            axis = Vector3.forward;
            radius = 0.5f * Mathf.Max(size.x, size.y);
        }

        return new RollingStockView.Wheel { pivot = node, axis = axis, radius = radius, driven = true };
    }

    // The fallback rig: two bogies, two axles each, wheels as cylinders whose axle is X.
    static void BuildWheels(GameObject root, RollingStockView view, Spec spec)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var material = new Material(shader != null ? shader : Shader.Find("Standard"));
        material.name = "StockWheel";
        material.SetColor("_BaseColor", new Color(0.09f, 0.095f, 0.10f));
        material.SetFloat("_Metallic", 0.55f);
        material.SetFloat("_Smoothness", 0.35f);

        float radius = Mathf.Max(0.15f, spec.WheelRadius);
        float halfLength = spec.LengthMetres * 0.5f;
        float bogieOffset = Mathf.Min(spec.BogieOffset, halfLength - radius * 2f);
        float[] bogies = { -bogieOffset, bogieOffset };
        float[] axles = { -spec.AxleSpacing * 0.5f, spec.AxleSpacing * 0.5f };

        var rig = new GameObject("Wheel rig");
        rig.transform.SetParent(root.transform, false);
        // The wheels are built in metres, so they must not inherit a scaled body's scale.
        var lossy = root.transform.lossyScale;
        rig.transform.localScale = new Vector3(
            1f / Mathf.Max(0.0001f, Mathf.Abs(lossy.x)),
            1f / Mathf.Max(0.0001f, Mathf.Abs(lossy.y)),
            1f / Mathf.Max(0.0001f, Mathf.Abs(lossy.z)));

        int index = 0;
        foreach (float bogie in bogies)
        {
            foreach (float axle in axles)
            {
                var pivot = new GameObject("wheel_" + index.ToString("00"));
                pivot.transform.SetParent(rig.transform, false);
                pivot.transform.localPosition = new Vector3(0f, radius, bogie + axle);

                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = "wheel_" + index.ToString("00") + "_tread";
                wheel.transform.SetParent(pivot.transform, false);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);   // cylinder axis Y -> X
                wheel.transform.localScale = new Vector3(radius * 2f, 0.07f, radius * 2f);
                var collider = wheel.GetComponent<Collider>();
                if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
                var renderer = wheel.GetComponent<Renderer>();
                if (renderer != null) renderer.sharedMaterial = material;

                view.wheels.Add(new RollingStockView.Wheel
                {
                    pivot = pivot.transform,
                    axis = Vector3.right,
                    radius = radius,
                    driven = spec.Driven,
                });
                index++;
            }
        }
        Debug.Log("[STOCK] built " + index + " wheels to the spec, radius " + radius.ToString("F2") + " m");
    }

    static Bounds Measure(GameObject go)
    {
        bool any = false;
        var result = new Bounds();
        foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is MeshRenderer || renderer is SkinnedMeshRenderer)
            {
                if (!any) { result = renderer.bounds; any = true; }
                else result.Encapsulate(renderer.bounds);
            }
        }
        if (!any)
        {
            var filters = go.GetComponentsInChildren<MeshFilter>(true);
            foreach (var filter in filters)
            {
                if (filter.sharedMesh == null) continue;
                Bounds world = TransformBounds(filter.sharedMesh.bounds, filter.transform.localToWorldMatrix);
                if (!any) { result = world; any = true; }
                else result.Encapsulate(world);
            }
        }
        return result;
    }

    static Bounds TransformBounds(Bounds local, Matrix4x4 matrix)
    {
        Vector3 centre = matrix.MultiplyPoint3x4(local.center);
        Vector3 extents = local.extents;
        Vector3 axisX = matrix.MultiplyVector(new Vector3(extents.x, 0f, 0f));
        Vector3 axisY = matrix.MultiplyVector(new Vector3(0f, extents.y, 0f));
        Vector3 axisZ = matrix.MultiplyVector(new Vector3(0f, 0f, extents.z));
        Vector3 size = new Vector3(
            Mathf.Abs(axisX.x) + Mathf.Abs(axisY.x) + Mathf.Abs(axisZ.x),
            Mathf.Abs(axisX.y) + Mathf.Abs(axisY.y) + Mathf.Abs(axisZ.y),
            Mathf.Abs(axisX.z) + Mathf.Abs(axisY.z) + Mathf.Abs(axisZ.z));
        return new Bounds(centre, size);
    }
}
