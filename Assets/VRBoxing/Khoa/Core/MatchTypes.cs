using System;

namespace VRBoxing.Khoa
{
    public enum MatchPhase { Menu, Countdown, Fighting, Rest, Finished }
    public enum FighterSide { Player, Enemy }
    public enum Difficulty { Easy, Normal, Hard }
    public enum MatchWinner { None, Player, Enemy, Draw }
    public enum FinishReason { None, Points, Knockout, DoubleKnockout }

    [Serializable]
    public sealed class MatchSettings
    {
        public int RoundCount = 3;
        public float RoundSeconds = 60f;
        public float CountdownSeconds = 3f;
        public float RestSeconds = 15f;
        public float PlayerMaxHealth = 100f;
        public float EnemyMaxHealth = 100f;
        public bool ResetHealthBetweenRounds;
        public Difficulty Difficulty = Difficulty.Normal;

        public MatchSettings Copy()
        {
            return (MatchSettings)MemberwiseClone();
        }

        public void Validate()
        {
            if (RoundCount < 1 || RoundCount > 12)
                throw new ArgumentOutOfRangeException("RoundCount", "Use 1 to 12 rounds.");
            Positive(RoundSeconds, "RoundSeconds");
            NonNegative(CountdownSeconds, "CountdownSeconds");
            NonNegative(RestSeconds, "RestSeconds");
            Positive(PlayerMaxHealth, "PlayerMaxHealth");
            Positive(EnemyMaxHealth, "EnemyMaxHealth");
            if (!Enum.IsDefined(typeof(Difficulty), Difficulty))
                throw new ArgumentOutOfRangeException("Difficulty");
        }

        internal static void NonNegative(float value, string name)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
                throw new ArgumentOutOfRangeException(name);
        }

        internal static void Positive(float value, string name)
        {
            NonNegative(value, name);
            if (value <= 0f) throw new ArgumentOutOfRangeException(name);
        }
    }

    // The combat system supplies health AFTER damage/blocking has been resolved.
    // This module never decides punch damage or owns the fighter's real health.
    public struct CombatUpdate
    {
        public FighterSide Target;
        public float CurrentHealth;
        public float MaxHealth;
        public int AttackerPoints;

        public CombatUpdate(FighterSide target, float currentHealth, float maxHealth,
            int attackerPoints = 0)
        {
            if (!Enum.IsDefined(typeof(FighterSide), target))
                throw new ArgumentOutOfRangeException("target");
            MatchSettings.NonNegative(currentHealth, "currentHealth");
            MatchSettings.Positive(maxHealth, "maxHealth");
            if (attackerPoints < 0) throw new ArgumentOutOfRangeException("attackerPoints");
            Target = target;
            CurrentHealth = Math.Min(currentHealth, maxHealth);
            MaxHealth = maxHealth;
            AttackerPoints = attackerPoints;
        }
    }
}
