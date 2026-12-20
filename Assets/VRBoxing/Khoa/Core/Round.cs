using System;

namespace VRBoxing.Khoa
{
    public sealed class Round
    {
        public int Number { get; private set; }
        public float Duration { get; private set; }
        public float TimeLeft { get; private set; }
        public bool IsFinished { get { return TimeLeft <= 0f; } }

        public Round(int number, float duration)
        {
            if (number < 1) throw new ArgumentOutOfRangeException("number");
            MatchSettings.Positive(duration, "duration");
            Number = number;
            Duration = TimeLeft = duration;
        }

        // Return consumed time so a long frame can cross phase boundaries correctly.
        public float Tick(float deltaTime)
        {
            MatchSettings.NonNegative(deltaTime, "deltaTime");
            float consumed = Math.Min(deltaTime, TimeLeft);
            TimeLeft = Math.Max(0f, TimeLeft - consumed);
            return consumed;
        }
    }
}
