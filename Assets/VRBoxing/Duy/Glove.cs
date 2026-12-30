using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.OpenXR.Input;
using VRBoxing.Khoa;
using VRBoxing.Phung;

namespace VRBoxing.Duy
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
    public sealed class Glove : MonoBehaviour
    {
        public HandSide side;
        public FighterBridge matchBridge;
        public LayerMask targetLayers;
        public InputActionReference hapticAction;
        [Range(.01f, .25f)] public float vibrationSeconds = .085f;

        private SphereCollider sphere;
        internal BoxCollider ModelHitShape { get; set; }
        private readonly RaycastHit[] sweepHits = new RaycastHit[12];
        private readonly Collider[] overlaps = new Collider[12];
        public bool CanAttack => isActiveAndEnabled && matchBridge != null && matchBridge.CanFight;
        public Vector3 Center => ModelHitShape != null ? ShapeCenter(ModelHitShape) :
            sphere != null ? transform.TransformPoint(sphere.center) : transform.position;

        internal Quaternion HitRotation => ModelHitShape != null ? ModelHitShape.transform.rotation : transform.rotation;

        internal void ResolveMovingContacts(Punch punch, Vector3 from, Vector3 to, Quaternion fromRotation, Quaternion toRotation)
        {
            if (ModelHitShape == null) { ResolveContacts(punch, from, to); return; }
            ResolveMovingContacts(punch, from, to, ModelHitShape, fromRotation, toRotation);
        }

        internal void ResolveMovingContacts(Punch punch, Vector3 from, Vector3 to, BoxCollider shape,
            Quaternion fromRotation, Quaternion toRotation)
        {
            Vector3 scale = shape.transform.lossyScale;
            Vector3 half = Vector3.Scale(shape.size * .5f, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            int segments = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(Quaternion.Angle(fromRotation, toRotation) / 12f,
                Vector3.Distance(from, to) / .10f)), 1, 10);
            for (int i = 0; i < segments; i++)
            {
                float a = i / (float)segments, b = (i + 1f) / segments;
                ResolveContacts(punch, Vector3.Lerp(from, to, a), Vector3.Lerp(from, to, b), 0f,
                    null, half, Quaternion.Slerp(fromRotation, toRotation, (a + b) * .5f));
            }
        }

        private void Awake()
        {
            sphere = GetComponent<SphereCollider>();
            sphere.isTrigger = true;
            Rigidbody body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }

        internal void ResolveContacts(Punch punch, Vector3 from, Vector3 to)
        {
            if (ModelHitShape != null)
            {
                ResolveContacts(punch, from, to, ModelHitShape);
                return;
            }
            Vector3 scale = transform.lossyScale;
            float radius = sphere.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
            ResolveContacts(punch, from, to, radius);
        }

        internal BoxCollider ReceivingShape { get; set; }

        internal static BoxCollider FitGloveReceiver(BoxCollider strike, Fighter owner, int layer)
        {
            var receiver = new GameObject("GloveHitBox") { layer = layer };
            receiver.transform.SetParent(strike.transform, false);
            HitBox hit = receiver.AddComponent<HitBox>();
            hit.owner = owner;
            hit.zone = HitZone.Glove;
            BoxCollider box = receiver.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = strike.center;
            box.size = strike.size;
            return box;
        }

        internal static Vector3 ShapeCenter(BoxCollider shape) => shape.transform.TransformPoint(shape.center);

        internal static BoxCollider FitModel(Transform model)
        {
            Bounds bounds = default;
            bool initialized = false;
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
            {
                if (renderer.name == "Wrist wrap") continue;
                Bounds local = renderer.localBounds;
                Matrix4x4 toModel = model.worldToLocalMatrix * renderer.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 vertex = new Vector3((corner & 1) == 0 ? local.min.x : local.max.x,
                        (corner & 2) == 0 ? local.min.y : local.max.y, (corner & 4) == 0 ? local.min.z : local.max.z);
                    Vector3 point = toModel.MultiplyPoint3x4(vertex);
                    if (initialized) bounds.Encapsulate(point);
                    else { bounds = new Bounds(point, Vector3.zero); initialized = true; }
                }
            }
            BoxCollider shape = model.gameObject.AddComponent<BoxCollider>();
            shape.enabled = false; // Active strikes use explicit swept queries instead of trigger callbacks.
            shape.center = bounds.center;
            shape.size = bounds.size;
            return shape;
        }

        internal void ResolveContacts(Punch punch, Vector3 from, Vector3 to, BoxCollider shape, HitZone? aim = null)
        {
            Vector3 scale = shape.transform.lossyScale;
            Vector3 size = Vector3.Scale(shape.size * .5f, new Vector3(
                Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            ResolveContacts(punch, from, to, 0f, aim, size, shape.transform.rotation);
        }

        internal void ResolveContacts(Punch punch, Vector3 from, Vector3 to, float radius, HitZone? aim = null,
            Vector3 box = default, Quaternion rotation = default)
        {
            if (!CanAttack || matchBridge.gameManager.InDuel || punch == null || !punch.IsActive || punch.Attacker != matchBridge) return;
            Physics.SyncTransforms();

            bool useBox = box != Vector3.zero;
            // Casts do not report colliders already overlapping their origin.
            if (ResolveOverlap(punch, from, radius, aim, box, rotation)) return;
            Vector3 displacement = to - from;
            float distance = displacement.magnitude;
            if (distance > .0001f)
            {
                Vector3 direction = displacement / distance;
                int count = useBox
                    ? Physics.BoxCastNonAlloc(from, box, direction, sweepHits, rotation, distance, targetLayers, QueryTriggerInteraction.Collide)
                    : Physics.SphereCastNonAlloc(from, radius, direction, sweepHits, distance, targetLayers, QueryTriggerInteraction.Collide);
                RaycastHit[] hits = sweepHits;
                if (count == sweepHits.Length)
                {
                    hits = useBox
                        ? Physics.BoxCastAll(from, box, direction, rotation, distance, targetLayers, QueryTriggerInteraction.Collide)
                        : Physics.SphereCastAll(from, radius, direction, distance, targetLayers, QueryTriggerInteraction.Collide);
                    count = hits.Length;
                }
                Array.Sort(hits, 0, count, HitDistanceComparer.Instance);
                for (int i = 0; i < count; i++) if (TryHit(punch, hits[i].collider, aim)) return;
            }
            ResolveOverlap(punch, to, radius, aim, box, rotation);
        }

        private bool ResolveOverlap(Punch punch, Vector3 point, float radius, HitZone? aim, Vector3 box, Quaternion rotation)
        {
            bool useBox = box != Vector3.zero;
            int count = useBox
                ? Physics.OverlapBoxNonAlloc(point, box, overlaps, rotation, targetLayers, QueryTriggerInteraction.Collide)
                : Physics.OverlapSphereNonAlloc(point, radius, overlaps, targetLayers, QueryTriggerInteraction.Collide);
            Collider[] candidates = overlaps;
            if (count == overlaps.Length)
            {
                candidates = useBox
                    ? Physics.OverlapBox(point, box, rotation, targetLayers, QueryTriggerInteraction.Collide)
                    : Physics.OverlapSphere(point, radius, targetLayers, QueryTriggerInteraction.Collide);
                count = candidates.Length;
            }
            HitBox nearest = null;
            float best = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                HitBox target = candidates[i].GetComponent<HitBox>();
                if (target == null || (aim.HasValue && target.zone != aim.Value) || !target.CanReceive(punch)) continue;
                float distance = (candidates[i].ClosestPoint(point) - point).sqrMagnitude;
                // Resolve a simultaneous overlap against the covering glove,
                // not the face just behind it. Do not prefer a distant guard.
                if (distance < best || (Mathf.Abs(distance - best) < .000001f &&
                    target.guardSurface && target.owner.IsDefending && nearest != null && !nearest.guardSurface))
                { nearest = target; best = distance; }
            }
            return nearest != null && nearest.OnHit(punch);
        }

        private bool TryHit(Punch punch, Collider other, HitZone? aim)
        {
            if (other == null || (targetLayers.value & (1 << other.gameObject.layer)) == 0) return false;
            HitBox hitBox = other.GetComponent<HitBox>();
            return hitBox != null && (!aim.HasValue || hitBox.zone == aim.Value) && hitBox.OnHit(punch);
        }

        public void TriggerHaptic(float intensity)
        {
            InputAction action = hapticAction != null ? hapticAction.action : null;
            if (!XRSettings.isDeviceActive || action == null || !action.enabled || action.controls.Count == 0) return;
            OpenXRInput.SendHapticImpulse(action, Mathf.Clamp01(intensity), vibrationSeconds,
                action.controls[0].device);
        }

        private sealed class HitDistanceComparer : System.Collections.Generic.IComparer<RaycastHit>
        {
            public static readonly HitDistanceComparer Instance = new HitDistanceComparer();
            public int Compare(RaycastHit left, RaycastHit right) => left.distance.CompareTo(right.distance);
        }
    }
}
