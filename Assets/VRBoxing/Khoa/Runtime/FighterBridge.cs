using UnityEngine;
using UnityEngine.Events;

namespace VRBoxing.Khoa
{
    [DisallowMultipleComponent]
    public sealed class FighterBridge : MonoBehaviour
    {
        public GameManager gameManager;
        public FighterSide side;
        public UnityEvent<float> resetHealthRequested = new UnityEvent<float>();
        public UnityEvent<bool> combatEnabledChanged = new UnityEvent<bool>();
        public UnityEvent<int> difficultyChanged = new UnityEvent<int>();
        private bool subscribed;

        public bool CanFight => isActiveAndEnabled && gameManager != null && gameManager.CombatEnabled;

        private void Start()
        {
            if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
            if (gameManager == null)
            {
                Debug.LogError("FighterBridge needs a Khoa GameManager.", this);
                enabled = false;
                return;
            }
            Bind();
        }

        private void OnEnable() { if (gameManager != null) Bind(); }

        private void Bind()
        {
            if (subscribed) return;
            gameManager.Initialize();
            gameManager.MatchStarted += ResetFighter;
            gameManager.RoundReset += ResetHealth;
            gameManager.CombatEnabledChanged += SetCombatEnabled;
            subscribed = true;
            SetCombatEnabled(CanFight);
        }

        // Call once for every resolved punch. Blocked/missed punches can award zero points.
        public void ReportHitReceived(float currentHealth, float maxHealth, int attackerPoints)
        {
            if (gameManager != null)
                gameManager.ReportResolvedHit(side, currentHealth, maxHealth, attackerPoints);
        }

        public void ReportHealth(float currentHealth, float maxHealth)
        {
            if (gameManager != null) gameManager.ReportHealth(side, currentHealth, maxHealth);
        }

        private void ResetFighter()
        {
            ResetHealth();
            difficultyChanged.Invoke((int)gameManager.Match.Difficulty);
        }

        private void ResetHealth()
        {
            float maxHealth = side == FighterSide.Player ?
                gameManager.Match.PlayerMaxHealth : gameManager.Match.EnemyMaxHealth;
            resetHealthRequested.Invoke(maxHealth);
        }

        private void SetCombatEnabled(bool value) { combatEnabledChanged.Invoke(value); }

        private void OnDisable()
        {
            if (!subscribed || gameManager == null) return;
            gameManager.MatchStarted -= ResetFighter;
            gameManager.RoundReset -= ResetHealth;
            gameManager.CombatEnabledChanged -= SetCombatEnabled;
            subscribed = false;
            SetCombatEnabled(false);
        }
    }
}
