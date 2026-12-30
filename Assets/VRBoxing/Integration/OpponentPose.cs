using UnityEngine;
using VRBoxing.Duy;
using VRBoxing.Phung;

namespace VRBoxing.Integration
{
    [DefaultExecutionOrder(-250)]
    [DisallowMultipleComponent]
    internal sealed class OpponentPose : MonoBehaviour
    {
        private const float StrideLength = .42f;

        private Animator animator;
        private EnemyAI enemy;
        private BoxCollider leftGlove, rightGlove;
        private Transform head;
        private Quaternion neutralHead;
        private Vector3 stepDirection;
        private Vector3 leftPlant, rightPlant;
        private Quaternion leftPlantRotation, rightPlantRotation;
        private float stepPhase, stepWeight, handWeight, guardWeight, crouchWeight, breathTime;
        private float faceHeight, cheekWidth;
        private bool wasPlanting;

        public void Configure(Animator fighterAnimator, EnemyAI fighterAI, BoxCollider left, BoxCollider right,
            Transform headBone, Quaternion headFacing)
        {
            animator = fighterAnimator;
            enemy = fighterAI;
            leftGlove = left;
            rightGlove = right;
            head = headBone;
            neutralHead = headFacing;
            var headBox = headBone.GetComponentInChildren<HitBox>();
            Vector3 face = headBox != null ? headBox.transform.position : headBone.position + Vector3.up * .10f;
            faceHeight = fighterAI.transform.InverseTransformPoint(face).y;
            var bounds = headBox != null ? headBox.GetComponent<BoxCollider>() : null;
            cheekWidth = bounds != null ? Mathf.Clamp(bounds.bounds.extents.x + .035f, .115f, .195f) : .15f;
        }

        private void LateUpdate()
        {
            if (enemy.aiFighter.IsKnockedOut) return;
            // Preserve the impact clip while keeping the idle head aligned with the fighter.
            if (!enemy.IsReeling)
                head.rotation = Quaternion.Slerp(enemy.transform.rotation * neutralHead, head.rotation, .06f);
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (enemy.aiFighter.IsKnockedOut) return;
            float delta = enemy.IsPaused ? 0f : Time.unscaledDeltaTime;
            breathTime = Mathf.Repeat(breathTime + 3.6f * delta, 2f * Mathf.PI);
            bool cover = enemy.aiFighter.IsDefending || enemy.IsPunching ||
                enemy.CurrentState == EnemyAI.State.Crouch;
            guardWeight = Mathf.MoveTowards(guardWeight, cover ? 1f : 0f, (cover ? 8f : 4f) * delta);
            handWeight = Mathf.MoveTowards(handWeight, enemy.IsReeling ? 0f : 1f, 12f * delta);
            ApplyLowerBody(delta);
            PlaceHand(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, HandSide.Left, leftGlove);
            PlaceHand(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, HandSide.Right, rightGlove);
        }

        private void PlaceHand(AvatarIKGoal goal, AvatarIKHint elbow, HandSide hand, BoxCollider shape)
        {
            Transform glove = shape.transform;
            Transform root = enemy.transform;
            float side = hand == HandSide.Left ? -1f : 1f;
            float scale = enemy.BodyScale;
            bool attacking = enemy.IsPunching && enemy.AttackHand == hand;
            float reach = attacking ? enemy.PunchReach : 0f;
            float cover = Mathf.SmoothStep(0f, 1f, guardWeight);
            float recoil = enemy.aiFighter.GuardImpact * cover;
            Vector3 local = new Vector3(side * Mathf.Lerp(.245f, cheekWidth + .02f * crouchWeight, cover),
                Mathf.Lerp(faceHeight - .24f, faceHeight - .06f - .09f * crouchWeight, cover) - .44f * crouchWeight +
                Mathf.Sin(breathTime + side) * .017f +
                Mathf.Sin(stepPhase * Mathf.PI * 2f + side) * stepWeight * .021f,
                Mathf.Lerp(.35f, .32f, cover) + .09f * crouchWeight - .045f * recoil);
            Vector3 fist = root.TransformPoint(local * scale);
            if (attacking) fist = enemy.HandTarget(fist);
            if (enemy.Remote)
            {
                fist = enemy.RemoteHand(hand);
                reach = Mathf.InverseLerp(.35f,.80f,Vector3.Dot(fist-root.position,root.forward));
            }
            Quaternion gloveRotation = root.rotation * Quaternion.Euler(
                Mathf.Lerp(Mathf.Lerp(-58f, -50f, cover), 0f, reach),
                side * Mathf.Lerp(-16f, 0f, reach), side * 10f * (1f - reach));
            Quaternion wrist = gloveRotation * Quaternion.Inverse(glove.localRotation);
            Quaternion boneToGoal = Quaternion.Inverse(glove.parent.rotation) * animator.GetIKRotation(goal);
            Vector3 gloveCenterFromWrist = glove.localPosition + glove.localRotation *
                Vector3.Scale(glove.localScale, shape.center);
            animator.SetIKPositionWeight(goal, handWeight);
            animator.SetIKRotationWeight(goal, handWeight);
            animator.SetIKPosition(goal, fist - wrist * Vector3.Scale(glove.parent.lossyScale, gloveCenterFromWrist));
            animator.SetIKRotation(goal, wrist * boneToGoal);
            animator.SetIKHintPositionWeight(elbow, handWeight * .8f);
            animator.SetIKHintPosition(elbow, root.TransformPoint(new Vector3(side * Mathf.Lerp(.40f, .23f, cover * (1f - reach)),
                1.18f - .43f * crouchWeight - .12f * cover * (1f - reach), .10f + .20f * reach) * scale));
        }

        private void ApplyLowerBody(float delta)
        {
            Vector3 velocity = enemy.PlanarVelocity;
            float speed = velocity.magnitude;
            bool canStep = enemy.aiFighter.CanFight;
            if (canStep && speed > .01f)
            {
                stepDirection = Vector3.MoveTowards(stepDirection, velocity / speed, delta * 10f);
                stepPhase = Mathf.Repeat(stepPhase + speed * delta / StrideLength, 1f);
            }
            float targetWeight = canStep ? Mathf.Clamp01(speed / .38f) : 0f;
            stepWeight = Mathf.MoveTowards(stepWeight, targetWeight, delta * 6f);
            crouchWeight = Mathf.MoveTowards(crouchWeight, enemy.CrouchWeight, delta * 8f);

            Vector3 left = animator.GetIKPosition(AvatarIKGoal.LeftFoot);
            Vector3 right = animator.GetIKPosition(AvatarIKGoal.RightFoot);
            // A stationary crouch plants the feet. A moving crouch keeps the step cycle.
            float planted = crouchWeight * (1f - stepWeight);
            if (planted > 0f && !wasPlanting)
            {
                leftPlant = left;
                rightPlant = right;
                leftPlantRotation = animator.GetIKRotation(AvatarIKGoal.LeftFoot);
                rightPlantRotation = animator.GetIKRotation(AvatarIKGoal.RightFoot);
            }
            wasPlanting = planted > 0f;
            float strideWeight = stepWeight * (1f - planted);
            Transform root = enemy.transform;
            float breath = Mathf.Sin(breathTime) * .022f;
            float bob = Mathf.Sin(stepPhase * Mathf.PI * 4f) * strideWeight * .022f;
            float shift = Mathf.Sin(stepPhase * Mathf.PI * 2f) * strideWeight * .038f;
            float punchSide = enemy.AttackHand == HandSide.Left ? 1f : -1f;
            float punchTurn = (enemy.PunchReach * 22f - enemy.PunchChamber * 9f) * punchSide;
            animator.bodyPosition += (Vector3.up * (breath + bob - .43f * crouchWeight - .025f * guardWeight) +
                root.forward * (.085f * crouchWeight + .18f * enemy.PunchReach - .025f * enemy.aiFighter.GuardImpact) +
                root.right * shift) * enemy.BodyScale;
            if (enemy.Remote)
            {
                animator.bodyPosition += enemy.Lean * .45f;
                animator.bodyRotation = Quaternion.AngleAxis(-58f * Vector3.Dot(enemy.Lean,root.right),
                    root.forward) * animator.bodyRotation;
            }
            animator.bodyRotation = Quaternion.AngleAxis(punchTurn + Mathf.Sin(breathTime) * 2.2f, Vector3.up) *
                Quaternion.AngleAxis(11f * crouchWeight + 7f * enemy.PunchReach + 3f * guardWeight, root.right) *
                animator.bodyRotation;

            PlaceFoot(AvatarIKGoal.LeftFoot, left, stepPhase, strideWeight, planted, leftPlant, leftPlantRotation);
            PlaceFoot(AvatarIKGoal.RightFoot, right, Mathf.Repeat(stepPhase + .5f, 1f), strideWeight,
                planted, rightPlant, rightPlantRotation);
            PlaceKnee(AvatarIKHint.LeftKnee, left, -.12f, crouchWeight);
            PlaceKnee(AvatarIKHint.RightKnee, right, .12f, crouchWeight);
        }

        private void PlaceFoot(AvatarIKGoal foot, Vector3 resting, float phase, float strideWeight, float planted,
            Vector3 plantPosition, Quaternion plantRotation)
        {
            // During stance the foot travels backward relative to the moving body. It lifts on the return.
            const float stance = .58f;
            float swing = Mathf.Clamp01((phase - stance) / (1f - stance));
            float offset = phase < stance ? .5f - phase / stance : Mathf.SmoothStep(-.5f, .5f, swing);
            float lift = Mathf.Sin(swing * Mathf.PI);
            float weight = Mathf.Max(strideWeight, planted);
            animator.SetIKPositionWeight(foot, weight);
            animator.SetIKRotationWeight(foot, planted);
            if (weight <= 0f) return;
            Vector3 step = stepDirection * (offset * StrideLength * stance) + Vector3.up * (lift * lift * .065f);
            animator.SetIKPosition(foot, Vector3.Lerp(resting + step * (strideWeight / weight), plantPosition, planted / weight));
            if (planted > 0f) animator.SetIKRotation(foot, plantRotation);
        }

        private void PlaceKnee(AvatarIKHint knee, Vector3 foot, float outward, float weight)
        {
            animator.SetIKHintPositionWeight(knee, weight * .85f);
            if (weight <= 0f) return;
            Transform root = enemy.transform;
            Vector3 bend = root.right * outward + root.forward * .37f + Vector3.up * .43f;
            animator.SetIKHintPosition(knee, foot + bend * enemy.BodyScale);
        }
    }
}
