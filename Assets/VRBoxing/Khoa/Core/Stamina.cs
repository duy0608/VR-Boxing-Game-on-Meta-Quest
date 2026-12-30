using System;

namespace VRBoxing.Khoa
{
    // One reserve per boxer (both hands). Every committed swing costs energy, even on a miss.
    public sealed class Stamina
    {
        public const float Maximum = 100f, Jab = 20f, Hook = 25f, Uppercut = 30f;
        public const float RestDelay = 1.25f, Recovery = 16f, ReadyAgain = 40f;
        public float Value { get; private set; } = Maximum;
        public bool Exhausted { get; private set; }
        private float delay;
        public bool CanSpend(float cost) => !Exhausted && cost > 0 && Value >= cost;

        public bool TrySpend(float cost)
        {
            if (!CanSpend(cost)) return false;
            Value -= cost;
            delay = RestDelay;
            Exhausted = Value < Jab;
            return true;
        }

        public void Advance(float dt)
        {
            if (!(dt > 0f) || float.IsInfinity(dt)) return;
            float wait = Math.Min(delay, dt);
            delay -= wait;
            Value = Math.Min(Maximum, Value + (dt - wait) * Recovery);
            if (Value >= ReadyAgain) Exhausted = false;
        }

        public void Reset() => Sync(Maximum, false);

        internal void Sync(float value, bool exhausted)
        {
            delay = 0;
            Value = Math.Max(0f, Math.Min(Maximum, value));
            Exhausted = exhausted;
        }
    }
}
