using UnityEngine;

namespace VRBoxing.Duy
{
    public sealed class HeightCalibrator : MonoBehaviour
    {
        private const float ReferenceEyeHeight = 1.7f;

        public Transform head;
        public Transform floor;
        public Transform opponentAnatomy;
        public float PlayerHeight { get; private set; } = ReferenceEyeHeight;
        private Vector3 baselineScale;

        private void Awake() { baselineScale = opponentAnatomy.localScale; }

        // Scale the opponent from its floor-level pivot so its feet stay on the canvas.
        public void Calibrate()
        {
            float height = head.position.y - floor.position.y;
            if (height < 1.15f || height > 2.2f) return;
            PlayerHeight = height;
            opponentAnatomy.localScale = baselineScale * (height / ReferenceEyeHeight);
        }
    }
}
