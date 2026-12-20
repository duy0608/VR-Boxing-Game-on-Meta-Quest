using UnityEngine;
using VRBoxing.Duy;

namespace VRBoxing.Phung
{
    public enum HitZone { Body, Head, Neck, Abdomen, Pelvis, UpperArm, Forearm, Glove, Thigh, Shin, Foot }

    [DisallowMultipleComponent]
    public sealed class HitBox : MonoBehaviour
    {
        public Fighter owner;
        public HitZone zone;
        // Both rigs use the same scale. Body (chest) is the reference hit.
        public float DamageMultiplier => zone switch
        {
            HitZone.Head => 1.4f,
            HitZone.Neck => 1.1f,
            HitZone.Body => 1f,
            HitZone.Abdomen => .9f,
            HitZone.Pelvis => .7f,
            HitZone.UpperArm => .6f,
            HitZone.Thigh => .5f,
            HitZone.Forearm => .4f,
            HitZone.Glove or HitZone.Shin => .3f,
            HitZone.Foot => .15f,
            _ => throw new System.ArgumentOutOfRangeException(nameof(zone))
        };

        internal bool guardSurface => zone is HitZone.Forearm or HitZone.Glove;

        public bool CanReceive(Punch punch) =>
            isActiveAndEnabled && owner != null && owner.CanReceive(punch);

        public bool OnHit(Punch punch)
        {
            if (!CanReceive(punch) || !owner.TryApplyHit(punch, zone, DamageMultiplier, guardSurface)) return false;
            if (punch.SourceGlove != null)
                punch.SourceGlove.TriggerHaptic(Mathf.Lerp(.3f, .85f, Mathf.InverseLerp(1.5f, 6f, punch.Speed)));
            return true;
        }
    }
}
