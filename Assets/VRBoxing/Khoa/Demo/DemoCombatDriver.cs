using UnityEngine;

namespace VRBoxing.Khoa
{
    // Demo only. Replace with Phung's fighters; never add this to the real match scene.
    public sealed class DemoCombatDriver : MonoBehaviour
    {
        public GameManager gameManager;
        public bool autoEnemy;
        private float playerHealth, enemyHealth, attackTimer;

        private void Start()
        {
            if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
            if (gameManager == null) { enabled = false; return; }
            gameManager.MatchStarted += ResetDemo;
            ResetDemo();
        }

        private void ResetDemo()
        {
            playerHealth = gameManager.Match.PlayerMaxHealth;
            enemyHealth = gameManager.Match.EnemyMaxHealth;
            attackTimer = 0f;
        }

        private void Update()
        {
            if (!autoEnemy || !gameManager.CombatEnabled) return;
            attackTimer += Time.unscaledDeltaTime;
            float interval = gameManager.Match.Difficulty == Difficulty.Easy ? 3f :
                (gameManager.Match.Difficulty == Difficulty.Normal ? 2f : 1.2f);
            if (attackTimer >= interval) { attackTimer = 0f; HitPlayer(); }
        }

        public void HitEnemy()
        {
            if (!gameManager.CombatEnabled) return;
            enemyHealth = Mathf.Max(0f, enemyHealth - 12f);
            gameManager.ReportResolvedHit(FighterSide.Enemy, enemyHealth,
                gameManager.Match.EnemyMaxHealth, 10);
        }

        public void HitPlayer()
        {
            if (!gameManager.CombatEnabled) return;
            float damage = gameManager.Match.Difficulty == Difficulty.Easy ? 6f :
                (gameManager.Match.Difficulty == Difficulty.Normal ? 10f : 15f);
            playerHealth = Mathf.Max(0f, playerHealth - damage);
            gameManager.ReportResolvedHit(FighterSide.Player, playerHealth,
                gameManager.Match.PlayerMaxHealth, 10);
        }

        public void DoubleKnockout()
        {
            if (!gameManager.CombatEnabled) return;
            playerHealth = enemyHealth = 0f;
            gameManager.ReportResolvedHit(FighterSide.Player, 0f, gameManager.Match.PlayerMaxHealth, 10);
            gameManager.ReportResolvedHit(FighterSide.Enemy, 0f, gameManager.Match.EnemyMaxHealth, 10);
        }

        private void OnDestroy()
        {
            if (gameManager != null) gameManager.MatchStarted -= ResetDemo;
        }
    }
}
