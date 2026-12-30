using UnityEngine;

namespace VRBoxing.Duy
{
    [DisallowMultipleComponent]
    public sealed class PunchDetector : MonoBehaviour
    {
        public Glove glove;
        public Transform trackingSpace;
        public Transform head;
        [Min(.1f)] public float startSpeed = 1.55f;
        [Min(0f)] public float endSpeed = .75f;
        [Range(0f, 1f)] public float minForwardDot = .3f;
        [Min(.1f)] public float maxDuration = .5f;
        [Min(.01f)] public float minimumForwardTravel = .075f;
        [Min(.01f)] public float rearmTravel = .055f;
        [Min(.1f)] public float maximumSampleSpeed = 14f;
        [Min(.01f)] public float velocitySmoothingSeconds = .025f;
        [Min(.01f)] public float minDamage = 5f;
        [Min(.01f)] public float maxDamage = 25f;
        [Min(.1f)] public float maxSpeed = 6f;

        public Punch Current { get; private set; }
        internal bool IsThreatening => preparing || Current != null;
        private bool sampled, armed, preparing, requireRetraction;
        private float travel, retractTravel, elapsed, peakSpeed;
        private Vector3 lastLocal, lastWorld, velocity, strikeAxis;
        private StrikeKind strikeKind;
        private Quaternion lastRotation;

        public void Sample(bool tracked, float deltaTime, float armForwardDistance = .32f, bool allowStart = true)
        {
            if (glove == null || trackingSpace == null || head == null ||
                !tracked || !glove.CanAttack || deltaTime <= 0f || deltaTime > .12f)
            {
                ResetSampling();
                return;
            }

            Vector3 world = glove.Center;
            Vector3 local = trackingSpace.InverseTransformPoint(world);
            if (!sampled)
            {
                lastLocal = local;
                lastWorld = world;
                lastRotation = glove.HitRotation;
                sampled = true;
                return;
            }

            Vector3 from = lastWorld;
            Quaternion fromRotation = lastRotation;
            Vector3 delta = trackingSpace.TransformVector(local - lastLocal);
            lastLocal = local;
            lastWorld = world;
            lastRotation = glove.HitRotation;
            Vector3 raw = delta / deltaTime;
            if (raw.sqrMagnitude > maximumSampleSpeed * maximumSampleSpeed ||
                (world - from).sqrMagnitude > .35f * .35f)
            {
                ResetSampling();
                return;
            }

            Vector3 forward = head.forward;
            velocity = Vector3.Lerp(velocity, raw, 1f - Mathf.Exp(-deltaTime / velocitySmoothingSeconds));
            float speed = velocity.magnitude;

            if (!armed)
            {
                // Retract along the path of the previous strike (including hooks
                // and uppercuts), or settle back into a reachable guard.
                float back = Vector3.Dot(delta, strikeAxis);
                if (back < 0f) retractTravel -= back;
                if (back > 0f) retractTravel = 0f;
                if (retractTravel >= rearmTravel || (!requireRetraction && speed <= endSpeed &&
                    Vector3.Dot(world - head.position, forward) < armForwardDistance))
                {
                    armed = true;
                    requireRetraction = false;
                }
                return;
            }

            if (!preparing && Current == null)
            {
                if (!allowStart || speed < startSpeed) return;
                if (!TryDirection(world, velocity, out strikeAxis, out strikeKind)) return;
                preparing = true;
                elapsed = 0f;
            }
            float step = Vector3.Dot(delta, strikeAxis);
            bool extending = speed >= endSpeed && Vector3.Dot(velocity, strikeAxis) >= speed * minForwardDot && step > 0f;
            if (!extending || (elapsed += deltaTime) > maxDuration)
            {
                EndPunch();
                return;
            }
            if (Current != null)
            {
                Current.RecordPeak(speed, DamageFromSpeed(speed));
                glove.ResolveMovingContacts(Current, from, world, fromRotation, lastRotation);
                return;
            }
            travel += step;
            peakSpeed = Mathf.Max(peakSpeed, speed);
            if (travel < minimumForwardTravel) return;

            Current = new Punch(glove.side, peakSpeed, DamageFromSpeed(peakSpeed), glove.matchBridge, glove, strikeKind);
            if (!glove.matchBridge.gameManager.CommitSwing(Current))
            {
                EndPunch();
                return;
            }
            glove.ResolveMovingContacts(Current, from, world, fromRotation, lastRotation);
        }

        private bool TryDirection(Vector3 position, Vector3 motion, out Vector3 axis, out StrikeKind kind)
        {
            Vector3 forward = head.forward;
            Vector3 planar = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            if (planar.sqrMagnitude < .5f) planar = trackingSpace.forward;
            Vector3 right = Vector3.Cross(Vector3.up, planar);
            Vector3 inward = right * (glove.side == HandSide.Left ? 1f : -1f);
            float speed = motion.magnitude;
            float front = Vector3.Dot(motion, forward);
            float lateral = Vector3.Dot(motion, inward);
            float up = Vector3.Dot(motion, Vector3.up);
            // Don't turn simply lifting the hands to one's face into an uppercut.
            float depth = Vector3.Dot(position - head.position, planar);
            if (depth > .32f && lateral > speed * .55f && lateral > front && lateral > up)
            {
                axis = inward;
                kind = StrikeKind.Hook;
                return true;
            }
            if (depth > .34f && up > speed * .60f && up > front)
            {
                axis = Vector3.up;
                kind = StrikeKind.Uppercut;
                return true;
            }
            axis = forward;
            kind = StrikeKind.Punch;
            return front >= speed * minForwardDot;
        }

        public void ResetSampling()
        {
            EndPunch();
            requireRetraction = false;
            sampled = false;
            velocity = Vector3.zero;
        }

        private void EndPunch()
        {
            requireRetraction = preparing || Current != null || requireRetraction;
            Current?.End();
            Current = null;
            armed = preparing = false;
            retractTravel = travel = elapsed = peakSpeed = 0f;
        }

        private float DamageFromSpeed(float speed) =>
            Mathf.Lerp(minDamage, maxDamage, Mathf.InverseLerp(startSpeed, maxSpeed, speed));

        private void OnDisable() { ResetSampling(); }
    }
}
