using UnityEngine;
using VRBoxing.Duy;
using VRBoxing.Khoa;

namespace VRBoxing.Phung
{
    [DefaultExecutionOrder(200)]
    [DisallowMultipleComponent]
    public sealed class EnemyAI : MonoBehaviour
    {
        public enum State { Idle, Guard, Windup, Strike, Recovery, KnockedOut, Crouch }

        public Fighter aiFighter;
        public Fighter player;
        public HitBox playerHead;
        public HitBox playerBody;
        public Glove strikingGlove;
        public Animator animator;
        public Transform ringFloor;
        [Min(.1f)] public float movementSpeed = PlayerTracking.MoveSpeed;
        [Min(.1f)] public float maxReach = 1.05f;
        [Min(.05f)] public float strikeSeconds = PlayerTracking.PunchExtension;
        public State CurrentState { get; private set; }
        public Vector3 PlanarVelocity { get; private set; }
        internal float CrouchWeight { get; private set; }
        internal bool IsPaused => bridge != null && bridge.gameManager.Match.IsPaused;
        internal bool CanStagger => staggerCooldown <= 0f;
        internal bool IsReeling => hitRecovery > .10f;
        internal float BodyScale => animator != null ? Mathf.Abs(animator.transform.lossyScale.y) / .98f : 1f;
        public HandSide AttackHand { get; private set; }
        internal float PunchReach => CurrentState == State.Strike
            ? Mathf.SmoothStep(0f, 1f, PoseTime / strikeSeconds)
            : CurrentState == State.Recovery ? Mathf.SmoothStep(1f, 0f, PoseTime / PlayerTracking.PunchRetraction) : 0f;
        internal float PunchChamber => CurrentState == State.Windup
            ? Mathf.SmoothStep(0f, 1f, PoseTime / WindupTime)
            : CurrentState == State.Strike ? 1f - PunchReach : 0f;
        private float WindupTime => Profiles[difficulty].y * (followUp ? .78f : 1f);
        internal bool IsPunching => CurrentState == State.Windup || CurrentState == State.Strike || CurrentState == State.Recovery;

        internal Vector3 HandTarget(Vector3 guard)
        {
            float lift = aimingHigh ? .08f : -.08f;
            Vector3 chamber = guard - transform.forward * (.105f * BodyScale * PunchChamber);
            chamber += Vector3.up * (lift * BodyScale * (aimingHigh
                ? Mathf.Max(PunchChamber, PunchReach) : PunchChamber));
            return Vector3.Lerp(chamber, target, PunchReach);
        }

        private static readonly Vector4[] Profiles =
        {
            // Interval, windup, guard time, base damage.
            new Vector4(1.5f, .42f, .27f, 9f),
            new Vector4(1.05f, .30f, .22f, 13f),
            new Vector4(.72f, .23f, .18f, 17f)
        };

        private FighterBridge bridge;
        private int difficulty = (int)Difficulty.Normal, punchCycle;
        private float timer, hitRecovery, circleTime, attackDelay, reactionTime, reactionCooldown, retreatTime;
        private bool threatSeen, guardLow, counterReady, followUp;
        private float staggerCooldown, missedReach;
        private HitBox abdomen;
        private HitBox AimPoint => aimingHigh ? playerHead : lowPunch && abdomen != null ? abdomen : playerBody;
        private Vector3 observedPosition, observedVelocity;
        private bool observed;
        private Quaternion previousFistRotation;
        private float circleDirection = 1f;
        private Vector3 target, previousFist, movementVelocity;
        private bool aimingHigh, lowPunch;
        private BoxCollider leftGlove, rightGlove;
        private BoxCollider StrikeGlove => AttackHand == HandSide.Left ? leftGlove : rightGlove;
        private PlayerTracking playerTracking;
        private Punch currentPunch;
        private float PoseTime => timer + (IsPaused ? 0f : Time.unscaledDeltaTime);
        private static readonly int CombatState = Animator.StringToHash("CombatState");

        private void Awake()
        {
            bridge = aiFighter.matchBridge != null ? aiFighter.matchBridge : aiFighter.GetComponent<FighterBridge>();
        }

        private void OnEnable()
        {
            bridge.difficultyChanged.AddListener(SetDifficulty);
            bridge.combatEnabledChanged.AddListener(SetCombatEnabled);
            bridge.resetHealthRequested.AddListener(ResetForRound);
            aiFighter.onHealthChanged.AddListener(OnFighterHit);
        }

        private void OnDisable()
        {
            bridge.difficultyChanged.RemoveListener(SetDifficulty);
            bridge.combatEnabledChanged.RemoveListener(SetCombatEnabled);
            bridge.resetHealthRequested.RemoveListener(ResetForRound);
            aiFighter.onHealthChanged.RemoveListener(OnFighterHit);
            CancelAttack();
        }

        public void SetDifficulty(int value) { difficulty = Mathf.Clamp(value, 0, Profiles.Length - 1); }

        internal void BindPlayerTracking(PlayerTracking tracking) => playerTracking = tracking;

        internal void BindRig(BoxCollider left, BoxCollider right)
        {
            leftGlove = left;
            rightGlove = right;
        }

        public void SetCombatEnabled(bool value)
        {
            if (animator != null) animator.speed = IsPaused ? 0f : 1f;
            if (value) return;
            PlanarVelocity = Vector3.zero;
            movementVelocity = Vector3.zero;
            if (!IsPaused) CancelAttack();
        }

        public void ResetForRound(float _)
        {
            hasFrame = false;
            punchCycle = 0;
            staggerCooldown = missedReach = 0f;
            if (abdomen == null)
                foreach (var part in player.GetComponentsInChildren<HitBox>())
                    if (part.zone == HitZone.Abdomen) { abdomen = part; break; }
            attackDelay = Profiles[difficulty].x;
            reactionTime = reactionCooldown = retreatTime = 0f;
            threatSeen = guardLow = counterReady = observed = false;
            observedVelocity = Vector3.zero;
            CrouchWeight = circleTime = 0f;
            circleDirection = 1f;
            hitRecovery = 0f;
            PlanarVelocity = Vector3.zero;
            movementVelocity = Vector3.zero;
            CancelAttack();
        }

        // Reuse the opponent rig in a network room. Neither AI decisions nor local
        // attack colliders run while its limbs follow the other player's pose.
        internal bool Remote { get; private set; }
        private bool hasFrame;
        private Vector3 netRoot, netHead, netLeft, netRight, handL, handR;
        private float netYaw;
        internal Vector3 Lean { get; private set; }
        internal Vector3 RemoteHand(HandSide side) => side == HandSide.Left ? handL : handR;

        internal void BeginRemote()
        {
            CancelAttack();
            hasFrame = false;
            Remote = true;
        }

        internal void EndRemote()
        {
            Remote = hasFrame = false;
            Lean = PlanarVelocity = Vector3.zero;
            CrouchWeight = 0f;
            CancelAttack();
        }

        internal void SetRemote(Vector3 root, float yaw, Vector3 head, Vector3 left, Vector3 right, int guard)
        {
            netRoot = root;
            netYaw = yaw;
            netHead = head;
            netLeft = left;
            netRight = right;
            if (!hasFrame)
            {
                transform.SetPositionAndRotation(root, Quaternion.Euler(0f,yaw,0f));
                handL = left;
                handR = right;
                hasFrame = true;
            }
            aiFighter.SetDefending(guard != 0, guard == 2);
        }

        private void RemoteStep()
        {
            if (!hasFrame || aiFighter.IsKnockedOut) return;
            float dt = Time.unscaledDeltaTime;
            float t = 1f - Mathf.Exp(-32f * dt);
            var previous = transform.position;
            transform.SetPositionAndRotation(Vector3.Lerp(previous, netRoot, t),
                Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f,netYaw,0f), t));
            PlanarVelocity = Vector3.ClampMagnitude((transform.position - previous) / Mathf.Max(.001f,dt), 2f);
            handL = Vector3.Lerp(handL,netLeft,t);
            handR = Vector3.Lerp(handR,netRight,t);
            Lean = Vector3.Lerp(Lean,Vector3.ProjectOnPlane(netHead-netRoot,Vector3.up),t);
            CrouchWeight = Mathf.Lerp(CrouchWeight, Mathf.InverseLerp(1.68f,1.25f,netHead.y),t);
            hitRecovery = Mathf.Max(0f,hitRecovery-dt);
        }

        private void OnFighterHit()
        {
            if (Remote) { if (!aiFighter.WasBlocked && aiFighter.ReelingHit) hitRecovery = .25f; return; }
            if (aiFighter.IsKnockedOut) { CancelAttack(); return; }
            if (!aiFighter.animateHitReactions || !aiFighter.ReelingHit) return;
            // A rapid second hit still deals full damage, but cannot keep restarting
            // the impact clip and locking the opponent out of the whole exchange.
            if (staggerCooldown > 0f) return;
            staggerCooldown = 1.25f;
            hitRecovery = .38f;
            PlanarVelocity = movementVelocity = Vector3.zero;
            CancelAttack();
            guardLow = aiFighter.LastHitZone == HitZone.Abdomen;
            circleDirection = -circleDirection;
            retreatTime = .62f;
            counterReady = true;
            Enter(State.Guard);
        }

        private void Update()
        {
            if (Remote) { RemoteStep(); return; }
            PlanarVelocity = Vector3.zero;
            if (!aiFighter.CanFight) return;
            if (!player.CanFight || (playerTracking != null && playerTracking.isActiveAndEnabled && !playerTracking.HeadTracked))
            {
                movementVelocity = Vector3.zero;
                if (CurrentState != State.Idle) CancelAttack();
                return;
            }

            float delta = Time.unscaledDeltaTime;
            staggerCooldown = Mathf.Max(0f, staggerCooldown - delta);
            hitRecovery = Mathf.Max(0f, hitRecovery - delta);
            if (delta <= 0f) return;
            Vector3 start = transform.position;
            Vector3 playerCenter = PlayerCenter();
            if (observed)
            {
                Vector3 velocity = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(playerCenter - observedPosition, Vector3.up) / delta, 3f);
                observedVelocity = Vector3.Lerp(observedVelocity, velocity, 1f - Mathf.Exp(-9f * delta));
            }
            observedPosition = playerCenter;
            observed = true;
            Vector3 toPlayer = Vector3.ProjectOnPlane(playerCenter - start, Vector3.up);
            float distance = toPlayer.magnitude;
            Vector3 forward = distance > .001f ? toPlayer / distance : transform.forward;
            ObserveThreat(distance, forward, delta);
            bool lowPose = CurrentState == State.Crouch || (IsPunching && lowPunch) ||
                (CurrentState == State.Guard && guardLow);
            CrouchWeight = Mathf.MoveTowards(CrouchWeight, lowPose ? 1f : 0f, delta * 4f);
            if (CurrentState == State.Guard) aiFighter.SetDefending(true, guardLow && CrouchWeight > .55f);

            if (CurrentState != State.Strike)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(forward), 480f * delta);

            // Stable spacing: approach a moving opponent, but do not oscillate
            // around one exact coordinate or walk through their body.
            bool settingUp = CurrentState == State.Windup || CurrentState == State.Crouch;
            Vector3 contact = settingUp ? AimPoint.transform.position : playerHead.transform.position;
            float depth = Mathf.Clamp(Vector3.Dot(contact - playerCenter, forward), -.06f, .20f);
            float desired = settingUp ? .76f : player.IsDefending && !player.IsLowGuard ? .79f : .88f;
            float preferredDistance = Mathf.Max(.60f, (desired - missedReach) * BodyScale - depth);
            if (retreatTime > 0f) preferredDistance += .35f;
            float error = distance - preferredDistance;
            float spacing = Mathf.Abs(error) < .075f ? 0f : Mathf.Clamp((error - Mathf.Sign(error) * .075f) * 3.3f, -1f, 1f);
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            float radialSpeed = Vector3.Dot(observedVelocity, forward);
            spacing = Mathf.Clamp(spacing + radialSpeed * .28f, -1f, 1f);
            circleTime -= delta;
            if (circleTime <= 0f)
            {
                circleTime = Random.Range(.9f, 2.5f);
                if (Random.value < .50f) circleDirection = -circleDirection;
            }
            bool footwork = CurrentState == State.Idle || CurrentState == State.Guard || CurrentState == State.Recovery;
            float strafe = footwork ? circleDirection * (.18f + .08f * difficulty) * (1f - Mathf.Abs(spacing)) : 0f;
            if (retreatTime > 0f) strafe += circleDirection * .28f;
            if (footwork)
            {
                // Pick the open side if the planned lateral step meets a rope.
                Vector3 tangent = side * circleDirection * .58f;
                Vector3 open = RingMovement.LimitStep(ringFloor, start, tangent, .43f) - start;
                Vector3 other = RingMovement.LimitStep(ringFloor, start, -tangent, .43f) - start;
                if (open.sqrMagnitude < .07f && other.sqrMagnitude > open.sqrMagnitude + .06f)
                {
                    circleDirection = -circleDirection;
                    strafe = -strafe;
                }
            }
            Vector3 motion = Vector3.ClampMagnitude(forward * spacing + side * strafe, 1f);
            float actionSpeed = Mathf.Lerp(1f, PlayerTracking.CrouchMoveScale, CrouchWeight);
            bool planted = CurrentState == State.Strike || IsReeling;
            if (planted) movementVelocity = Vector3.zero;
            else
            {
                if (CurrentState == State.Windup) actionSpeed *= .76f;
                else if (CurrentState == State.Recovery) actionSpeed *= .75f;
                movementVelocity = Vector3.MoveTowards(movementVelocity, motion * movementSpeed * actionSpeed,
                    (motion.sqrMagnitude > .02f ? 6.8f : 10f) * delta);
            }
            Vector3 step = movementVelocity * delta;
            float inward = Vector3.Dot(step, forward);
            step -= forward * Mathf.Max(0f, inward - Mathf.Max(0f, distance - .55f));
            Vector3 next = RingMovement.LimitStep(ringFloor, start, step, .43f);
            transform.position = next;
            PlanarVelocity = (next - start) / delta;
            movementVelocity = PlanarVelocity;
        }

        private bool TrackedPlayer => playerTracking != null && playerTracking.isActiveAndEnabled && playerTracking.HeadTracked;
        private Vector3 PlayerCenter() => TrackedPlayer ? playerTracking.head.position : playerBody.transform.position;

        private void ObserveThreat(float distance, Vector3 forward, float delta)
        {
            reactionCooldown = Mathf.Max(0f, reactionCooldown - delta);
            retreatTime = Mathf.Max(0f, retreatTime - delta);
            Vector3 view = TrackedPlayer ? playerTracking.ViewForward : Vector3.zero;
            Vector3 planarView = Vector3.ProjectOnPlane(view, Vector3.up);
            bool aimed = planarView.sqrMagnitude > .01f && Vector3.Dot(planarView.normalized, -forward) > .48f;
            bool threat = TrackedPlayer && distance < 1.30f * BodyScale && aimed &&
                playerTracking.PunchThreat;
            if (!threat) { threatSeen = false; reactionTime = 0f; return; }
            if (!threatSeen)
            {
                threatSeen = true;
                reactionTime = 0f;
            }
            if (reactionTime < 0f) return;
            reactionTime += delta;
            // Perception is deliberately delayed and imperfect, not an input-reading instant block.
            float delay = difficulty == 0 ? .29f : difficulty == 1 ? .18f : .115f;
            if (reactionTime < delay || reactionCooldown > 0f) return;
            reactionTime = -1f;
            if (CurrentState != State.Idle && CurrentState != State.Guard && CurrentState != State.Recovery) return;
            if (Random.value > (difficulty == 0 ? .38f : difficulty == 1 ? .68f : .84f)) return;
            float predictedHeight = playerTracking.head.position.y + view.y * distance / Mathf.Max(.25f, planarView.magnitude);
            guardLow = predictedHeight < transform.position.y + 1.05f * BodyScale;
            // A backstep and angle change is another option, rather than always blocking.
            if (Random.value < .28f)
            {
                retreatTime = .34f;
                circleDirection = Random.value < .5f ? -1f : 1f;
            }
            counterReady = true;
            reactionCooldown = .85f;
            currentPunch?.End();
            currentPunch = null;
            lowPunch = followUp = false;
            Enter(State.Guard);
        }

        private void LateUpdate()
        {
            if (Remote) return;
            if (!aiFighter.CanFight || !player.CanFight || IsReeling) return;
            float delta = Time.unscaledDeltaTime;
            timer += delta;
            Vector4 profile = Profiles[difficulty];

            switch (CurrentState)
            {
                case State.Idle:
                    if (attackDelay <= 0f) attackDelay = profile.x;
                    if (timer >= attackDelay && bridge.gameManager.Red.CanSpend(Stamina.Jab) && PlayerInRange(1.22f))
                    {
                        guardLow = false;
                        Enter(State.Guard);
                    }
                    break;
                case State.Guard:
                    if (timer >= profile.z + (counterReady ? .12f : 0f))
                    {
                        counterReady = false;
                        ChooseAttack();
                    }
                    break;
                case State.Windup:
                    if (timer >= WindupTime)
                        BeginStrike(profile.w * (followUp ? .85f : 1f));
                    break;
                case State.Strike:
                    Vector3 fist = FistCenter();
                    Quaternion fistRotation = StrikeGlove.transform.rotation;
                    strikingGlove.ResolveMovingContacts(currentPunch, previousFist, fist, StrikeGlove, previousFistRotation, fistRotation);
                    previousFist = fist;
                    previousFistRotation = fistRotation;
                    if (timer >= strikeSeconds)
                    {
                        missedReach = currentPunch.Connected ? 0f : Mathf.Min(.19f, missedReach + .105f);
                        currentPunch.End();
                        currentPunch = null;
                        Enter(State.Recovery);
                    }
                    break;
                case State.Recovery:
                    if (timer < PlayerTracking.PunchRetraction) break;
                    if (bridge.gameManager.Red.CanSpend(Stamina.Jab) && !followUp && difficulty > 0 && !lowPunch && PlayerInRange(1.02f) &&
                        Random.value < (difficulty == 1 ? .32f : .55f))
                    {
                        followUp = true;
                        aimingHigh = !aimingHigh;
                        lowPunch = !aimingHigh;
                        Windup();
                    }
                    else
                    {
                        CancelAttack();
                        if (missedReach == 0f && Random.value < .55f) retreatTime = .36f;
                    }
                    break;
                case State.Crouch:
                    if (timer >= .54f) Windup();
                    break;
            }
        }

        private bool PlayerInRange(float reach)
        {
            Vector3 delta = Vector3.ProjectOnPlane(PlayerCenter() - transform.position, Vector3.up);
            return delta.sqrMagnitude <= reach * reach * BodyScale * BodyScale;
        }

        private void ChooseAttack()
        {
            if (!bridge.gameManager.Red.CanSpend(Stamina.Jab) || !PlayerInRange(1.24f) || Vector3.Angle(transform.forward,
                Vector3.ProjectOnPlane(PlayerCenter() - transform.position, Vector3.up)) > 32f)
            {
                CancelAttack();
                return;
            }
            // Choose an exposed region; actual damage still comes from contact.
            aimingHigh = player.IsLowGuard || (!player.IsDefending && Random.value < .60f);
            lowPunch = !aimingHigh && Random.value < .35f;
            if (lowPunch) Enter(State.Crouch);
            else Windup();
        }

        private void Windup()
        {
            if (!PlayerInRange(1.24f) || leftGlove == null || rightGlove == null) { CancelAttack(); return; }
            int punch = punchCycle++;
            AttackHand = punch % 2 == 0 ? HandSide.Left : HandSide.Right;
            target = AimPoint.transform.position;
            Enter(State.Windup);
        }

        private void BeginStrike(float damage)
        {
            if (!PlayerInRange(1.25f)) { CancelAttack(); return; }
            previousFist = FistCenter();
            previousFistRotation = StrikeGlove.transform.rotation;
            // Track during the readable windup; commit to one target at extension.
            Vector3 aimPoint = AimPoint.transform.position;
            Vector3 prediction = observedVelocity * Mathf.Min(.065f, strikeSeconds * .35f);
            target = previousFist + Vector3.ClampMagnitude(aimPoint + prediction - previousFist, maxReach * BodyScale);
            currentPunch = new Punch(AttackHand, Mathf.Max(.1f, Vector3.Distance(previousFist, target) / strikeSeconds),
                damage, bridge);
            if (!bridge.gameManager.CommitSwing(currentPunch)) { CancelAttack(); return; }
            Enter(State.Strike);
        }

        private Vector3 FistCenter() => Glove.ShapeCenter(StrikeGlove);

        private void CancelAttack()
        {
            currentPunch?.End();
            currentPunch = null;
            lowPunch = followUp = counterReady = false;
            guardLow = false;
            attackDelay = Profiles[difficulty].x * Random.Range(.83f, 1.15f);
            Enter(aiFighter.IsKnockedOut ? State.KnockedOut : State.Idle);
        }

        private void Enter(State state)
        {
            CurrentState = state;
            timer = 0f;
            aiFighter.SetDefending(state == State.Guard, guardLow && CrouchWeight > .55f);
            // The base stance stays continuous while the rig drives both arms and feet.
            if (animator != null) animator.SetInteger(CombatState, state == State.KnockedOut ? (int)state : 0);
        }
    }
}
