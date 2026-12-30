using System;
using System.Collections.Generic;

namespace VRBoxing.Khoa
{
    // Pure C#: can be checked without Unity, headset, or the other teammates' code.
    public sealed class MatchController
    {
        private MatchSettings settings;
        private float phaseTime;
        public MatchPhase Phase { get; private set; }
        public bool IsPaused { get; private set; }
        public bool CombatEnabled { get { return Phase == MatchPhase.Fighting && !IsPaused; } }
        public Round CurrentRound { get; private set; }
        public int TotalRounds { get { return settings.RoundCount; } }
        public Difficulty Difficulty { get { return settings.Difficulty; } }
        public float PlayerHealth { get; private set; }
        public float EnemyHealth { get; private set; }
        public float PlayerMaxHealth { get; private set; }
        public float EnemyMaxHealth { get; private set; }
        public int PlayerScore { get; private set; }
        public int EnemyScore { get; private set; }
        public MatchWinner Winner { get; private set; }
        public FinishReason FinishReason { get; private set; }
        public float TimeLeft
        {
            get { return Phase == MatchPhase.Fighting ? CurrentRound.TimeLeft : phaseTime; }
        }

        public event Action Changed;
        public event Action MatchReset;
        public event Action RoundReset;
        public event Action<MatchPhase> PhaseChanged;
        public event Action<int> RoundStarted;
        public event Action<int> RoundEnded;
        public event Action MatchFinished;

        public MatchController(MatchSettings initialSettings)
        {
            if (initialSettings == null) throw new ArgumentNullException("initialSettings");
            initialSettings.Validate();
            settings = initialSettings.Copy();
            Phase = MatchPhase.Menu;
            ResetValues();
        }

        public void StartMatch(MatchSettings newSettings)
        {
            if (newSettings == null) throw new ArgumentNullException("newSettings");
            if (Phase != MatchPhase.Menu && Phase != MatchPhase.Finished) return;
            newSettings.Validate();
            settings = newSettings.Copy();
            ResetValues();
            if (MatchReset != null) MatchReset();
            BeginCountdown();
            Tick(0f); // A zero-second countdown starts combat immediately.
        }

        // The PvP server owns timers and damage. Never advance the local clock in parallel.
        internal void ImportArena(int phase, int round, float remaining, int hp, int enemy,
            int score, int enemyScore)
        {
            if (round < CurrentRound.Number || round > 3 || phase < 1 || phase > 4 ||
                Phase == MatchPhase.Finished || Phase == MatchPhase.Menu) return;
            MatchPhase next = (MatchPhase)phase;
            bool newRound = round != CurrentRound.Number;
            bool enteringFight = next == MatchPhase.Fighting && Phase != next;
            bool ending = Phase == MatchPhase.Fighting && next != MatchPhase.Fighting;
            if (newRound)
            {
                CurrentRound = new Round(round, settings.RoundSeconds);
                RoundReset?.Invoke();
            }
            PlayerHealth = Math.Max(0, Math.Min(100, hp));
            EnemyHealth = Math.Max(0, Math.Min(100, enemy));
            PlayerScore = Math.Max(0, score);
            EnemyScore = Math.Max(0, enemyScore);
            phaseTime = Math.Max(0, remaining);
            if (next == MatchPhase.Fighting || ending)
                CurrentRound.Tick(Math.Max(0f, CurrentRound.TimeLeft - (ending ? 0f : phaseTime)));
            if (ending) RoundEnded?.Invoke(round);
            if (next == MatchPhase.Finished)
            {
                bool ko = hp <= 0 || enemy <= 0;
                int result = ko ? hp.CompareTo(enemy) : PlayerScore.CompareTo(EnemyScore);
                Finish(result == 0 ? MatchWinner.Draw : result > 0 ? MatchWinner.Player : MatchWinner.Enemy,
                    !ko ? FinishReason.Points : result == 0 ? FinishReason.DoubleKnockout : FinishReason.Knockout);
                return;
            }
            // One bell per transition, even though health and clock arrive at 30 Hz.
            if (Phase != next) SetPhase(next);
            else Notify();
            if (enteringFight) RoundStarted?.Invoke(round);
        }

        public void Replay() { StartMatch(settings); }

        public void ReturnToMenu()
        {
            IsPaused = false;
            ResetValues();
            SetPhase(MatchPhase.Menu);
        }

        public void SetPaused(bool paused)
        {
            if (Phase == MatchPhase.Menu || Phase == MatchPhase.Finished) return;
            if (IsPaused == paused) return;
            IsPaused = paused;
            Notify();
        }

        public void Tick(float deltaTime)
        {
            MatchSettings.NonNegative(deltaTime, "deltaTime");
            if (IsPaused || Phase == MatchPhase.Menu || Phase == MatchPhase.Finished) return;
            float remaining = deltaTime;
            // Maximum 12 rounds => fewer than 40 phase transitions in one Tick.
            for (int transitions = 0; transitions < 64; transitions++)
            {
                if (IsPaused || Phase == MatchPhase.Menu || Phase == MatchPhase.Finished) break;
                if (Phase == MatchPhase.Fighting)
                {
                    remaining -= CurrentRound.Tick(remaining);
                    if (!CurrentRound.IsFinished) break;
                    if (RoundEnded != null) RoundEnded(CurrentRound.Number);
                    if (CurrentRound.Number >= settings.RoundCount)
                    {
                        Finish(PlayerScore == EnemyScore ? MatchWinner.Draw :
                            (PlayerScore > EnemyScore ? MatchWinner.Player : MatchWinner.Enemy),
                            FinishReason.Points);
                        break;
                    }
                    phaseTime = settings.RestSeconds;
                    SetPhase(MatchPhase.Rest);
                }
                else
                {
                    float consumed = Math.Min(remaining, phaseTime);
                    remaining -= consumed;
                    phaseTime = Math.Max(0f, phaseTime - consumed);
                    if (phaseTime > 0f) break;
                    if (Phase == MatchPhase.Countdown)
                    {
                        SetPhase(MatchPhase.Fighting);
                        if (RoundStarted != null) RoundStarted(CurrentRound.Number);
                    }
                    else if (Phase == MatchPhase.Rest)
                    {
                        CurrentRound = new Round(CurrentRound.Number + 1, settings.RoundSeconds);
                        if (settings.ResetHealthBetweenRounds)
                        {
                            PlayerHealth = PlayerMaxHealth;
                            EnemyHealth = EnemyMaxHealth;
                            RoundReset?.Invoke();
                        }
                        BeginCountdown();
                    }
                }
                if (remaining <= 0f && TimeLeft > 0f) break;
            }
            Notify();
        }

        // All hits from one frame are applied before deciding KO, including mutual KO.
        public void ApplyCombatFrame(IList<CombatUpdate> updates)
        {
            if (!CombatEnabled || updates == null || updates.Count == 0) return;
            // Validate the entire batch before changing any state.
            for (int i = 0; i < updates.Count; i++)
            {
                CombatUpdate u = updates[i];
                new CombatUpdate(u.Target, u.CurrentHealth, u.MaxHealth, u.AttackerPoints);
            }
            for (int i = 0; i < updates.Count; i++)
            {
                CombatUpdate u = updates[i];
                if (u.Target == FighterSide.Player)
                {
                    PlayerMaxHealth = u.MaxHealth;
                    PlayerHealth = Math.Min(u.CurrentHealth, u.MaxHealth);
                    EnemyScore = SafeAdd(EnemyScore, u.AttackerPoints);
                }
                else
                {
                    EnemyMaxHealth = u.MaxHealth;
                    EnemyHealth = Math.Min(u.CurrentHealth, u.MaxHealth);
                    PlayerScore = SafeAdd(PlayerScore, u.AttackerPoints);
                }
            }
            if (PlayerHealth <= 0f || EnemyHealth <= 0f)
            {
                if (RoundEnded != null) RoundEnded(CurrentRound.Number);
                if (PlayerHealth <= 0f && EnemyHealth <= 0f)
                    Finish(MatchWinner.Draw, FinishReason.DoubleKnockout);
                else
                    Finish(EnemyHealth <= 0f ? MatchWinner.Player : MatchWinner.Enemy,
                        FinishReason.Knockout);
            }
            else Notify();
        }

        private static int SafeAdd(int current, int added)
        {
            return (int)Math.Min(int.MaxValue, (long)current + added);
        }

        private void ResetValues()
        {
            CurrentRound = new Round(1, settings.RoundSeconds);
            PlayerMaxHealth = PlayerHealth = settings.PlayerMaxHealth;
            EnemyMaxHealth = EnemyHealth = settings.EnemyMaxHealth;
            PlayerScore = EnemyScore = 0;
            Winner = MatchWinner.None;
            FinishReason = FinishReason.None;
            phaseTime = 0f;
            IsPaused = false;
        }

        private void BeginCountdown()
        {
            phaseTime = settings.CountdownSeconds;
            SetPhase(MatchPhase.Countdown);
        }

        private void Finish(MatchWinner winner, FinishReason reason)
        {
            Winner = winner;
            FinishReason = reason;
            IsPaused = false;
            phaseTime = 0f;
            SetPhase(MatchPhase.Finished);
            if (MatchFinished != null) MatchFinished();
        }

        private void SetPhase(MatchPhase phase)
        {
            Phase = phase;
            if (PhaseChanged != null) PhaseChanged(phase);
            Notify();
        }

        private void Notify() { if (Changed != null) Changed(); }
    }
}
