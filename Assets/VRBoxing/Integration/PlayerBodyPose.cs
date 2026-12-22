using System.Collections.Generic;
using UnityEngine;
using VRBoxing.Duy;
using VRBoxing.Phung;

namespace VRBoxing.Integration
{
    // The first-person camera/controllers remain authoritative. Humanoid IK follows
    // the same targets as the gloves.
    internal sealed class PlayerBodyPose : MonoBehaviour
    {
        private PlayerTracking tracking;
        private Animator animator;
        private Transform leftHand, rightHand;
        private Quaternion leftWrist, rightWrist;
        private Vector3 leftShoulder, rightShoulder;
        private float leftReach, rightReach, eyeHeight, phase, stepWeight;
        private Quaternion facing;
        private Collider[] fittedColliders;
        private readonly List<SkinnedMeshRenderer> visibleParts = new List<SkinnedMeshRenderer>();
        private readonly List<Mesh> firstPersonMeshes = new List<Mesh>();
        internal bool FittedHitBoxes { get; private set; }

        internal bool Configure(PlayerTracking controls, Animator rig, SkinnedMeshRenderer[] parts)
        {
            tracking = controls;
            animator = rig;
            Transform head = rig.GetBoneTransform(HumanBodyBones.Head);
            leftHand = rig.GetBoneTransform(HumanBodyBones.LeftHand);
            rightHand = rig.GetBoneTransform(HumanBodyBones.RightHand);
            Transform leftFinger = rig.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
            Transform rightFinger = rig.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            Transform leftArm = rig.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            Transform rightArm = rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
            Transform leftElbow = rig.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            Transform rightElbow = rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
            if (head == null || leftHand == null || rightHand == null ||
                leftArm == null || rightArm == null || leftElbow == null || rightElbow == null)
            {
                Debug.LogError("Player humanoid is missing a required arm or head bone.", rig);
                return false;
            }

            eyeHeight = tracking.transform.InverseTransformPoint(head.position).y + .105f;
            leftShoulder = tracking.transform.InverseTransformPoint(leftArm.position) - Vector3.up * eyeHeight;
            rightShoulder = tracking.transform.InverseTransformPoint(rightArm.position) - Vector3.up * eyeHeight;
            leftReach = Vector3.Distance(leftArm.position, leftElbow.position) + Vector3.Distance(leftElbow.position, leftHand.position);
            rightReach = Vector3.Distance(rightArm.position, rightElbow.position) + Vector3.Distance(rightElbow.position, rightHand.position);
            leftWrist = WristOffset(leftHand, leftFinger, leftElbow);
            rightWrist = WristOffset(rightHand, rightFinger, rightElbow);
            facing = tracking.transform.rotation;

            OpponentHitBoxes.Bind(tracking.player.transform, animator, parts, Quaternion.identity);
            FittedHitBoxes = tracking.headHitBox.transform.parent == head &&
                tracking.bodyHitBox.transform.parent == animator.GetBoneTransform(HumanBodyBones.Chest);
            if (FittedHitBoxes) fittedColliders = GetComponentsInChildren<BoxCollider>();

            // Keep the neck opening behind the lens and the hands inside their gloves.
            var neck = rig.GetBoneTransform(HumanBodyBones.Neck) ?? head;
            foreach (var part in parts)
            {
                Mesh original = part.sharedMesh;
                if (original == null || !original.isReadable) continue;
                BoneWeight[] weights = original.boneWeights;
                if (weights.Length != original.vertexCount) continue;
                bool[] hidden = System.Array.ConvertAll(part.bones, bone => bone == null || bone.IsChildOf(neck));
                Mesh mesh = Instantiate(original);
                for (int sub = 0; sub < original.subMeshCount; sub++)
                {
                    int[] indices = original.GetTriangles(sub);
                    int kept = 0;
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        if (hidden[weights[indices[i]].boneIndex0] || hidden[weights[indices[i + 1]].boneIndex0] ||
                            hidden[weights[indices[i + 2]].boneIndex0]) continue;
                        for (int j = 0; j < 3; j++) indices[kept++] = indices[i + j];
                    }
                    mesh.SetTriangles(indices, 0, kept, sub, false);
                }
                BoxingModels.FitHands(mesh, part.bones, leftHand, rightHand);
                part.sharedMesh = mesh;
                part.updateWhenOffscreen = true;
                visibleParts.Add(part);
                firstPersonMeshes.Add(mesh);
            }
            tracking.BindBodyPose(this);
            Debug.Log("Player avatar ready: " + visibleParts.Count + " first-person meshes, fitted hitboxes: " + FittedHitBoxes);
            return true;
        }

        private Quaternion WristOffset(Transform hand, Transform finger, Transform elbow)
        {
            Vector3 forward = (finger != null ? finger.position - hand.position : hand.position - elbow.position).normalized;
            Vector3 up = Vector3.ProjectOnPlane(transform.up, forward);
            if (up.sqrMagnitude < .01f) up = Vector3.ProjectOnPlane(transform.forward, forward);
            return Quaternion.Inverse(Quaternion.LookRotation(forward, up)) * hand.rotation;
        }

        internal float ReachableAimDistance(Vector3 origin, Vector3 direction, Vector3 wristOffset, float side, float limit)
        {
            Vector3 shoulderOffset = side < 0f ? leftShoulder : rightShoulder;
            shoulderOffset.z += .21f;
            shoulderOffset.y += .10f * Mathf.Max(0f, tracking.head.forward.y);
            Vector3 shoulder = tracking.head.position + tracking.transform.rotation * shoulderOffset;
            float radius = (side < 0f ? leftReach : rightReach) * 1.04f;
            Vector3 relative = origin + wristOffset - shoulder;
            float projection = Vector3.Dot(relative, direction);
            float discriminant = projection * projection - relative.sqrMagnitude + radius * radius;
            return discriminant > 0f ? Mathf.Clamp(-projection + Mathf.Sqrt(discriminant), .05f, limit) : .05f;
        }

        internal void ConstrainHand(Transform anchor, float side, float reach)
        {
            Vector3 shoulderOffset = side < 0f ? leftShoulder : rightShoulder;
            shoulderOffset.z += .21f * reach;
            shoulderOffset.y += .10f * Mathf.Max(0f, tracking.head.forward.y) * reach;
            Vector3 shoulder = tracking.head.position + tracking.transform.rotation * shoulderOffset;
            Vector3 wrist = anchor.TransformPoint(new Vector3(0f, 0f, -.15f));
            float arm = (side < 0f ? leftReach : rightReach) * 1.04f;
            Vector3 fromShoulder = wrist - shoulder;
            anchor.position += Vector3.ClampMagnitude(fromShoulder, arm) - fromShoulder;
        }

        private void LateUpdate()
        {
            if (!tracking.isActiveAndEnabled || !tracking.HeadTracked) return;
            // Keep the sleeve inside the glove even at the IK extension limit.
            AlignWrist(leftHand, tracking.leftPunch.glove);
            AlignWrist(rightHand, tracking.rightPunch.glove);
        }

        private static void AlignWrist(Transform hand, Glove glove)
        {
            if (glove.ModelHitShape == null) return;
            Vector3 mount = glove.ModelHitShape.transform.TransformPoint(new Vector3(0f, 0f, -.105f));
            hand.position = Vector3.MoveTowards(hand.position, mount, .16f);
        }

        private void Update()
        {
            if (!tracking.isActiveAndEnabled) return; // The integrated smoke runner supplies its own hitbox targets.
            bool visible = tracking.HeadTracked;
            foreach (SkinnedMeshRenderer part in visibleParts) part.enabled = visible;
            if (fittedColliders != null)
                foreach (Collider collider in fittedColliders) if (collider != null) collider.enabled = visible;
            if (!visible) return;

            Vector3 forward = Vector3.ProjectOnPlane(tracking.head.forward, Vector3.up);
            if (forward.sqrMagnitude > .01f)
                facing = Quaternion.Slerp(facing, Quaternion.LookRotation(forward), 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            // Keep feet at the ring pivot while the head slips to one side.
            Vector3 floor = tracking.head.position - tracking.SlipOffset;
            floor.y = tracking.transform.position.y;
            transform.SetPositionAndRotation(floor, facing);
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (!tracking.isActiveAndEnabled || !tracking.HeadTracked) return;
            float delta = tracking.player.matchBridge.gameManager.Match.IsPaused ? 0f : Time.unscaledDeltaTime;
            float speed = tracking.PlanarVelocity.magnitude;
            phase = Mathf.Repeat(phase + speed * delta / .42f, 1f);
            stepWeight = Mathf.MoveTowards(stepWeight, Mathf.Clamp01(speed / .45f), delta * 7f);
            Vector3 leftFoot = animator.GetIKPosition(AvatarIKGoal.LeftFoot);
            Vector3 rightFoot = animator.GetIKPosition(AvatarIKGoal.RightFoot);
            float height = Mathf.Clamp(tracking.head.position.y - transform.position.y - eyeHeight, -.80f, .25f);
            float lean = tracking.PunchReach;
            animator.bodyPosition += Vector3.up * (height + .10f * Mathf.Max(0f, tracking.head.forward.y) * lean)
                + transform.forward * (.085f * lean - .12f - .13f * tracking.CrouchWeight);
            animator.bodyRotation = Quaternion.AngleAxis(4f * lean + 10f * tracking.CrouchWeight, transform.right)
                * animator.bodyRotation;

            if (Mathf.Abs(tracking.SlipAmount) > .0001f)
            {
                // The fitted head and chest hitboxes are children of these bones.
                // Shift the hips slightly, then lean the torso toward the camera.
                animator.bodyPosition += tracking.SlipOffset * .36f;
                animator.bodyRotation = Quaternion.AngleAxis(-11f * tracking.SlipAmount, tracking.transform.forward)
                    * animator.bodyRotation;
            }

            PlaceHand(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, leftHand, leftWrist, tracking.leftPunch.glove, -1f, tracking.LeftTracked);
            PlaceHand(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, rightHand, rightWrist, tracking.rightPunch.glove, 1f, tracking.RightTracked);

            PlaceFoot(AvatarIKGoal.LeftFoot, leftFoot, phase);
            PlaceFoot(AvatarIKGoal.RightFoot, rightFoot, Mathf.Repeat(phase + .5f, 1f));
        }

        private void PlaceHand(AvatarIKGoal goal, AvatarIKHint hint, Transform hand, Quaternion offset, Glove glove, float side, bool tracked)
        {
            animator.SetIKPositionWeight(goal, tracked ? 1f : 0f);
            animator.SetIKRotationWeight(goal, tracked ? 1f : 0f);
            animator.SetIKHintPositionWeight(hint, tracked ? .85f : 0f);
            if (!tracked) return;
            Transform model = glove.ModelHitShape != null ? glove.ModelHitShape.transform : glove.transform;
            Vector3 wrist = model.TransformPoint(new Vector3(0f, 0f, -.15f));
            Quaternion boneToGoal = Quaternion.Inverse(hand.rotation) * animator.GetIKRotation(goal);
            animator.SetIKPosition(goal, wrist);
            animator.SetIKRotation(goal, model.rotation * offset * boneToGoal);
            animator.SetIKHintPosition(hint, tracking.head.position + transform.rotation * new Vector3(side * .28f, -.44f, .08f));
        }

        private void PlaceFoot(AvatarIKGoal goal, Vector3 rest, float cycle)
        {
            Vector3 direction = tracking.PlanarVelocity.normalized;
            float swing = Mathf.Clamp01((cycle - .58f) / .42f);
            float stride = cycle < .58f ? .5f - cycle / .58f : Mathf.SmoothStep(-.5f, .5f, swing);
            float lift = Mathf.Sin(swing * Mathf.PI);
            animator.SetIKPositionWeight(goal, 1f);
            animator.SetIKRotationWeight(goal, 0f);
            animator.SetIKPosition(goal, rest + direction * (stride * .24f * stepWeight) + Vector3.up * (.065f * lift * lift * stepWeight));
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in firstPersonMeshes) Destroy(mesh);
        }
    }
}
