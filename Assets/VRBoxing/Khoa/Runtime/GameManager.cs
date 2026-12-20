using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using VRBoxing.Khoa.Storage;

namespace VRBoxing.Khoa
{
    [DefaultExecutionOrder(1000)]
    [DisallowMultipleComponent]
    public sealed class GameManager : MonoBehaviour
    {
        public MatchSettings settings = new MatchSettings();
        public UnityEvent onMatchStarted = new UnityEvent();
        public UnityEvent<int> onRoundStarted = new UnityEvent<int>();
        public UnityEvent<int> onRoundEnded = new UnityEvent<int>();
        public UnityEvent onMatchFinished = new UnityEvent();

        private readonly List<CombatUpdate> pending = new List<CombatUpdate>(16);
        private bool lastCombatEnabled;
        private bool insideCombatBatch;
        private const string BestScoreKey = "VRBoxing.Khoa.BestScore";
        public MatchController Match { get; private set; }
        internal MatchRecorder Records { get; private set; }
        public int BestScore { get; private set; }
        public bool CombatEnabled { get { return Match != null && Match.CombatEnabled; } }

        internal event Action<VRBoxing.Phung.Fighter, float> Impact;
        internal event Action<VRBoxing.Duy.Punch> Swing;
        internal void NotifySwing(VRBoxing.Duy.Punch punch) => Swing?.Invoke(punch);
        internal void NotifyImpact(VRBoxing.Phung.Fighter target, float damage) => Impact?.Invoke(target, damage);
        public event Action StateChanged;
        public event Action MatchStarted;
        public event Action RoundReset;
        public event Action<MatchPhase> PhaseChanged;
        public event Action<bool> CombatEnabledChanged;

        private void Awake() { Initialize(); }

        public void Initialize()
        {
            if (Match != null) return;
            try { Match = new MatchController(settings); }
            catch (ArgumentException exception)
            {
                Debug.LogError("Invalid match settings. Using defaults. " + exception.Message, this);
                settings = new MatchSettings();
                Match = new MatchController(settings);
            }
            var file = System.IO.Path.Combine(Application.persistentDataPath, "Ximi", "VRBoxing_Ximi.db");
            Records = new MatchRecorder(Match, new MatchDatabase(file),
                e => Debug.LogWarning("VR Boxing – SQLite: " + e.Message, this));
            BestScore = Mathf.Max(0, PlayerPrefs.GetInt(BestScoreKey, 0));
            Match.Changed += PublishState;
            Match.MatchReset += HandleReset;
            Match.RoundReset += HandleRoundReset;
            Match.PhaseChanged += HandlePhase;
            Match.RoundStarted += HandleRoundStarted;
            Match.RoundEnded += HandleRoundEnded;
            Match.MatchFinished += HandleFinished;
        }

        private void LateUpdate()
        {
            // Fighters should report from FixedUpdate/Update (or LateUpdate before order 1000).
            // Evaluate the whole batch before advancing the match timer.
            FlushCombat();
            Match.Tick(Time.unscaledDeltaTime);
        }

        public void StartMatch()
        {
            Initialize();
            if (Match.Phase != MatchPhase.Menu && Match.Phase != MatchPhase.Finished) return;
            pending.Clear();
            Match.StartMatch(settings);
        }

        public void Replay() { StartMatch(); }

        public void ReturnToMenu()
        {
            Initialize();
            pending.Clear();
            Match.ReturnToMenu();
        }

        public void SetDifficulty(int difficulty)
        {
            if (Match.Phase != MatchPhase.Menu || difficulty < 0 || difficulty > 2) return;
            settings.Difficulty = (Difficulty)difficulty;
            PublishState();
        }

        public void TogglePause() { SetPaused(!Match.IsPaused); }
        public void SetPaused(bool paused)
        {
            // Finish the current combat transaction before pausing, rather than dropping it.
            FlushCombat();
            Match.SetPaused(paused);
        }

        // Call with the target's authoritative health, AFTER Phung's damage calculation.
        public void ReportResolvedHit(FighterSide target, float health, float maxHealth,
            int attackerPoints = 0)
        {
            if (!CombatEnabled || insideCombatBatch) return;
            pending.Add(new CombatUpdate(target, health, maxHealth, attackerPoints));
        }

        public void ReportHealth(FighterSide target, float health, float maxHealth)
        {
            ReportResolvedHit(target, health, maxHealth, 0);
        }

        private void FlushCombat()
        {
            if (insideCombatBatch || pending.Count == 0) return;
            insideCombatBatch = true;
            try { Match.ApplyCombatFrame(pending); }
            finally { pending.Clear(); insideCombatBatch = false; }
        }

        private void HandleReset()
        {
            onMatchStarted.Invoke();
            if (MatchStarted != null) MatchStarted();
        }

        private void HandlePhase(MatchPhase phase)
        {
            if (PhaseChanged != null) PhaseChanged(phase);
        }

        private void HandleRoundReset() { RoundReset?.Invoke(); }

        private void HandleRoundStarted(int round) { onRoundStarted.Invoke(round); }
        private void HandleRoundEnded(int round) { onRoundEnded.Invoke(round); }

        private void HandleFinished()
        {
            if (Match.PlayerScore > BestScore)
            {
                BestScore = Match.PlayerScore;
                PlayerPrefs.SetInt(BestScoreKey, BestScore);
                PlayerPrefs.Save();
            }
            onMatchFinished.Invoke();
            PublishState();
        }

        private void PublishState()
        {
            bool enabledNow = CombatEnabled;
            if (lastCombatEnabled != enabledNow)
            {
                lastCombatEnabled = enabledNow;
                if (CombatEnabledChanged != null) CombatEnabledChanged(enabledNow);
            }
            if (StateChanged != null) StateChanged();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && Match != null) SetPaused(true);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && Match != null) SetPaused(true);
        }

        private void OnDisable()
        {
            if (Match != null) SetPaused(true);
        }

        private void OnDestroy()
        {
            if (Match == null) return;
            Records?.Dispose();
            Match.Changed -= PublishState;
            Match.MatchReset -= HandleReset;
            Match.RoundReset -= HandleRoundReset;
            Match.PhaseChanged -= HandlePhase;
            Match.RoundStarted -= HandleRoundStarted;
            Match.RoundEnded -= HandleRoundEnded;
            Match.MatchFinished -= HandleFinished;
        }
    }
}
