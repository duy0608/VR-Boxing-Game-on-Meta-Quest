using UnityEngine;

namespace VRBoxing.Duy
{
    internal static class RingMovement
    {
        public static Vector3 ClampToCanvas(Transform canvas, Vector3 position, float margin) =>
            LimitStep(canvas, position, Vector3.zero, margin, true);

        public static Vector3 LimitStep(Transform canvas, Vector3 pivot, Vector3 step, float margin, bool recenter = false)
        {
            Vector3 position = pivot + step;
            if (canvas == null) return position;
            float halfWidth = InsetHalfExtent(canvas.TransformVector(Vector3.right).magnitude, margin);
            float halfDepth = InsetHalfExtent(canvas.TransformVector(Vector3.forward).magnitude, margin);
            Vector3 local = canvas.InverseTransformPoint(position);
            Vector3 previous = recenter ? Vector3.zero : canvas.InverseTransformPoint(pivot);
            // A tracked head outside the virtual ring can move back naturally without snapping.
            local.x = Mathf.Clamp(local.x, Mathf.Min(-halfWidth, previous.x), Mathf.Max(halfWidth, previous.x));
            local.z = Mathf.Clamp(local.z, Mathf.Min(-halfDepth, previous.z), Mathf.Max(halfDepth, previous.z));
            Vector3 clamped = canvas.TransformPoint(local);
            clamped.y = position.y;
            return clamped;
        }

        private static float InsetHalfExtent(float size, float margin) =>
            size > 0f ? Mathf.Max(0f, .5f - margin / size) : 0f;
    }
}
