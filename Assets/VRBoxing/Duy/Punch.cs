using System;
using VRBoxing.Khoa;

namespace VRBoxing.Duy
{
    public enum HandSide { Left, Right }
    public enum StrikeKind { Punch, Hook, Uppercut }

    public sealed class Punch
    {
        public Guid PunchId { get; } = Guid.NewGuid();
        public HandSide Hand { get; }
        public float Speed { get; private set; }
        public float BaseDamage { get; private set; }
        public FighterBridge Attacker { get; }
        public Glove SourceGlove { get; }
        public StrikeKind Kind { get; }
        internal bool Connected { get; set; }
        public bool IsActive { get; private set; } = true;

        public Punch(HandSide hand, float speed, float baseDamage, FighterBridge attacker, Glove glove = null,
            StrikeKind kind = StrikeKind.Punch)
        {
            Hand = hand;
            Speed = speed;
            BaseDamage = baseDamage;
            Attacker = attacker;
            SourceGlove = glove;
            Kind = kind;
        }

        internal void RecordPeak(float speed, float baseDamage)
        {
            if (speed <= Speed) return;
            Speed = speed;
            BaseDamage = baseDamage;
        }

        internal void End() { IsActive = false; }
    }
}
