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
        public readonly Stamina Blue = new Stamina(), Red = new Stamina();
        internal OnlineMatch Online { get; private set; }
        internal bool InDuel => Online != null && Online.InMatch;
        private static float Cost(VRBoxing.Duy.StrikeKind kind) =>
            kind == VRBoxing.Duy.StrikeKind.Hook ? Stamina.Hook :
            kind == VRBoxing.Duy.StrikeKind.Uppercut ? Stamina.Uppercut : Stamina.Jab;

        internal bool CommitSwing(VRBoxing.Duy.Punch punch)
        {
            if (!CombatEnabled) return false;
            var bar = punch.Attacker.side == FighterSide.Player ? Blue : Red;
            if (!bar.TrySpend(Cost(punch.Kind))) return false;
            if (InDuel) Online.Strike(punch);
            Swing?.Invoke(punch);
            return true;
        }
        public bool CombatEnabled { get { return Match != null && Match.CombatEnabled; } }

        internal event Action<VRBoxing.Phung.Fighter, float> Impact;
        internal event Action<VRBoxing.Duy.Punch> Swing;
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
            Online = new OnlineMatch(this);
            var file = System.IO.Path.Combine(Application.persistentDataPath, "Ximi", "VRBoxing_Ximi.db");
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            // Changing the Unity product name moves persistentDataPath. Keep existing local
            // match history in its original SQLite file, including any transaction sidecars.
            var parent = System.IO.Directory.GetParent(Application.persistentDataPath);
            if (parent != null && !System.IO.File.Exists(file))
            {
                var previous = System.IO.Path.Combine(parent.FullName, "Khoa-VR-Boxing", "Ximi", "VRBoxing_Ximi.db");
                if (System.IO.File.Exists(previous)) file = previous;
            }
#endif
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

        private void Update() => Online?.Pump();

        private void LateUpdate()
        {
            // Fighters should report from FixedUpdate/Update (or LateUpdate before order 1000).
            // Evaluate the whole batch before advancing the match timer.
            if (InDuel) { Online.LateTick(); return; }
            FlushCombat();
            if (CombatEnabled)
            {
                Blue.Advance(Time.unscaledDeltaTime);
                Red.Advance(Time.unscaledDeltaTime);
            }
            Match.Tick(Time.unscaledDeltaTime);
        }

        internal void StartDuel()
        {
            pending.Clear();
            // No local score or SQLite entry is armed for a remote fight.
            Match.StartMatch(new MatchSettings { RoundCount = 3, RoundSeconds = 45,
                CountdownSeconds = 3, RestSeconds = 8, ResetHealthBetweenRounds = true });
        }

        public void StartMatch()
        {
            Initialize();
            if (InDuel || Online.Busy) return;
            if (Match.Phase != MatchPhase.Menu && Match.Phase != MatchPhase.Finished) return;
            pending.Clear();
            Match.StartMatch(settings);
        }

        public void Replay()
        {
            if (InDuel) { ReturnToMenu(); return; }
            StartMatch();
        }

        public void ReturnToMenu()
        {
            Initialize();
            pending.Clear();
            if (InDuel) Online.Leave();
            Match.ReturnToMenu();
        }

        public void SetDifficulty(int difficulty)
        {
            if (Match.Phase != MatchPhase.Menu || difficulty < 0 || difficulty > 2) return;
            settings.Difficulty = (Difficulty)difficulty;
            PublishState();
        }

        public void TogglePause()
        {
            if (InDuel) { Online.AskLeave(); return; }
            SetPaused(!Match.IsPaused);
        }
        public void SetPaused(bool paused)
        {
            if (InDuel) return;
            // Finish the current combat transaction before pausing, rather than dropping it.
            FlushCombat();
            Match.SetPaused(paused);
        }

        // Call with the target's authoritative health, AFTER Phung's damage calculation.
        public void ReportResolvedHit(FighterSide target, float health, float maxHealth,
            int attackerPoints = 0)
        {
            if (InDuel || !CombatEnabled || insideCombatBatch) return;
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
            Blue.Reset();
            Red.Reset();
            onMatchStarted.Invoke();
            if (MatchStarted != null) MatchStarted();
        }

        private void HandlePhase(MatchPhase phase)
        {
            if (PhaseChanged != null) PhaseChanged(phase);
        }

        private void HandleRoundReset() { Blue.Reset(); Red.Reset(); RoundReset?.Invoke(); }

        private void HandleRoundStarted(int round) { Blue.Reset(); Red.Reset(); onRoundStarted.Invoke(round); }
        private void HandleRoundEnded(int round) { onRoundEnded.Invoke(round); }

        private void HandleFinished()
        {
            if (!InDuel && Match.PlayerScore > BestScore)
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
            Online?.Dispose();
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
