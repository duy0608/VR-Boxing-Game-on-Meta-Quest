using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using VRBoxing.Duy;
using VRBoxing.Khoa;

namespace VRBoxing.Phung
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FighterBridge))]
    public sealed class Fighter : MonoBehaviour
    {
        private static readonly int HitHead = Animator.StringToHash("HitHead");
        private static readonly int HitBody = Animator.StringToHash("HitBody");

        public FighterBridge matchBridge;
        public Animator animator;
        public string knockoutTrigger;
        public bool animateHitReactions;
        public bool resetSpawnPose;
        [Range(.05f, 1f)] public float guardDamageMultiplier = .5f;
        [Min(0)] public int hitPoints = 10;
        [Min(0)] public int guardedHitPoints = 5;
        public UnityEvent onHealthChanged = new UnityEvent();
        public UnityEvent onKnockout = new UnityEvent();

        // Owned by the fighter, so head and body share the same ledger.
        private readonly HashSet<Guid> processedPunchIds = new HashSet<Guid>();
        private Vector3 spawnPosition;
        private Quaternion spawnRotation;
        private bool combatEnabled;
        private float guardImpactTime, comboWindow;
        private EnemyAI opponent;
        internal bool WasBlocked { get; private set; }

        public float MaxHealth { get; private set; } = 100f;
        public float CurrentHealth { get; private set; } = 100f;
        public bool IsKnockedOut => CurrentHealth <= 0f;
        public bool IsDefending { get; private set; }
        public bool IsLowGuard { get; private set; }
        internal float GuardImpact => Mathf.Sin(Mathf.PI * (1f - guardImpactTime / .22f)) *
            Mathf.Clamp01(guardImpactTime / .15f);
        public int Combo { get; private set; }
        public HitZone? LastHitZone { get; private set; }
        internal bool ReelingHit => LastHitZone is HitZone.Head or HitZone.Neck or HitZone.Body or HitZone.Abdomen;
        public bool CanFight => isActiveAndEnabled && combatEnabled && !IsKnockedOut &&
            matchBridge != null && matchBridge.CanFight;

        private void Update()
        {
            if (CanFight && Combo > 0 && (comboWindow -= Time.unscaledDeltaTime) <= 0f) Combo = 0;
            if (!combatEnabled || !matchBridge.CanFight) return;
            guardImpactTime = Mathf.Max(0f, guardImpactTime - Time.unscaledDeltaTime);
        }

        private void Awake()
        {
            opponent = GetComponent<EnemyAI>();
            if (matchBridge == null) matchBridge = GetComponent<FighterBridge>();
            spawnPosition = transform.localPosition;
            spawnRotation = transform.localRotation;
        }

        private void OnEnable()
        {
            matchBridge.resetHealthRequested.AddListener(ResetForRound);
            matchBridge.combatEnabledChanged.AddListener(SetCombatEnabled);
            SetCombatEnabled(matchBridge.CanFight);
        }

        private void OnDisable()
        {
            matchBridge.resetHealthRequested.RemoveListener(ResetForRound);
            matchBridge.combatEnabledChanged.RemoveListener(SetCombatEnabled);
            SetCombatEnabled(false);
        }

        internal bool CanReceive(Punch punch)
        {
            if (!CanFight || matchBridge.gameManager.InDuel || punch == null || !punch.IsActive || punch.Attacker == null ||
                !punch.Attacker.CanFight || punch.Attacker.side == matchBridge.side ||
                punch.Attacker.gameManager != matchBridge.gameManager) return false;
            return punch.Speed > 0f && !float.IsInfinity(punch.Speed) &&
                !processedPunchIds.Contains(punch.PunchId);
        }

        internal bool TryApplyHit(Punch punch, HitZone zone, float regionMultiplier, bool guardSurface)
        {
            if (!CanReceive(punch)) return false;
            bool guarded = IsDefending && guardSurface;
            float damage = punch.BaseDamage * regionMultiplier * (guarded ? guardDamageMultiplier : 1f);
            if (!(damage > 0f) || float.IsInfinity(damage) || !processedPunchIds.Add(punch.PunchId)) return false;

            // Use whole HP for the ledger, the floating loss and the HUD.
            damage = Mathf.Max(1f, Mathf.Round(damage));
            int attackerPoints = Mathf.Max(0, Mathf.RoundToInt((guarded ? guardedHitPoints : hitPoints) * regionMultiplier));
            CurrentHealth = Mathf.Max(0f, CurrentHealth - damage);
            punch.Connected = true;
            LastHitZone = zone;
            WasBlocked = guarded;
            bool stagger = ReelingHit && (opponent == null || opponent.CanStagger);
            if (ReelingHit) SetDefending(false);
            if (guarded && !IsKnockedOut) guardImpactTime = .22f;
            if (!guarded) Combo = 0;
            if (punch.Attacker.TryGetComponent(out Fighter attacker))
            {
                attacker.Combo = guarded ? 0 : attacker.Combo + 1;
                attacker.comboWindow = 1.05f;
            }
            matchBridge.gameManager.NotifyImpact(this, damage);
            matchBridge.ReportHitReceived(CurrentHealth, MaxHealth, attackerPoints);
            onHealthChanged.Invoke();
            if (IsKnockedOut)
            {
                SetDefending(false);
                if (animator != null && !string.IsNullOrEmpty(knockoutTrigger)) animator.SetTrigger(knockoutTrigger);
                onKnockout.Invoke();
            }
            else if (animateHitReactions && animator != null && stagger)
            {
                animator.ResetTrigger(HitHead);
                animator.ResetTrigger(HitBody);
                animator.SetTrigger(zone is HitZone.Head or HitZone.Neck ? HitHead : HitBody);
            }
            return true;
        }

        internal void ApplyNetwork(int hp, int zone, bool blocked)
        {
            float previous = CurrentHealth;
            CurrentHealth = Mathf.Clamp(hp, 0, 100);
            if (zone == 0 || previous <= CurrentHealth) return;
            LastHitZone = zone == 1 ? HitZone.Head : zone == 2 ? HitZone.Body : HitZone.Abdomen;
            WasBlocked = blocked;
            if (blocked) guardImpactTime = .22f;
            matchBridge.gameManager.NotifyImpact(this, previous - CurrentHealth);
            onHealthChanged.Invoke();
            if (IsKnockedOut)
            {
                if (animator != null && !string.IsNullOrEmpty(knockoutTrigger)) animator.SetTrigger(knockoutTrigger);
                onKnockout.Invoke();
            }
            else if (!blocked && animateHitReactions && animator != null)
                animator.SetTrigger(zone == 1 ? HitHead : HitBody);
        }

        public void SetDefending(bool value, bool low = false)
        {
            IsDefending = value && CanFight;
            IsLowGuard = IsDefending && low;
        }

        public void SetCombatEnabled(bool value)
        {
            combatEnabled = value;
            if (!value) SetDefending(false);
        }

        public void ResetForRound(float maxHealth)
        {
            MaxHealth = CurrentHealth = maxHealth;
            LastHitZone = null;
            WasBlocked = false;
            guardImpactTime = 0f;
            Combo = 0;
            SetDefending(false);
            processedPunchIds.Clear();
            // Do not recenter or move the tracked player's XR Origin.
            if (resetSpawnPose) transform.SetLocalPositionAndRotation(spawnPosition, spawnRotation);
            if (animator != null && animator.isActiveAndEnabled)
            {
                animator.Rebind();
                animator.Update(0f);
            }
            onHealthChanged.Invoke();
        }
    }
}
