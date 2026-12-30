using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using VRBoxing.Khoa;
using VRBoxing.Integration;
using VRBoxing.Phung;

namespace VRBoxing.Duy
{
    // Both PC and F2 move the head in the local frame without translating
    // the ring pivot. The humanoid uses the same offset to pose its upper body.
    internal struct DesktopSlip
    {
        internal const float Distance = .18f;
        private float phase;
        internal float Amount => phase * (1.5f - .5f * phase * phase);
        internal float Offset => Amount * Distance;
        internal float Drop => .023f * Amount * Amount;
        internal float Roll => -4f * Amount;
        internal Vector3 SimulatedHead(float crouch) =>
            new Vector3(Offset, 1.68f - crouch * PlayerTracking.CrouchDrop - Drop, 0f);
        internal void Step(bool left, bool right, float dt)
        {
            float target = left == right ? 0f : left ? -1f : 1f;
            phase = Mathf.MoveTowards(phase, target, (target == 0f ? 8.5f : 7.5f) * dt);
        }
    }

    [DefaultExecutionOrder(-200)]
    public sealed class PlayerTracking : MonoBehaviour
    {
        public const string DesktopControlsHint =
            "Q/E nghiêng né · J/K đấm · Shift đỡ · C ngồi · C + Shift đỡ thấp\nShift + J/K móc ngang · Shift + J + K móc lên\nWASD di chuyển · Chuột nhìn · Esc tạm dừng";
        public const string VRControlsHint = "Cần trái di chuyển · Đưa hai tay lên mặt để đỡ\nHạ người để né hoặc đỡ thấp · B hiệu chuẩn ngoài trận\nNhìn vào nút rồi nhấn A/X để chọn";

        public InputActionAsset actions;
        public Transform head, leftAnchor, rightAnchor;
        public PunchDetector leftPunch, rightPunch;
        public Fighter player;
        public HitBox headHitBox, bodyHitBox;
        public HeightCalibrator calibrator;
        internal const float MoveSpeed = 1.65f;
        internal const float CrouchMoveScale = .52f;
        internal const float CrouchDrop = .43f;
        internal const float PunchExtension = .17f;
        internal const float PunchRetraction = .24f;
        internal Vector3 ViewForward => head.forward;
        internal Vector3 PlanarVelocity => moveVelocity;
        public float CrouchWeight => crouchBlend;
        internal bool PunchThreat => leftStrike != null || rightStrike != null || leftPunch.IsThreatening || rightPunch.IsThreatening;
        internal float PunchReach => Simulating ? Mathf.Max(simulator.Reach(1), simulator.Reach(2))
            : Mathf.Max(ReachAt(leftTime), ReachAt(rightTime));
        internal bool HeadTracked { get; private set; }
        internal bool LeftTracked { get; private set; }
        internal bool RightTracked { get; private set; }
        private float nextStrikeAt, queuedUntil;
        private HandSide? queuedHand;
        private StrikeKind queuedKind;
        private const float MouseSensitivity = .14f;
        private static bool HasFocus => Application.isFocused || Application.isBatchMode;

        private Transform ringFloor, opponent;
        private PoseActions headPose, leftPose, rightPose;
        private InputActionMap tracking;
        private InputAction calibrate, stickMove, legacyStickMove;
        private Collider headCollider, bodyCollider;
        private Renderer[] leftRenderers, rightRenderers;
        private Transform leftForearm, rightForearm, leftUpperArm, rightUpperArm;
        private PlayerBodyPose bodyPose;
        private GameManager match;
        private Vector3 startPosition, moveVelocity;
        private Quaternion startRotation;
        private float leftTime = -1f, rightTime = -1f;
        private float yaw, pitch, lowAim, stride, moving, guardBlend, crouchBlend;
        private bool mouseCaptured;
        private DesktopSlip desktopSlip;
        internal float SlipAmount => desktopSlip.Amount;
        internal Vector3 SlipOffset => transform.right * desktopSlip.Offset;
        private BoxingSimulator simulator;
        public bool Simulating => simulator != null;
        public int SimTarget => simulator?.Selected ?? 0;

        public int SimLeftSwings => simulator?.LeftSwings ?? 0;
        public int SimRightSwings => simulator?.RightSwings ?? 0;
        public int SimRange => simulator?.RangeCm ?? 0;
        private float inputNoticeUntil;
        internal string InputNotice => Time.unscaledTime < inputNoticeUntil ? inputNotice : null;
        private string inputNotice;
        private void Notice(string text)
        {
            inputNotice = text;
            inputNoticeUntil = Time.unscaledTime + 2.5f;
        }

        public void ToggleSimulation()
        {
            if (Application.platform == RuntimePlatform.Android) return;
            if (simulator != null) { simulator.Dispose(); simulator = null; }
            else
            {
                simulator = new BoxingSimulator(IsXR());
                pitch = 0f;
            }
            inputNoticeUntil = 0f;
            desktopSlip = default;
            CancelDesktopPunches();
            leftPunch.ResetSampling();
            rightPunch.ResetSampling();
            guardBlend = crouchBlend = 0f;
            player.SetDefending(false, false);
        }

        // F3 switches only the hands. Do not abandon mouse input if no live
        // controllers are providing poses. F2 remains the desktop mode toggle.
        private void SelectInput(bool xr, Keyboard keys)
        {
            if (Simulating && simulator.UsesHeadset != xr) ToggleSimulation();
            if (Application.platform == RuntimePlatform.Android || !HasFocus || keys == null) return;
            if (!xr && keys.f2Key.wasPressedThisFrame) { ToggleSimulation(); return; }
            if (!keys.f3Key.wasPressedThisFrame || (!xr && !Simulating)) return;
            if (Simulating && (!xr || !leftPose.Tracked || !rightPose.Tracked))
            {
                Notice("Chưa nhận đủ hai tay cầm XR    •    Vẫn dùng chuột");
                return;
            }
            ToggleSimulation();
            Notice(Simulating ? "Điều khiển bằng chuột" : "Điều khiển bằng tay cầm XR");
        }
        private Punch leftStrike, rightStrike;
        private HandSide? pendingHook;
        private float hookDeadline;
        private Vector3 leftPrevious, rightPrevious;
        private Quaternion leftPreviousRotation, rightPreviousRotation;

        private void Awake()
        {
            tracking = actions.FindActionMap("Tracking", throwIfNotFound: true).Clone();
            BoxingSimulator.Bind(tracking);
            headPose = new PoseActions(tracking, "Head");
            leftPose = new PoseActions(tracking, "Left");
            rightPose = new PoseActions(tracking, "Right");
            calibrate = tracking.FindAction("Calibrate", throwIfNotFound: true);
            stickMove = tracking.FindAction("Move");
            EnemyAI enemy = FindFirstObjectByType<EnemyAI>();
            if (enemy != null)
            {
                ringFloor = enemy.ringFloor;
                opponent = enemy.transform;
                enemy.BindPlayerTracking(this);
            }
            UIManager ui = FindFirstObjectByType<UIManager>();
            if (ui != null) ui.desktopControlsHint = DesktopControlsHint;
            if (stickMove == null)
            {
                legacyStickMove = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
                legacyStickMove.AddBinding("<QuestTouchPlusController>{LeftHand}/thumbstick")
                    .WithProcessor("stickDeadzone(min=0.18,max=0.95)");
                legacyStickMove.AddBinding("<OculusTouchController>{LeftHand}/thumbstick")
                    .WithProcessor("stickDeadzone(min=0.18,max=0.95)");
                stickMove = legacyStickMove;
            }
            startPosition = transform.position;
            startRotation = transform.rotation;
            headCollider = bodyPose != null && bodyPose.FittedHitBoxes ? headHitBox.GetComponent<BoxCollider>() : headHitBox.GetComponent<Collider>();
            bodyCollider = bodyPose != null && bodyPose.FittedHitBoxes ? bodyHitBox.GetComponent<BoxCollider>() : bodyHitBox.GetComponent<Collider>();
            leftRenderers = System.Array.FindAll(leftPunch.glove.GetComponentsInChildren<Renderer>(), renderer => renderer.enabled);
            rightRenderers = System.Array.FindAll(rightPunch.glove.GetComponentsInChildren<Renderer>(), renderer => renderer.enabled);
            if (bodyPose == null && leftRenderers.Length > 0 && rightRenderers.Length > 0)
            {
                Material material = leftRenderers[0].sharedMaterial;
                leftForearm = CreateArm("Left forearm", material);
                rightForearm = CreateArm("Right forearm", material);
                leftUpperArm = CreateArm("Left upper arm", material);
                rightUpperArm = CreateArm("Right upper arm", material);
            }
        }

        internal void BindBodyPose(PlayerBodyPose pose) => bodyPose = pose;

        private void OnEnable()
        {
            tracking.Enable();
            legacyStickMove?.Enable();
            match = player.matchBridge.gameManager;
            player.matchBridge.resetHealthRequested.AddListener(ResetPreview);
            Application.onBeforeRender += RefreshRenderedHead;
        }

        private void OnDisable()
        {
            desktopSlip = default;
            Application.onBeforeRender -= RefreshRenderedHead;
            player.matchBridge.resetHealthRequested.RemoveListener(ResetPreview);
            tracking.Disable();
            simulator?.Dispose();
            simulator = null;
            legacyStickMove?.Disable();
            CaptureMouse(false);
            CancelDesktopPunches();
            leftPunch.ResetSampling();
            rightPunch.ResetSampling();
        }

        private void OnDestroy()
        {
            tracking.Dispose();
            legacyStickMove?.Dispose();
        }

        private void LateUpdate()
        {
            bool ready = player.CanFight && HeadTracked && headCollider.enabled && HasFocus;
            // Query after both humanoid rigs and the AI have updated their pose.
            if (IsXR() || Simulating)
            {
                float armDistance = Simulating ? .43f : .32f;
                leftPunch.Sample(ready && LeftTracked, Time.unscaledDeltaTime, armDistance, allowStart: simulator?.Moving(1) ?? true);
                rightPunch.Sample(ready && RightTracked, Time.unscaledDeltaTime, armDistance, allowStart: simulator?.Moving(2) ?? true);
            }
            else
            {
                if (!ready) return;
                LandDesktopPunch(leftPunch.glove, ref leftStrike, ref leftTime, ref leftPrevious, ref leftPreviousRotation);
                LandDesktopPunch(rightPunch.glove, ref rightStrike, ref rightTime, ref rightPrevious, ref rightPreviousRotation);
            }
        }

        private void Update()
        {
            bool xr = IsXR();
            bool headTracked, leftTracked, rightTracked;
            var keys = Keyboard.current;
            SelectInput(xr, keys);
            if (xr) desktopSlip = default;
            if (xr || Simulating)
            {
                Vector2 simulatedMove = Vector2.zero;
                if (Simulating || (xr && keys != null && Application.platform != RuntimePlatform.Android))
                {
                    var phase = match.Match.Phase;
                    if (keys != null && HasFocus && phase != MatchPhase.Menu && phase != MatchPhase.Finished &&
                        (keys.pKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame))
                        match.TogglePause();
                }
                if (Simulating)
                {
                    bool liveHead = simulator.UsesHeadset;
                    bool valid = !liveHead || headPose.Apply(head);
                    bool active = player.CanFight && !match.Match.IsPaused && HasFocus && valid;
                    bool captured = mouseCaptured && Cursor.lockState == CursorLockMode.Locked;
                    CaptureMouse(active && Mouse.current != null);
                    if (!active) simulator.Cancel();
                    if (!match.Match.IsPaused)
                    {
                        float previousYaw = yaw;
                        if (!liveHead)
                        {
                            if (active && keys != null && keys.rKey.wasPressedThisFrame)
                                desktopSlip = default;
                            else UpdateSlip(active ? keys : null, Time.unscaledDeltaTime);
                        }
                        simulatedMove = simulator.Tick(active ? keys : null, active && captured ? Mouse.current : null,
                            ref yaw, ref pitch, desktopSlip, head, leftAnchor, rightAnchor, !match.Blue.Exhausted);
                        if (liveHead)
                        {
                            float turn = Mathf.DeltaAngle(previousYaw, yaw);
                            if (turn != 0f) transform.RotateAround(head.position, Vector3.up, turn);
                        }
                        else transform.rotation = startRotation * Quaternion.Euler(0f, yaw, 0f);
                    }
                    headTracked = liveHead ? valid : headPose.Apply(head);
                    leftTracked = liveHead ? valid : leftPose.Apply(leftAnchor);
                    rightTracked = liveHead ? valid : rightPose.Apply(rightAnchor);
                }
                else
                {
                    CaptureMouse(false);
                    headTracked = headPose.Apply(head);
                    leftTracked = leftPose.Apply(leftAnchor);
                    rightTracked = rightPose.Apply(rightAnchor);
                }
                if (Simulating && bodyPose != null && headTracked)
                {
                    bodyPose.ConstrainHand(leftAnchor, -1f, simulator.Reach(1));
                    bodyPose.ConstrainHand(rightAnchor, 1f, simulator.Reach(2));
                }
                if (xr && headTracked && !player.matchBridge.CanFight && calibrate.WasPressedThisFrame())
                    calibrator.Calibrate();
                float height = head.position.y - transform.position.y;
                crouchBlend = headTracked
                    ? Mathf.InverseLerp(.20f, .48f, calibrator.PlayerHeight - height) : 0f;
                bool guard = headTracked && leftTracked && rightTracked &&
                    (Simulating ? simulator.Guarding : InGuard(leftAnchor) && InGuard(rightAnchor));
                if (Simulating && simulator.UsesHeadset && keys != null && keys.cKey.isPressed && player.CanFight)
                    crouchBlend = 1f;
                player.SetDefending(guard, crouchBlend > .6f);
                Vector2 input = headTracked && stickMove != null ? stickMove.ReadValue<Vector2>() : Vector2.zero;
                Move(Simulating ? simulatedMove : input, head.forward, head.position, player.CanFight && headTracked,
                    Time.unscaledDeltaTime, .7f * MovementScale());
            }
            else
            {
                UpdateDesktopPose();
                headTracked = true;
                leftTracked = rightTracked = true;
            }

            HeadTracked = headTracked;
            LeftTracked = leftTracked;
            RightTracked = rightTracked;
            headCollider.enabled = headTracked;
            bodyCollider.enabled = headTracked;
            if (leftPunch.glove.ReceivingShape != null) leftPunch.glove.ReceivingShape.enabled = headTracked && leftTracked;
            if (rightPunch.glove.ReceivingShape != null) rightPunch.glove.ReceivingShape.enabled = headTracked && rightTracked;
            SetVisible(leftRenderers, !xr || (headTracked && leftTracked));
            SetVisible(rightRenderers, !xr || (headTracked && rightTracked));
            if (headTracked && (bodyPose == null || !bodyPose.FittedHitBoxes))
            {
                headHitBox.transform.position = head.position;
                Vector3 facing = Vector3.ProjectOnPlane(head.forward, Vector3.up);
                bodyHitBox.transform.SetPositionAndRotation(head.position - SlipOffset * .4f + Vector3.down * Mathf.Lerp(.46f, .34f, crouchBlend),
                    facing.sqrMagnitude > .001f ? Quaternion.LookRotation(facing) : transform.rotation);
            }
            PlaceDesktopArm(leftPunch.glove, leftForearm, leftUpperArm, -1f, !xr);
            PlaceDesktopArm(rightPunch.glove, rightForearm, rightUpperArm, 1f, !xr);
        }

        private static void PlaceSegment(Transform segment, Vector3 from, Vector3 to, float width)
        {
            Vector3 axis = to - from;
            segment.SetPositionAndRotation((from + to) * .5f, Quaternion.FromToRotation(Vector3.up, axis));
            segment.localScale = new Vector3(width, (axis.magnitude + width * .4f) * .5f, width);
        }

        private Transform CreateArm(string name, Material material)
        {
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = name;
            visual.transform.SetParent(transform, false);
            Collider collider = visual.GetComponent<Collider>();
            collider.enabled = false;
            Object.Destroy(collider);
            visual.GetComponent<Renderer>().sharedMaterial = material;
            return visual.transform;
        }

        private void PlaceDesktopArm(Glove glove, Transform forearm, Transform upperArm, float side, bool visible)
        {
            if (forearm == null) return;
            forearm.gameObject.SetActive(visible);
            upperArm.gameObject.SetActive(visible);
            if (!visible) return;
            Transform model = glove.ModelHitShape != null ? glove.ModelHitShape.transform : glove.transform;
            Vector3 wrist = model.TransformPoint(new Vector3(0f, 0f, -.15f));
            Vector3 shoulder = head.position + transform.TransformDirection(new Vector3(side * .18f, -.27f, -.08f));
            float extension = Mathf.InverseLerp(.45f, .93f, Vector3.Distance(shoulder, wrist));
            Vector3 elbow = Vector3.Lerp(shoulder, wrist, .5f) + transform.TransformDirection(
                new Vector3(side * .085f, -Mathf.Lerp(.17f, .035f, extension), 0f));
            PlaceSegment(forearm, elbow, wrist, .095f);
            PlaceSegment(upperArm, shoulder, elbow, .135f);
        }

        private void RefreshRenderedHead()
        {
            if (XRSettings.isDeviceActive) headPose.Apply(head);
        }

        private static void SetVisible(Renderer[] renderers, bool visible)
        {
            foreach (Renderer renderer in renderers) renderer.enabled = visible;
        }

        private bool InGuard(Transform hand)
        {
            Vector3 position = head.InverseTransformPoint(hand.position);
            return Mathf.Abs(position.x) < .38f && position.y >= (Simulating ? -.145f : -.37f) && position.y < .13f &&
                position.z > .06f && position.z < .5f;
        }

        private void UpdateSlip(Keyboard keys, float delta)
        {
            desktopSlip.Step(keys != null && keys.qKey.isPressed, keys != null && keys.eKey.isPressed, delta);
        }

        private void UpdateDesktopPose()
        {
            Keyboard keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame && match != null)
                match.TogglePause();
            bool canFight = player.CanFight;
            bool capture = canFight && HasFocus && Mouse.current != null;
            bool alreadyCaptured = mouseCaptured && Cursor.lockState == CursorLockMode.Locked;
            CaptureMouse(capture);
            if (capture && alreadyCaptured)
            {
                Vector2 look = Mouse.current.delta.ReadValue() * MouseSensitivity;
                yaw = Mathf.Repeat(yaw + look.x + 180f, 360f) - 180f;
                pitch = Mathf.Clamp(pitch - look.y, -65f, 65f);
            }
            transform.rotation = startRotation * Quaternion.Euler(0f, yaw, 0f);

            if (match != null && match.Match.IsPaused) return;
            float delta = Time.unscaledDeltaTime;
            bool hasInput = canFight && HasFocus && keys != null;
            UpdateSlip(hasInput ? keys : null, delta);
            bool crouching = hasInput && keys.cKey.isPressed;
            bool guard = hasInput && (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed);
            crouchBlend = Mathf.MoveTowards(crouchBlend, crouching ? 1f : 0f, delta * 3.5f);
            Vector2 input = keys == null ? Vector2.zero : new Vector2(
                Axis(keys.aKey.isPressed, keys.dKey.isPressed), Axis(keys.sKey.isPressed, keys.wKey.isPressed));
            Move(input, transform.forward, transform.position, canFight && HasFocus, delta, MovementScale());
            float speed = moveVelocity.magnitude;
            stride = Mathf.Repeat(stride + speed * delta * 1.85f, 1f);
            moving = Mathf.MoveTowards(moving, Mathf.Clamp01(speed / MoveSpeed), delta * 5f);

            if (!hasInput) CancelDesktopPunches();
            else ReadDesktopPunches(keys, guard, crouching);
            bool defending = guard && leftStrike == null && rightStrike == null;
            player.SetDefending(defending, crouchBlend > .6f);
            // Keep the covering hand(s) up through an attack, then return to the held stance.
            bool cover = guard || (hasInput && (leftStrike != null || rightStrike != null));
            guardBlend = Mathf.MoveTowards(guardBlend, cover ? 1f : 0f, delta * (cover ? 8f : 5f));
            float sway = Mathf.Sin(stride * Mathf.PI * 2f) * moving * .014f;
            float bob = (Mathf.Cos(stride * Mathf.PI * 4f) - 1f) * moving * .009f;
            float breathe = Mathf.Sin(Time.unscaledTime * 2.2f) * .008f;
            // Ease into a deeper squat only while aiming at the floor on desktop.
            lowAim = Mathf.MoveTowards(lowAim, Mathf.InverseLerp(24f, 58f, pitch), delta * 5f);
            float drop = Mathf.SmoothStep(0f, CrouchDrop + .31f * Mathf.SmoothStep(0f, 1f, lowAim), crouchBlend);
            head.localPosition = new Vector3(sway + desktopSlip.Offset,
                1.68f + bob + breathe - guardBlend * .055f - drop - desktopSlip.Drop,
                -.025f * player.GuardImpact);
            head.localRotation = Quaternion.Euler(pitch, 0f, desktopSlip.Roll);
            AnimateHand(leftAnchor, -1f, ref leftTime, leftStrike, delta);
            AnimateHand(rightAnchor, 1f, ref rightTime, rightStrike, delta);
        }

        private float MovementScale() => Mathf.Lerp(1f, CrouchMoveScale, crouchBlend);

        private void Move(Vector2 input, Vector3 forward, Vector3 pivot, bool enabled, float delta, float speedScale)
        {
            if (!enabled || delta <= 0f)
            {
                moveVelocity = Vector3.zero;
                return;
            }
            input = Vector2.ClampMagnitude(input, 1f);
            Vector3 planarForward = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            if (planarForward.sqrMagnitude < .5f) planarForward = transform.forward;
            Vector3 right = Vector3.Cross(Vector3.up, planarForward);
            Vector3 desired = (right * input.x + planarForward * input.y) * (MoveSpeed * speedScale);
            moveVelocity = Vector3.MoveTowards(moveVelocity, desired, (input.sqrMagnitude > 0f ? 8f : 12f) * delta);
            Vector3 step = moveVelocity * delta;
            if (opponent != null)
            {
                Vector3 away = Vector3.ProjectOnPlane(pivot - opponent.position, Vector3.up);
                float distance = away.magnitude;
                Vector3 outward = distance > .001f ? away / distance : -planarForward;
                float inward = Vector3.Dot(step, outward);
                step += outward * Mathf.Max(0f, -inward - Mathf.Max(0f, distance - .55f));
            }
            if (step.sqrMagnitude < .00000001f) return;

            Vector3 applied = RingMovement.LimitStep(ringFloor, pivot, step, .38f) - pivot;
            transform.position += applied;
            moveVelocity = applied / delta;
        }

        private void ReadDesktopPunches(Keyboard keys, bool guard, bool crouch)
        {
            bool useMouse = Mouse.current != null && Cursor.lockState == CursorLockMode.Locked;
            bool left = keys.jKey.wasPressedThisFrame || (useMouse && Mouse.current.leftButton.wasPressedThisFrame);
            bool right = keys.kKey.wasPressedThisFrame || (useMouse && Mouse.current.rightButton.wasPressedThisFrame);
            if (queuedHand.HasValue)
            {
                if (Time.unscaledTime > queuedUntil || left || right || (guard && queuedKind == StrikeKind.Punch))
                    queuedHand = null;
                else if (Time.unscaledTime >= nextStrikeAt &&
                    (queuedHand == HandSide.Left ? leftStrike : rightStrike) == null)
                {
                    var hand = queuedHand.Value;
                    queuedHand = null;
                    StartPunch(hand, queuedKind);
                }
            }
            if (crouch)
            {
                pendingHook = null;
                if (left) StartPunch(HandSide.Left, StrikeKind.Punch);
                if (right) StartPunch(HandSide.Right, StrikeKind.Punch);
                return;
            }
            if (pendingHook.HasValue && (!guard || Time.unscaledTime >= hookDeadline))
            {
                StartPunch(pendingHook.Value, StrikeKind.Hook);
                pendingHook = null;
            }
            if (guard)
            {
                bool chord = (left && right) || (left && pendingHook == HandSide.Right) ||
                    (right && pendingHook == HandSide.Left);
                if (chord && leftStrike == null && rightStrike == null)
                {
                    pendingHook = null;
                    StartPunch(HandSide.Right, StrikeKind.Uppercut);
                }
                else if ((left || right) && !pendingHook.HasValue && leftStrike == null && rightStrike == null)
                {
                    pendingHook = left ? HandSide.Left : HandSide.Right;
                    hookDeadline = Time.unscaledTime + .075f;
                }
                return;
            }
            if (left) StartPunch(HandSide.Left, StrikeKind.Punch);
            if (right) StartPunch(HandSide.Right, StrikeKind.Punch);
        }

        private void StartPunch(HandSide side, StrikeKind kind)
        {
            bool left = side == HandSide.Left;
            // One short buffer lets a well-timed cross follow the jab. Never extend
            // both hands simultaneously, even if both keys arrive on one frame.
            float now = Time.unscaledTime;
            if (now < nextStrikeAt || (left ? leftStrike : rightStrike) != null)
            {
                if (nextStrikeAt - now <= .11f)
                {
                    queuedHand = side;
                    queuedKind = kind;
                    queuedUntil = now + .11f;
                }
                return;
            }
            Glove glove = left ? leftPunch.glove : rightPunch.glove;
            float damage = kind switch
            {
                StrikeKind.Uppercut => 23f,
                StrikeKind.Hook => 20f,
                _ => 16f
            };
            var punch = new Punch(side, 4.8f, damage, glove.matchBridge, glove, kind);
            if (!match.CommitSwing(punch))
            {
                Notice(match.Blue.Exhausted ? "Đuối sức • Hãy đỡ hoặc né" : "Không đủ thể lực cho đòn này");
                return;
            }
            nextStrikeAt = now + (kind == StrikeKind.Punch ? .245f : .33f);
            Quaternion rotation = glove.HitRotation;
            if (left) { leftStrike = punch; leftTime = 0f; leftPrevious = glove.Center; leftPreviousRotation = rotation; }
            else { rightStrike = punch; rightTime = 0f; rightPrevious = glove.Center; rightPreviousRotation = rotation; }
        }

        private void AnimateHand(Transform anchor, float side, ref float elapsed, Punch strike, float delta)
        {
            if (strike != null) elapsed += delta;
            SetDesktopHand(anchor, side, elapsed, strike?.Kind ?? StrikeKind.Punch);
        }

        private void LandDesktopPunch(Glove glove, ref Punch strike, ref float elapsed,
            ref Vector3 previousCenter, ref Quaternion previousRotation)
        {
            if (strike == null) return;
            const float contactStart = .065f;
            float previous = Mathf.Max(0f, elapsed - Time.unscaledDeltaTime);
            Vector3 center = glove.Center;
            Quaternion rotation = glove.HitRotation;
            // Sweep the actual rendered glove path, not a newly reconstructed path
            // using the current camera angle. Turning during a strike cannot teleport its collider.
            if (elapsed >= contactStart && previous < PunchExtension)
            {
                float interval = Mathf.Max(.0001f, elapsed - previous);
                float begin = Mathf.Clamp01((contactStart - previous) / interval);
                float end = Mathf.Clamp01((PunchExtension - previous) / interval);
                glove.ResolveMovingContacts(strike, Vector3.Lerp(previousCenter, center, begin),
                    Vector3.Lerp(previousCenter, center, end),
                    Quaternion.Slerp(previousRotation, rotation, begin), Quaternion.Slerp(previousRotation, rotation, end));
                // Mirror the extension curve at the actual point of contact.
                if (strike.Connected && elapsed < PunchExtension)
                {
                    float progress = Mathf.InverseLerp(.045f, PunchExtension, elapsed);
                    elapsed = PunchExtension + (1f - progress) * PunchRetraction;
                }
            }
            previousCenter = center;
            previousRotation = rotation;
            if (elapsed < PunchExtension + PunchRetraction) return;
            strike.End();
            strike = null;
            elapsed = -1f;
        }

        private void CancelDesktopPunches()
        {
            leftStrike?.End();
            rightStrike?.End();
            leftStrike = rightStrike = null;
            leftTime = rightTime = -1f;
            queuedHand = null;
            nextStrikeAt = 0f;
            pendingHook = null;
        }

        private void SetDesktopHand(Transform anchor, float side, float elapsed, StrikeKind kind)
        {
            float reach = ReachAt(elapsed);
            float chamber = elapsed < 0f ? 0f : Mathf.Sin(Mathf.Clamp01(elapsed / .092f) * Mathf.PI);
            float bounce = Mathf.Sin((stride + side * .13f) * Mathf.PI * 2f) * moving * .019f;
            float cover = Mathf.SmoothStep(0f, 1f, guardBlend);
            float recoil = player.GuardImpact * cover;
            // Camera-relative cheek guard: inward elbows, upright gloves, clear central sightline.
            Vector3 raised = new Vector3((.185f + .012f * crouchBlend) * side,
                Mathf.Lerp(-.025f, -.135f, crouchBlend) + .018f * recoil, .38f - .045f * recoil);
            Quaternion aim = head.localRotation;
            Quaternion cameraToAim = Quaternion.Inverse(aim) * head.localRotation;
            Vector3 stance = Vector3.Lerp(new Vector3(.252f * side, -.228f, .41f), cameraToAim * raised, cover);
            Vector3 contact = new Vector3(.015f * side, 0f, 1.03f);
            Vector3 bend = (stance + contact) * .5f;
            if (kind == StrikeKind.Hook)
            {
                contact = new Vector3(-side * .07f, -.10f, .93f);
                bend = new Vector3(side * .69f, -.15f, .78f);
                stance.x += side * .12f * chamber;
            }
            else if (kind == StrikeKind.Uppercut)
            {
                contact = new Vector3(side * .018f, .035f, .94f);
                bend = new Vector3(side * .15f, -.57f, .77f);
                stance.y -= .17f * chamber;
            }
            Quaternion strikeRotation = aim * Quaternion.Euler(kind == StrikeKind.Uppercut ? -58f : 4f,
                side * (kind == StrikeKind.Hook ? -64f : 2f), side * (kind == StrikeKind.Hook ? -34f : 2f));
            Glove glove = side < 0f ? leftPunch.glove : rightPunch.glove;
            if (kind == StrikeKind.Punch)
            {
                Vector3 centerOffset = anchor.InverseTransformPoint(glove.Center);
                Vector3 offset = strikeRotation * centerOffset;
                Vector3 rayOrigin = head.position + head.right * (.015f * side);
                Vector3 wristOffset = transform.rotation * (strikeRotation * new Vector3(0f, 0f, -.15f) - offset);
                float distance = bodyPose != null
                    ? bodyPose.ReachableAimDistance(rayOrigin, head.forward, wristOffset, side, 1.03f)
                    : 1.03f;
                // Aim the glove's volume centre, not its wrist or the camera's planar heading.
                contact = Quaternion.Inverse(aim) * (transform.InverseTransformPoint(rayOrigin + head.forward * distance)
                    - head.localPosition - offset);
                bend = (stance + contact) * .5f;
            }
            Vector3 pose = Vector3.Lerp(Vector3.Lerp(stance, bend, reach), Vector3.Lerp(bend, contact, reach), reach);
            pose.y += bounce * (1f - reach);
            pose.z -= chamber * .075f;
            anchor.localPosition = head.localPosition + aim * pose;
            Quaternion resting = aim * Quaternion.Euler(-18f, side * 12f, side * -13f);
            Quaternion guarding = head.localRotation * Quaternion.Euler(-60f, side * -12f, side * -14f);
            anchor.localRotation = Quaternion.Slerp(Quaternion.Slerp(resting, guarding, cover), strikeRotation, reach);
            if (bodyPose != null) bodyPose.ConstrainHand(anchor, side, reach);
        }

        private static float ReachAt(float elapsed) => elapsed < 0f ? 0f : elapsed < PunchExtension
            ? Mathf.SmoothStep(0f, 1f, (elapsed - .045f) / (PunchExtension - .045f))
            : Mathf.SmoothStep(1f, 0f, (elapsed - PunchExtension) / PunchRetraction);

        private void ResetPreview(float _)
        {
            CancelDesktopPunches();
            if (!IsXR()) ResetDesktopPosition();
            simulator?.Reset();
            guardBlend = moving = stride = crouchBlend = 0f;
            moveVelocity = Vector3.zero;
            leftPunch.ResetSampling();
            rightPunch.ResetSampling();
        }

        private void ResetDesktopPosition()
        {
            if (IsXR()) return;
            desktopSlip = default;
            yaw = pitch = lowAim = 0f;
            transform.SetPositionAndRotation(startPosition, startRotation);
        }

        private void CaptureMouse(bool capture)
        {
            if (capture == mouseCaptured && (!capture || Cursor.lockState == CursorLockMode.Locked)) return;
            mouseCaptured = capture;
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture;
        }

        private static bool IsXR() => XRSettings.isDeviceActive || Application.platform == RuntimePlatform.Android;
        private static float Axis(bool negative, bool positive) => (positive ? 1f : 0f) - (negative ? 1f : 0f);

        private sealed class PoseActions
        {
            private readonly InputAction position, rotation, tracked;

            public PoseActions(InputActionMap map, string prefix)
            {
                position = map.FindAction(prefix + "Position", true);
                rotation = map.FindAction(prefix + "Rotation", true);
                tracked = map.FindAction(prefix + "Tracked", true);
            }

            internal bool Tracked => tracked.IsPressed() && position.controls.Count != 0 && rotation.controls.Count != 0;

            public bool Apply(Transform target)
            {
                if (!Tracked) return false;
                target.SetLocalPositionAndRotation(position.ReadValue<Vector3>(), rotation.ReadValue<Quaternion>());
                return true;
            }
        }
    }
}
