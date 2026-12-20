using System;
using System.Collections.Generic;
using UnityEngine;
using VRBoxing.Phung;

namespace VRBoxing.Integration
{
    internal static class OpponentHitBoxes
    {
        public static Quaternion Bind(Transform anatomy, Animator animator, SkinnedMeshRenderer[] renderers,
            Quaternion neutralHead)
        {
            HitBox head = null;
            HitBox body = null;
            foreach (Transform child in anatomy)
            {
                if (!child.TryGetComponent(out HitBox hitBox)) continue;
                if (hitBox.zone == HitZone.Head) head = hitBox;
                else body = hitBox;
            }
            if (head == null || body == null) return neutralHead;

            Transform headBone = animator.GetBoneTransform(HumanBodyBones.Head);
            Transform spineBone = animator.GetBoneTransform(HumanBodyBones.Spine);
            Transform chestBone = animator.GetBoneTransform(HumanBodyBones.Chest);
            Transform hipBone = animator.GetBoneTransform(HumanBodyBones.Hips);
            if (headBone == null || spineBone == null || chestBone == null) return neutralHead;

            var headFit = new Region(headBone, "Head");
            var abdomenFit = new Region(spineBone, "Hips", "Spine");
            var chestFit = new Region(chestBone, "Spine1", "Spine2");
            var neckFit = new Region(animator.GetBoneTransform(HumanBodyBones.Neck), "Neck");
            var limbs = new[]
            {
                HumanBodyBones.LeftShoulder, HumanBodyBones.RightShoulder,
                HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm,
                HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm,
                HumanBodyBones.Hips,
                HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg,
                HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg,
                HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot,
                HumanBodyBones.LeftToes, HumanBodyBones.RightToes
            };
            var limbFits = Array.ConvertAll(limbs, bone => new Region(animator.GetBoneTransform(bone)));
            var headProfile = new List<Vector3>();
            foreach (SkinnedMeshRenderer renderer in renderers)
            {
                Mesh mesh = renderer.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                Vector3[] vertices = mesh.vertices;
                BoneWeight[] weights = mesh.boneWeights;
                Matrix4x4[] bindPoses = mesh.bindposes;
                Transform[] bones = renderer.bones;
                if (vertices.Length != weights.Length || bones.Length != bindPoses.Length) continue;
                int headIndex = Array.IndexOf(bones, headBone);
                int abdomenIndex = Array.IndexOf(bones, spineBone);
                int chestIndex = Array.IndexOf(bones, chestBone);
                int hipIndex = Array.IndexOf(bones, hipBone);
                int neckIndex = neckFit.Bone == null ? -1 : Array.IndexOf(bones, neckFit.Bone);
                // Fit the actual rig's waist rather than assuming X Bot's torso proportions.
                float beltHeight = hipIndex >= 0 ? bindPoses[hipIndex].inverse.MultiplyPoint3x4(Vector3.zero).y - .025f : mesh.bounds.center.y;
                int[] limbIndices = Array.ConvertAll(limbFits, region => region.Bone == null ? -1 : Array.IndexOf(bones, region.Bone));

                // Some skins weight the toe tips to end bones outside the humanoid mapping.
                int[] partByBone = new int[bones.Length];
                for (int i = 0; i < bones.Length; i++)
                {
                    partByBone[i] = Array.IndexOf(limbIndices, i);
                    if (partByBone[i] >= 0 || bones[i] == null) continue;
                    for (int j = limbFits.Length - 1; j >= 0; j--)
                    {
                        if (limbs[j] is not (HumanBodyBones.LeftFoot or HumanBodyBones.RightFoot or
                            HumanBodyBones.LeftToes or HumanBodyBones.RightToes)) continue;
                        if (limbIndices[j] < 0 || !bones[i].IsChildOf(limbFits[j].Bone)) continue;
                        partByBone[i] = j;
                        break;
                    }
                }

                for (int i = 0; i < vertices.Length; i++)
                {
                    int bone = weights[i].boneIndex0; // Unity lists the strongest influence first.
                    if (bone < 0 || bone >= bones.Length || bones[bone] == null) continue;
                    string name = bones[bone].name;
                    if (headIndex >= 0 && headFit.Includes(name))
                    {
                        Vector3 point = bindPoses[headIndex].MultiplyPoint3x4(vertices[i]);
                        headFit.Add(point);
                        headProfile.Add(neutralHead * point);
                    }
                    else if (neckIndex >= 0 && neckFit.Includes(name))
                        neckFit.Add(bindPoses[neckIndex].MultiplyPoint3x4(vertices[i]));
                    else if (chestIndex >= 0 && chestFit.Includes(name))
                        chestFit.Add(bindPoses[chestIndex].MultiplyPoint3x4(vertices[i]));
                    else if (abdomenIndex >= 0 && abdomenFit.Includes(name) && (bone != hipIndex || vertices[i].y >= beltHeight))
                        abdomenFit.Add(bindPoses[abdomenIndex].MultiplyPoint3x4(vertices[i]));
                    else
                    {
                        int limb = partByBone[bone];
                        if (limb >= 0 && limbIndices[limb] >= 0) limbFits[limb].Add(bindPoses[limbIndices[limb]].MultiplyPoint3x4(vertices[i]));
                    }
                }
            }

            if (!headFit.HasBounds || !abdomenFit.HasBounds || !chestFit.HasBounds)
            {
                Debug.LogWarning("Humanoid hitboxes could not be fitted to all three mesh regions.", animator);
                return neutralHead;
            }

            headFit.Apply(head, 3);
            chestFit.Apply(body, 3);
            var abdomenObject = new GameObject("AbdomenHitBox") { layer = body.gameObject.layer };
            HitBox abdomen = abdomenObject.AddComponent<HitBox>();
            abdomen.owner = body.owner;
            abdomen.zone = HitZone.Abdomen;
            abdomenFit.Apply(abdomen, 2);
            if (neckFit.HasBounds)
            {
                HitBox neck = new GameObject("NeckHitBox") { layer = body.gameObject.layer }.AddComponent<HitBox>();
                neck.owner = body.owner;
                neck.zone = HitZone.Neck;
                neckFit.Apply(neck);
            }
            for (int i = 0; i < limbFits.Length; i++)
            {
                Region fit = limbFits[i];
                if (!fit.HasBounds) continue;
                var part = new GameObject(limbs[i] + "HitBox") { layer = body.gameObject.layer };
                HitBox hitBox = part.AddComponent<HitBox>();
                hitBox.owner = body.owner;
                hitBox.zone = limbs[i] switch
                {
                    HumanBodyBones.LeftShoulder or HumanBodyBones.RightShoulder or
                    HumanBodyBones.LeftUpperArm or HumanBodyBones.RightUpperArm => HitZone.UpperArm,
                    HumanBodyBones.LeftLowerArm or HumanBodyBones.RightLowerArm => HitZone.Forearm,
                    HumanBodyBones.Hips => HitZone.Pelvis,
                    HumanBodyBones.LeftUpperLeg or HumanBodyBones.RightUpperLeg => HitZone.Thigh,
                    HumanBodyBones.LeftLowerLeg or HumanBodyBones.RightLowerLeg => HitZone.Shin,
                    _ => HitZone.Foot
                };
                fit.Apply(hitBox, hitBox.zone is HitZone.UpperArm or HitZone.Forearm ? 3 : 5);
            }
            return HeadUpright(headProfile, neutralHead);
        }

        private static Quaternion HeadUpright(List<Vector3> profile, Quaternion neutral)
        {
            // The authored bind pose has some roll. Align crown and chin from the mesh silhouette.
            Bounds silhouette = new Bounds(profile[0], Vector3.zero);
            foreach (Vector3 point in profile) silhouette.Encapsulate(point);
            Bounds lower = default, upper = default;
            bool hasLower = false, hasUpper = false;
            foreach (Vector3 point in profile)
            {
                float height = Mathf.InverseLerp(silhouette.min.y, silhouette.max.y, point.y);
                if (height >= .12f && height < .32f)
                {
                    if (hasLower) lower.Encapsulate(point);
                    else { lower = new Bounds(point, Vector3.zero); hasLower = true; }
                }
                else if (height > .72f && height <= .91f)
                {
                    if (hasUpper) upper.Encapsulate(point);
                    else { upper = new Bounds(point, Vector3.zero); hasUpper = true; }
                }
            }
            if (!hasLower || !hasUpper) return neutral;
            Vector3 axis = Vector3.ProjectOnPlane(upper.center - lower.center, Vector3.forward);
            float correction = Vector3.SignedAngle(axis, Vector3.up, Vector3.forward);
            return Quaternion.AngleAxis(Mathf.Clamp(correction, -18f, 18f), Vector3.forward) * neutral;
        }

        private sealed class Region
        {
            private readonly Transform bone;
            private readonly string[] boneNames;
            private Bounds bounds;
            private readonly List<Vector3> points = new List<Vector3>();

            public bool HasBounds { get; private set; }
            public Transform Bone => bone;

            public Region(Transform bone, params string[] boneNames)
            {
                this.bone = bone;
                this.boneNames = boneNames;
            }

            public bool Includes(string name)
            {
                int separator = Math.Max(name.LastIndexOf(':'), name.LastIndexOf('_'));
                foreach (string boneName in boneNames)
                    if (name.Length - separator - 1 == boneName.Length &&
                        string.CompareOrdinal(name, separator + 1, boneName, 0, boneName.Length) == 0) return true;
                return false;
            }

            public void Add(Vector3 local)
            {
                points.Add(local);
                if (HasBounds) bounds.Encapsulate(local);
                else
                {
                    bounds = new Bounds(local, Vector3.zero);
                    HasBounds = true;
                }
            }

            public void Apply(HitBox hitBox, int slices = 1)
            {
                if (hitBox.TryGetComponent(out Collider previous))
                {
                    previous.enabled = false;
                    UnityEngine.Object.Destroy(previous);
                }
                hitBox.transform.SetParent(bone, false);
                hitBox.transform.SetLocalPositionAndRotation(bounds.center, Quaternion.identity);
                hitBox.transform.localScale = Vector3.one;
                // Slice the broad regions along their longest local axis. Each
                // cross-section uses the mesh's own silhouette instead of one
                // large box enclosing the jaw, waist and shoulders' empty corners.
                int axis = bounds.size.x > bounds.size.y ? 0 : 1;
                if (bounds.size.z > bounds.size[axis]) axis = 2;
                float width = bounds.size[axis] / slices;
                for (int i = 0; i < slices; i++)
                {
                    float lo = bounds.min[axis] + i * width;
                    float hi = lo + width;
                    Bounds section = default;
                    bool found = false;
                    foreach (Vector3 p in points)
                    {
                        if (p[axis] < lo - width * .15f || p[axis] > hi + width * .15f) continue;
                        if (found) section.Encapsulate(p);
                        else { section = new Bounds(p, Vector3.zero); found = true; }
                    }
                    if (!found) section = bounds;
                    Vector3 min = section.min, max = section.max;
                    min[axis] = lo; max[axis] = hi;
                    BoxCollider collider = hitBox.gameObject.AddComponent<BoxCollider>();
                    collider.isTrigger = true;
                    collider.center = (min + max) * .5f - bounds.center;
                    collider.size = Vector3.Max(max - min, Vector3.one * .002f);
                }
            }
        }
    }
}
