using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.XR.OpenXR.Features.Interactions;
using VRBoxing.Duy;
using VRBoxing.Khoa;
using VRBoxing.Phung;

namespace VRBoxing.Integration.Editor
{
    // Run with -batchmode -executeMethod VRBoxing.Integration.Editor.IntegratedSmokeChecks.Run
    // The runner exits on its own after Play Mode has tested the actual scene.
    [InitializeOnLoad]
    public static class IntegratedSmokeChecks
    {
        private const string Running = "VRBoxing.Integration.SmokeRunning";
        private static GameManager manager;
        private static Fighter player, enemy;
        private static EnemyAI ai;
        private static HitBox head, body, playerHead, playerBody;
        private static Glove glove;
        private static Vector3 dragStart, slipPivot, slipHead;
        private static Vector3 enemySpawn, playerHeadStart, playerBodyStart, bodyAtRoundStart;
        private static int stage, frame, scoreAfterPunch;
        private static double deadline;
        private static PlayerTracking controls;
        private static Keyboard testKeyboard;
        private static Mouse testMouse;
        private static float pausedAt;
        private static float scenarioAt, healthBeforeFoot;
        private static bool sawDamageTrail;

        static IntegratedSmokeChecks()
        {
            if (SessionState.GetBool(Running, false)) Attach();
        }

        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use a batch Unity Editor process.");
            StartChecks();
        }

        [MenuItem("VR Boxing/Integration/Test Integrated Combat")]
        private static void RunInEditor()
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            StartChecks();
        }

        private static void StartChecks()
        {
            EditorSceneManager.OpenScene(IntegratedSceneTools.ScenePath);
            stage = frame = scoreAfterPunch = 0;
            SessionState.SetBool(Running, true);
            Attach();
            EditorApplication.EnterPlaymode();
        }

        private static void Attach()
        {
            deadline = EditorApplication.timeSinceStartup + 70d;
            EditorApplication.update -= Update;
            EditorApplication.update += Update;
        }

        private static void Update()
        {
            try
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Timed out at stage " + stage);
                if (!EditorApplication.isPlaying || Time.frameCount < 3 || Time.frameCount == frame) return;
                frame = Time.frameCount;
                switch (stage)
                {
                    case 0: CheckSceneAndPunch(); break;
                    case 1: CheckGuardAndDeduplication(); break;
                    case 2: CheckPauseAndReset(); break;
                    case 3: CheckMovement(); break;
                    case 4:
                        // Adaptive AI is no longer expected to use a fixed attack order.
                        if (player.CurrentHealth == player.MaxHealth || manager.Match.PlayerHealth == player.MaxHealth) return;
                        Require(manager.Match.PlayerHealth == player.CurrentHealth && manager.Match.EnemyScore > 0,
                            "Adaptive AI must land a physical attack and propagate its damage and score.");
                        Debug.Log("INTEGRATION PASS: adaptive AI landed a physical attack and updated HUD state");
                        StartBoxingChecks();
                        break;
                    default: CheckBoxingInput(); break;
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Finish(1);
            }
        }

        private static void CheckSceneAndPunch()
        {
            Shader skin = Resources.Load<Shader>("VRBoxingModels/BoxingModel");
            Require(skin != null && !ShaderUtil.ShaderHasError(skin), "Boxing materials must compile");
            manager = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            var tracking = UnityEngine.Object.FindFirstObjectByType<PlayerTracking>();
            player = tracking.player;
            playerHead = tracking.headHitBox;
            playerBody = tracking.bodyHitBox;
            ai = UnityEngine.Object.FindFirstObjectByType<EnemyAI>();
            enemy = ai.aiFighter;
            head = enemy.GetComponentsInChildren<HitBox>().Single(box => box.zone == HitZone.Head);
            body = enemy.GetComponentsInChildren<HitBox>().Single(box => box.name == "BodyHitBox");
            PunchDetector detector = tracking.leftPunch;
            glove = detector.glove;
            Require(enemy.animator != null && enemy.animator.isHuman && ai.animator == enemy.animator &&
                enemy.animator.isInitialized && enemy.animator.runtimeAnimatorController != null,
                "The integrated opponent uses the imported Humanoid Avatar and controller");
            if (Resources.Load<GameObject>("VRBoxingModels/AImodel") != null)
                Require(enemy.animator.gameObject.name == "AImodel" && enemy.animator.GetComponentsInChildren<SkinnedMeshRenderer>()
                    .Any(part => part.sharedMaterial != null && part.sharedMaterial.mainTexture != null),
                    "The supplied AI model is skinned and uses its original color texture");
            if (Resources.Load<GameObject>("VRBoxingModels/player") != null)
            {
                var avatar = tracking.GetComponentsInChildren<Animator>().SingleOrDefault(candidate => candidate.name == "Player Avatar");
                Require(avatar != null && avatar.isHuman && avatar.avatar.isValid && avatar.GetComponentsInChildren<SkinnedMeshRenderer>()
                    .Any(part => part.sharedMesh != null && part.sharedMaterial != null && part.sharedMaterial.mainTexture != null),
                    "The supplied player uses a textured Humanoid with first-person IK");
            }
            Require(enemy.animator.runtimeAnimatorController.animationClips.Select(clip => clip.name)
                .ToHashSet().IsSupersetOf(new[] { "Idle", "Center Block", "Lead Jab", "Head Hit", "Hit To Body", "Knocked Out" }),
                "The controller resolves each imported combat clip");
            Require(head.transform.parent == enemy.animator.GetBoneTransform(HumanBodyBones.Head) &&
                body.transform.parent == enemy.animator.GetBoneTransform(HumanBodyBones.Chest) &&
                enemy.GetComponentsInChildren<HitBox>().Any(box => box.name == "AbdomenHitBox" &&
                    box.transform.parent == enemy.animator.GetBoneTransform(HumanBodyBones.Spine)),
                "Head, chest and abdomen hitboxes follow the humanoid skeleton");
            Require(head.GetComponents<BoxCollider>().Length == 3 && body.GetComponents<BoxCollider>().Length == 3,
                "Head and chest use three mesh-fitted cross-sections");
            Require(head.GetComponent<BoxCollider>().size.sqrMagnitude > 0f &&
                body.GetComponent<BoxCollider>().size.sqrMagnitude > 0f, "Mesh-fitted hitboxes have a nonzero size");
            Require(ai.ringFloor.parent.Cast<Transform>().Count(piece => piece.name == "Near rope") == 3,
                "The near side has three ropes");
            foreach (var rig in new[] { enemy.animator, tracking.GetComponentInChildren<Animator>() })
            {
                if (rig == null) continue;
                foreach (var bone in new[] { HumanBodyBones.Hips, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg,
                    HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot,
                    HumanBodyBones.LeftToes, HumanBodyBones.RightToes })
                {
                    Transform joint = rig.GetBoneTransform(bone);
                    if (joint == null && (bone == HumanBodyBones.LeftToes || bone == HumanBodyBones.RightToes)) continue;
                    HitBox part = joint.GetComponentsInChildren<HitBox>().FirstOrDefault(h => h.transform.parent == joint);
                    Require(part != null && part.GetComponents<BoxCollider>().Length == 5 &&
                        part.GetComponents<BoxCollider>().All(c => c.isTrigger && c.size.sqrMagnitude > 0f),
                        rig.name + " missing fitted sections for " + bone);
                }
            }
            Require(Enum.GetNames(typeof(StrikeKind)).SequenceEqual(new[] { "Punch", "Hook", "Uppercut" }),
                "Only boxing punches can be issued");
            Require(tracking.leftPunch.glove.GetComponentsInChildren<MeshRenderer>().Any(renderer =>
                renderer.enabled && renderer.GetComponent<MeshFilter>().sharedMesh != null) &&
                tracking.rightPunch.glove.GetComponentsInChildren<MeshRenderer>().Any(renderer =>
                renderer.enabled && renderer.GetComponent<MeshFilter>().sharedMesh != null),
                "Both tracked hands render the imported glove meshes");
            Require(UnityEngine.Object.FindFirstObjectByType<UIManager>().Canvas != null, "HUD is built");
            Require(UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length == 1,
                "Scene has a single AudioListener");
            Require(Physics.GetIgnoreLayerCollision(glove.gameObject.layer, playerBody.gameObject.layer),
                "Player glove is isolated from own hitboxes");
            Require(!Physics.GetIgnoreLayerCollision(glove.gameObject.layer, body.gameObject.layer),
                "Player glove can contact the enemy layer");

            CheckTouchBindings(tracking.actions);

            tracking.enabled = false; // This check drives the same pose-to-punch path without hardware.
            CheckDesktopGuardPose(tracking);
            Require(!body.OnHit(MakePunch(10f)), "Menu must reject damage");
            manager.settings.CountdownSeconds = 0f;
            manager.settings.Difficulty = Difficulty.Easy;
            manager.StartMatch();
            Require(manager.Blue.Value == 100 && manager.Red.Value == 100, "Fresh stamina in both corners");
            Require(player.CanFight && enemy.CanFight, "Both fighters were enabled through FighterBridge");
            enemySpawn = enemy.transform.position;
            playerBodyStart = playerBody.transform.position;
            playerHeadStart = playerHead.transform.position;
            Vector3 target = body.transform.position;
            Transform hand = glove.transform.parent;
            hand.position = new Vector3(target.x, target.y, .18f);
            detector.Sample(true, .02f);
            detector.Sample(true, .02f);
            for (int i = 1; i <= 7; i++)
            {
                hand.position = new Vector3(target.x, target.y, Mathf.Lerp(.18f, target.z, i / 7f));
                detector.Sample(true, .02f);
            }
            Require(enemy.CurrentHealth < enemy.MaxHealth && player.Combo == 1, "Tracked punch applies exactly one hit");
            Require(manager.Blue.Value < 100 && manager.Red.Value == 100, "One XR swing charges only the player");
            Require(detector.Current != null && !head.OnHit(detector.Current), "Same GUID cannot hit head after body");
            Require(!playerBody.OnHit(detector.Current), "Same-side hit must be rejected even if called directly");
            detector.ResetSampling();
            Debug.Log("INTEGRATION PASS: scene, physics layers, swept punch, cross-zone dedupe and self-hit rejection");
            stage++;
        }

        private static void CheckGuardAndDeduplication()
        {
            Require(manager.Match.PlayerScore == 10 && manager.Match.EnemyHealth == enemy.CurrentHealth,
                "Exactly one score update and correct health snapshot after punch");
            scoreAfterPunch = manager.Match.PlayerScore;
            float oldHealth = enemy.CurrentHealth;
            enemy.SetDefending(true);
            Punch punch = MakePunch(10f);
            var cover = enemy.GetComponentsInChildren<HitBox>().First(box => box.name == "GloveHitBox");
            Require(cover.OnHit(punch) && !head.OnHit(punch), "Guard contact intercepts a strike once");
            Require(Mathf.Approximately(enemy.CurrentHealth, oldHealth - Mathf.Round(10f * cover.DamageMultiplier * enemy.guardDamageMultiplier)),
                "Only the contacted guard surface reduces damage");
            stage++;
        }

        private static void CheckDesktopGuardPose(PlayerTracking tracking)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var blend = typeof(PlayerTracking).GetField("guardBlend", flags);
            var pose = typeof(PlayerTracking).GetMethod("SetDesktopHand", flags);
            void SetPose(float time, StrikeKind kind)
            {
                pose.Invoke(tracking, new object[] { tracking.leftAnchor, -1f, time, kind });
                pose.Invoke(tracking, new object[] { tracking.rightAnchor, 1f, -1f, StrikeKind.Punch });
            }
            blend.SetValue(tracking, 0f);
            SetPose(-1f, StrikeKind.Punch);
            float idleY = tracking.head.InverseTransformPoint(tracking.leftPunch.glove.Center).y;
            blend.SetValue(tracking, 1f);
            SetPose(-1f, StrikeKind.Punch);
            Vector3 left = tracking.head.InverseTransformPoint(tracking.leftPunch.glove.Center);
            Vector3 right = tracking.head.InverseTransformPoint(tracking.rightPunch.glove.Center);
            Require(left.y > idleY + .15f && Mathf.Abs(left.y - right.y) < .03f && left.x < -.1f && right.x > .1f,
                "Both raised gloves cover the sides of the face");
            SetPose(.17f, StrikeKind.Hook);
            Require(Vector3.Distance(tracking.head.InverseTransformPoint(tracking.rightPunch.glove.Center), right) < .001f,
                "Non-striking hand stays in guard during a hook");
            SetPose(.41f, StrikeKind.Hook);
            Require(Vector3.Distance(tracking.head.InverseTransformPoint(tracking.leftPunch.glove.Center), left) < .001f,
                "The striking hand retracts into guard");
            blend.SetValue(tracking, 0f);
            SetPose(-1f, StrikeKind.Punch);
            Quaternion initialRotation = tracking.head.localRotation;
            foreach (float angle in new[] { -35f, 28f })
            {
                tracking.head.localRotation = Quaternion.Euler(angle, 0f, 0f);
                SetPose(.17f, StrikeKind.Punch);
                Vector3 offset = tracking.leftPunch.glove.Center - tracking.head.position;
                Require(Vector3.Cross(tracking.head.forward, offset).magnitude < .06f,
                    "Straight glove centre follows full vertical view angle " + angle);
            }
            tracking.head.localRotation = initialRotation;
            SetPose(-1f, StrikeKind.Punch);
            Debug.Log("INTEGRATION PASS: both hands raise, the covering hand stays up, and the hook returns to guard");
        }

        private static void CheckPauseAndReset()
        {
            Require(manager.Match.PlayerScore == scoreAfterPunch + 2, "Guarded glove gives reduced points");
            Require(manager.Match.EnemyHealth == enemy.CurrentHealth, "Guard damage reached the HUD state");
            manager.SetPaused(true);
            Require(!body.OnHit(MakePunch(10f)) && player.gameObject.activeInHierarchy, "Pause blocks combat without disabling Player");
            manager.SetPaused(false);
            enemy.SetDefending(true);
            float exposed = enemy.CurrentHealth;
            Require(head.OnHit(MakePunch(8f)) &&
                Mathf.Approximately(enemy.CurrentHealth, exposed - Mathf.Round(8f * head.DamageMultiplier)),
                "An exposed head receives full damage even with guard held");
            int scoreBeforeReset = manager.Match.PlayerScore;
            manager.Match.Tick(manager.Match.TimeLeft);
            Require(manager.Match.Phase == MatchPhase.Rest, "Round entered rest");
            manager.Match.Tick(manager.settings.RestSeconds);
            Require(manager.Match.CurrentRound.Number == 2 && enemy.CurrentHealth == enemy.MaxHealth &&
                manager.Match.EnemyHealth == enemy.MaxHealth && player.Combo == 0 &&
                manager.Match.PlayerScore == scoreBeforeReset, "Round reset restores fighter and HUD health while preserving score");
            Require(manager.Blue.Value == 100 && manager.Red.Value == 100, "Stamina resets for the next round");
            Debug.Log("INTEGRATION PASS: guard multiplier and points, pause gate, round reset and retained score");
            bodyAtRoundStart = body.transform.position;
            playerBody.transform.position = playerBodyStart + new Vector3(3f, 0f, 2f);
            playerHead.transform.position = playerHeadStart + new Vector3(3f, 0f, 2f);
            stage++;
        }

        private static void CheckMovement()
        {
            if (Vector3.Distance(enemy.transform.position, enemySpawn) < .12f) return;
            Require(body.transform.IsChildOf(enemy.transform) &&
                Vector3.Distance(body.transform.position, bodyAtRoundStart) > .04f,
                "The model and hitboxes travel with the opponent");
            Vector3 local = ai.ringFloor.InverseTransformPoint(enemy.transform.position);
            Require(Mathf.Abs(local.x) < .5f && Mathf.Abs(local.z) < .5f,
                "Opponent movement stays inside the ring");
            manager.SetPaused(true);
            Require(ai.PlanarVelocity == Vector3.zero, "Pause stops opponent movement");
            playerBody.transform.position = playerBodyStart;
            playerHead.transform.position = playerHeadStart;
            manager.SetPaused(false);
            Debug.Log("INTEGRATION PASS: opponent advances, carries its hitboxes and stops on pause");
            stage++;
        }

        private static Punch MakePunch(float damage) => new Punch(glove.side, 3f, damage, player.matchBridge, glove);

        private static void StartBoxingChecks()
        {
            controls = UnityEngine.Object.FindFirstObjectByType<PlayerTracking>(FindObjectsInactive.Include);
            manager.ReturnToMenu();
            controls.enabled = true;
            manager.StartMatch();
            ai.enabled = false;
            Vector3 forward = controls.transform.forward;
            enemy.transform.SetPositionAndRotation(controls.transform.position + forward * .72f,
                Quaternion.LookRotation(-forward));
            sawDamageTrail = false;
            testKeyboard = InputSystem.AddDevice<Keyboard>();
            testKeyboard.MakeCurrent();
            QueueKeys(Key.F, Key.Space);
        }

        private static void QueueKeys(params Key[] keys)
        {
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(keys));
            scenarioAt = Time.unscaledTime;
            stage++;
        }

        private static void CheckBoxingInput()
        {
            if (stage == 5) Require(controls.head.localPosition.y < 1.75f, "Camera stays grounded");
            if (stage == 7 && !sawDamageTrail && enemy.CurrentHealth < enemy.MaxHealth)
            {
                var hud = UnityEngine.Object.FindFirstObjectByType<UIManager>().Canvas;
                sawDamageTrail = hud.GetComponentsInChildren<RectTransform>().Any(track =>
                    track.name == "Health track" &&
                    ((RectTransform)track.Find("Damage trail")).anchorMax.x > ((RectTransform)track.Find("Health fill")).anchorMax.x &&
                    track.Find("Health lost").GetComponent<UnityEngine.UI.Text>().text.StartsWith("−"));
            }
            if (Time.unscaledTime - scenarioAt < .55f) return;
            switch (stage)
            {
                case 5:
                    Require(enemy.CurrentHealth == enemy.MaxHealth, "Unused keys cannot damage a fighter");
                    QueueKeys(Key.C, Key.G, Key.LeftShift);
                    break;
                case 6:
                    Require(controls.CrouchWeight > .95f && player.IsLowGuard &&
                        enemy.CurrentHealth == enemy.MaxHealth && manager.Match.PlayerScore == 0,
                        "Low guard works and does not trigger an attack");
                    QueueKeys(Key.C, Key.J);
                    break;
                case 7:
                    Require(enemy.CurrentHealth < enemy.MaxHealth && manager.Match.PlayerScore > 0 &&
                        manager.Match.PlayerScore <= 14 && sawDamageTrail, "Crouching jab and animated damage feedback");
                    scoreAfterPunch = manager.Match.PlayerScore;
                    QueueKeys();
                    break;
                case 8:
                    Require(controls.CrouchWeight < .05f, "Returns to standing stance");
                    QueueKeys(Key.K);
                    break;
                case 9:
                    Require(manager.Match.PlayerScore > scoreAfterPunch && manager.Match.PlayerScore <= scoreAfterPunch + 14,
                        "Standing right punch connects exactly once");
                    var foot = enemy.animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                    Vector3 toFoot = foot.position - controls.transform.position;
                    enemy.transform.position += controls.transform.forward * .61f - Vector3.ProjectOnPlane(toFoot, Vector3.up);
                    typeof(PlayerTracking).GetField("pitch", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(controls, 62f);
                    healthBeforeFoot = enemy.CurrentHealth;
                    scoreAfterPunch = manager.Match.PlayerScore;
                    QueueKeys(Key.C);
                    break;
                case 10:
                    Require(controls.head.localPosition.y < 1f, "Looking down deepens the desktop crouch");
                    QueueKeys(Key.C, Key.J);
                    break;
                case 11:
                    Require(enemy.LastHitZone == HitZone.Foot && enemy.CurrentHealth == healthBeforeFoot - 2f &&
                        manager.Match.PlayerScore == scoreAfterPunch + 2, "Foot punch should hit once for 2 HP, got " +
                        enemy.LastHitZone + " for " + (healthBeforeFoot - enemy.CurrentHealth));
                    Debug.Log("INTEGRATION PASS: crouch and punch to the foot, damage trail and floating HP");
                    enemy.transform.position += controls.transform.right * 1.2f;
                    QueueKeys(Key.C);
                    break;
                case 12:
                    QueueKeys(Key.C, Key.K);
                    break;
                case 13:
                    Require(enemy.CurrentHealth == healthBeforeFoot - 2f && manager.Match.PlayerScore == scoreAfterPunch + 2,
                        "A low punch outside the model must miss");
                    Require(BarsSettled(), "Damage trails and labels settle after a miss");
                    manager.ReturnToMenu();
                    manager.StartMatch();
                    CheckRegionDamage();
                    QueueKeys();
                    break;
                case 14:
                    Require(!BarsSettled(), "Burst of hits shows damage");
                    manager.ReturnToMenu();
                    manager.StartMatch();
                    QueueKeys();
                    break;
                case 15:
                    Require(BarsSettled() && enemy.CurrentHealth == enemy.MaxHealth && manager.Match.PlayerScore == 0,
                        "Rematch clears damage feedback and restores full health");
                    Debug.Log("INTEGRATION PASS: missed low punch, burst feedback, HUD reset");
                    Require(head.OnHit(MakePunch(200f)) && enemy.IsKnockedOut && !enemy.CanFight,
                        "Knockout stops the opponent");
                    Debug.Log("INTEGRATION PASS: grounded camera, unused keys, low guard, both hands, KO");
                    QueueKeys();
                    break;
                case 16:
                    if (Time.unscaledTime - scenarioAt < 1.5f) return;
                    Require(UnityEngine.Object.FindFirstObjectByType<UIManager>().Canvas.GetComponentsInChildren<RectTransform>()
                        .Any(panel => panel.name == "Match result"), "Result card appears after the KO animation");
                    Require(manager.Match.Phase == MatchPhase.Finished && manager.Match.Winner == MatchWinner.Player,
                        "KO enters result screen");
                    manager.Replay();
                    enemy.transform.SetPositionAndRotation(controls.transform.position + controls.transform.forward * .72f,
                        Quaternion.LookRotation(-controls.transform.forward));
                    QueueKeys();
                    break;
                case 17:
                    Require(!enemy.IsKnockedOut && manager.CombatEnabled, "Replay restores combat after KO");
                    manager.SetPaused(true);
                    pausedAt = manager.Match.TimeLeft;
                    QueueKeys(Key.J);
                    break;
                case 18:
                    Require(manager.Match.TimeLeft == pausedAt && enemy.CurrentHealth == enemy.MaxHealth,
                        "Pause freezes timer and rejects attacks");
                    manager.SetPaused(false);
                    testMouse = InputSystem.AddDevice<Mouse>();
                    testMouse.MakeCurrent();
                    QueueKeys();
                    break;
                case 19:
                    InputSystem.QueueStateEvent(testMouse, new MouseState().WithButton(MouseButton.Left));
                    QueueKeys();
                    break;
                case 20:
                    Require(enemy.CurrentHealth < enemy.MaxHealth && player.Combo == 1,
                        "Left mouse button lands a single punch");
                    InputSystem.QueueStateEvent(testMouse, new MouseState().WithButton(MouseButton.Right));
                    QueueKeys();
                    break;
                case 21:
                    Require(player.Combo == 2, "Right mouse button chains a second punch");
                    InputSystem.QueueStateEvent(testMouse, new MouseState());
                    QueueKeys();
                    break;
                case 22:
                    if (Time.unscaledTime - scenarioAt < .9f) return;
                    Require(player.Combo == 0, "Combo expires without another punch");
                    Debug.Log("INTEGRATION PASS: result, replay, pause, both mouse punches and combo expiry");
                    ai.enabled = true;
                    manager.ReturnToMenu();
                    manager.SetDifficulty((int)Difficulty.Normal);
                    manager.StartMatch();
                    QueueKeys();
                    break;
                case 23:
                    if (Time.unscaledTime - scenarioAt < 9f) return;
                    Require(player.CurrentHealth < player.MaxHealth && manager.Match.EnemyScore > 0,
                        "Normal AI can reach a standing player at the default spawn");
                    Debug.Log("INTEGRATION PASS: normal AI engaged from spawn, HP remaining " + player.CurrentHealth);
                    manager.ReturnToMenu();
                    manager.SetDifficulty((int)Difficulty.Hard);
                    manager.StartMatch();
                    QueueKeys();
                    break;
                case 24:
                    if (Time.unscaledTime - scenarioAt < 7f) return;
                    Require(player.CurrentHealth < player.MaxHealth && manager.Match.EnemyScore > 0,
                        "Hard AI engages from spawn");
                    Debug.Log("INTEGRATION PASS: hard AI engaged from spawn, HP remaining " + player.CurrentHealth);
                    manager.ReturnToMenu();
                    manager.StartMatch();
                    ai.enabled = false;
                    enemy.transform.SetPositionAndRotation(controls.transform.position + controls.transform.forward * .72f,
                        Quaternion.LookRotation(-controls.transform.forward));
                    QueueKeys(Key.F2);
                    break;
                case 25:
                    Require(controls.Simulating && InputSystem.devices.Count(d => d.layout == "BoxingPoseDevice") == 3 &&
                        controls.leftAnchor.localPosition.x < -.1f && controls.rightAnchor.localPosition.x > .1f &&
                        controls.head.localPosition.y > 1.6f, "Three virtual devices supply the tracked poses");
                    QueueKeys(Key.C, Key.LeftShift);
                    break;
                case 26:
                    Require(controls.SimTarget == 0 && player.IsLowGuard && enemy.CurrentHealth == enemy.MaxHealth,
                        "Simulator crouches and guards without an accidental punch");
                    QueueKeys();
                    break;
                case 27:
                    Require(controls.SimTarget == 0 && !player.IsLowGuard && enemy.CurrentHealth == enemy.MaxHealth,
                        "Release guard without hitting");
                    QueueKeys(Key.J);
                    break;
                case 28:
                    Require(enemy.CurrentHealth < enemy.MaxHealth, "Simulated left controller connects through PunchDetector");
                    scoreAfterPunch = manager.Match.PlayerScore;
                    QueueKeys(Key.K);
                    break;
                case 29:
                    Require(manager.Match.PlayerScore > scoreAfterPunch, "Simulated right controller scores independently");
                    var audio = UnityEngine.Object.FindFirstObjectByType<MatchAudio>();
                    Require(audio != null && audio.bellClip != null && audio.bellClip.length > 2f &&
                        audio.GetComponents<AudioSource>().Any(s => s.loop && s.clip != null && s.clip.channels == 2) &&
                        Resources.LoadAll<AudioClip>("RingAudio").Length == 18,
                        "Bell, stereo arena and combat samples loaded");
                    scoreAfterPunch = manager.Match.PlayerScore;
                    playerHeadStart = controls.head.forward;
                    InputSystem.QueueStateEvent(testMouse, new MouseState().WithButton(MouseButton.Left));
                    QueueKeys();
                    break;
                case 30:
                    Require(controls.SimTarget == 1 && manager.Match.PlayerScore == scoreAfterPunch,
                        "Left press captures only the left glove, without hitting");
                    dragStart = controls.head.InverseTransformPoint(controls.leftAnchor.position);
                    InputSystem.QueueStateEvent(testMouse, new MouseState { delta = new Vector2(50, 58) }.WithButton(MouseButton.Left));
                    QueueKeys();
                    break;
                case 31:
                    Vector3 upper = controls.head.InverseTransformPoint(controls.leftAnchor.position);
                    Require(upper.x > dragStart.x + .015f && upper.y > dragStart.y + .025f &&
                        upper.z > dragStart.z && controls.rightAnchor.localPosition.x > .15f &&
                        controls.SimRange > 68 && Vector3.Angle(playerHeadStart, controls.head.forward) < .5f &&
                        manager.Match.PlayerScore == scoreAfterPunch, "Left diagonal raises the glove and increases reach with a steady camera");
                    InputSystem.QueueStateEvent(testMouse, new MouseState());
                    QueueKeys();
                    break;
                case 32:
                    Require(controls.SimLeftSwings == 2 && controls.SimRightSwings == 1, "Release throws one left punch");
                    InputSystem.QueueStateEvent(testMouse, new MouseState().WithButton(MouseButton.Right));
                    QueueKeys();
                    break;
                case 33:
                    Require(controls.SimTarget == 2 && controls.SimRange == 68 && controls.SimRightSwings == 1,
                        "Right press has independent reach");
                    dragStart = controls.head.InverseTransformPoint(controls.rightAnchor.position);
                    InputSystem.QueueStateEvent(testMouse, new MouseState { delta = new Vector2(-55, -64) }.WithButton(MouseButton.Right));
                    QueueKeys();
                    break;
                case 34:
                    Vector3 lower = controls.head.InverseTransformPoint(controls.rightAnchor.position);
                    Require(lower.x < dragStart.x - .015f && lower.y < dragStart.y - .025f && lower.z < dragStart.z &&
                        controls.SimRange < 68 && Vector3.Angle(playerHeadStart, controls.head.forward) < .5f,
                        "Right diagonal lowers the glove and shortens reach with a steady camera");
                    InputSystem.QueueStateEvent(testMouse, new MouseState());
                    QueueKeys();
                    break;
                case 35:
                    Require(controls.SimRightSwings == 2 && controls.SimLeftSwings == 2, "Right release uses the right hand");
                    playerHeadStart = controls.head.forward;
                    InputSystem.QueueStateEvent(testMouse, new MouseState { delta = new Vector2(85, 62) });
                    QueueKeys();
                    break;
                case 36:
                    Require(controls.SimTarget == 0 && Vector3.Angle(playerHeadStart, controls.head.forward) > 5f &&
                        controls.head.forward.y > .05f, "Free mouse turns and tilts the camera");
                    QueueKeys(Key.P);
                    break;
                case 37:
                    Require(manager.Match.IsPaused, "P pauses in F2");
                    QueueKeys();
                    break;
                case 38:
                    QueueKeys(Key.P);
                    break;
                case 39:
                    Require(!manager.Match.IsPaused && controls.SimLeftSwings == 2 && controls.SimRightSwings == 2,
                        "P resumes without a phantom swing");
                    QueueKeys(Key.F3);
                    break;
                case 40:
                    Require(controls.Simulating, "No controller available, mouse remains active");
                    slipPivot = controls.transform.position;
                    slipHead = controls.headHitBox.transform.position;
                    QueueKeys(Key.Q);
                    break;
                case 41:
                    Require(controls.Simulating && controls.head.localPosition.x < -.14f &&
                        Vector3.Dot(controls.headHitBox.transform.position - slipHead, controls.transform.right) < -.06f &&
                        Vector3.Distance(controls.transform.position, slipPivot) < .01f,
                        "F2 Q moves the head hitbox left without stepping");
                    QueueKeys(Key.E, Key.C, Key.LeftShift);
                    break;
                case 42:
                    Require(controls.head.localPosition.x > .14f && player.IsLowGuard &&
                        Vector3.Dot(controls.headHitBox.transform.position - slipHead, controls.transform.right) > .06f &&
                        Vector3.Distance(controls.transform.position, slipPivot) < .01f,
                        "F2 E moves the head hitbox right during low guard");
                    QueueKeys();
                    break;
                case 43:
                    Require(Mathf.Abs(controls.head.localPosition.x) < .02f && !player.IsLowGuard &&
                        controls.SimLeftSwings == 2 && controls.SimRightSwings == 2,
                        "F2 recentres without throwing a punch");
                    QueueKeys(Key.F2);
                    break;
                case 44:
                    Require(!controls.Simulating && !InputSystem.devices.Any(d => d.layout == "BoxingPoseDevice"),
                        "Leaving simulation removes all virtual devices");
                    slipPivot = controls.transform.position;
                    slipHead = controls.headHitBox.transform.position;
                    QueueKeys(Key.Q);
                    break;
                case 45:
                    Require(controls.head.localPosition.x < -.14f &&
                        Vector3.Dot(controls.headHitBox.transform.position - slipHead, controls.transform.right) < -.06f &&
                        Vector3.Distance(slipPivot, controls.transform.position) < .01f, "Desktop Q slips left in place");
                    QueueKeys(Key.E, Key.C, Key.LeftShift);
                    break;
                case 46:
                    Require(controls.head.localPosition.x > .14f && player.IsLowGuard &&
                        Vector3.Dot(controls.headHitBox.transform.position - slipHead, controls.transform.right) > .06f &&
                        Vector3.Distance(slipPivot, controls.transform.position) < .01f, "Desktop E slips right with low guard");
                    QueueKeys();
                    break;
                case 47:
                    Require(Mathf.Abs(controls.head.localPosition.x) < .02f && !player.IsLowGuard, "Release centres the head");
                    Debug.Log("INTEGRATION PASS: PC and F2 slips, F2 diagonal drags, depth, release, look, pause and cleanup");
                    Finish(0);
                    break;
            }
        }
        private static bool BarsSettled()
        {
            var tracks = UnityEngine.Object.FindFirstObjectByType<UIManager>().Canvas.GetComponentsInChildren<RectTransform>()
                .Where(t => t.name == "Health track").ToArray();
            Require(tracks.Length == 2, "Expected 2 health tracks but found " + tracks.Length);
            foreach (var track in tracks)
            {
                float fill = ((RectTransform)track.Find("Health fill")).anchorMax.x;
                float trail = ((RectTransform)track.Find("Damage trail")).anchorMax.x;
                float alpha = track.Find("Health lost").GetComponent<UnityEngine.UI.Text>().color.a;
                if (Mathf.Abs(fill - trail) > .00001f || alpha > .001f) return false;
            }
            return true;
        }

        private static void CheckRegionDamage()
        {
            var boxes = enemy.GetComponentsInChildren<HitBox>();
            foreach (var (zone, hp) in new[] { (HitZone.Head, 14), (HitZone.Neck, 11), (HitZone.Body, 10),
                (HitZone.Abdomen, 9), (HitZone.Pelvis, 7), (HitZone.UpperArm, 6), (HitZone.Thigh, 5),
                (HitZone.Forearm, 4), (HitZone.Glove, 3), (HitZone.Shin, 3), (HitZone.Foot, 2) })
            {
                HitBox box = boxes.First(h => h.zone == zone);
                float before = enemy.CurrentHealth;
                var punch = MakePunch(10f);
                enemy.SetDefending(zone == HitZone.Foot);
                Require(box.OnHit(punch) && !body.OnHit(punch) && before - enemy.CurrentHealth == hp,
                    "Unexpected damage for " + zone);
            }
            Debug.Log("INTEGRATION PASS: damage and single-hit rule across 11 regions");
        }

        private static void CheckTouchBindings(InputActionAsset actions)
        {
            const string layout = nameof(MetaQuestTouchPlusControllerProfile.QuestTouchPlusController);
            const string syntheticLayout = "VRBoxingSmokeTouchPlus";
            bool needsRegistration = !InputSystem.ListLayouts().Contains(layout);
            if (needsRegistration) InputSystem.RegisterLayout<MetaQuestTouchPlusControllerProfile.QuestTouchPlusController>();
            // The native runtime supplies a Stick for the thumbstick in its generated device layout.
            InputSystem.RegisterLayout("{\"name\":\"" + syntheticLayout + "\",\"extend\":\"" + layout +
                "\",\"controls\":[{\"name\":\"thumbstick\",\"layout\":\"Stick\"}]}");
            InputDevice left = InputSystem.AddDevice(syntheticLayout);
            InputDevice right = InputSystem.AddDevice(syntheticLayout);
            try
            {
                InputSystem.SetDeviceUsage(left, CommonUsages.LeftHand);
                InputSystem.SetDeviceUsage(right, CommonUsages.RightHand);
                foreach (string suffix in new[] { "Position", "Rotation", "Tracked", "Haptic" })
                {
                    var leftAction = actions.FindAction("Tracking/Left" + suffix, true);
                    var rightAction = actions.FindAction("Tracking/Right" + suffix, true);
                    Require(leftAction.controls.Any(control => control.device == left) &&
                        !leftAction.controls.Any(control => control.device == right) &&
                        rightAction.controls.Any(control => control.device == right) &&
                        !rightAction.controls.Any(control => control.device == left), "Touch Plus binding for " + suffix);
                }
                var select = actions.FindAction("Tracking/Select", true);
                Require(select.controls.Any(control => control.device == left) &&
                    select.controls.Any(control => control.device == right), "Both Touch Plus primary buttons select menu entries");
                var calibrate = actions.FindAction("Tracking/Calibrate", true);
                Require(calibrate.controls.Any(control => control.device == right) &&
                    !calibrate.controls.Any(control => control.device == left), "Right B button calibrates");
                Require(actions.FindActionMap("Tracking", true).bindings.All(binding =>
                    !binding.path.EndsWith("/thumbstickClicked", StringComparison.OrdinalIgnoreCase)),
                    "Clicking the sticks cannot trigger an attack");
                Debug.Log("INTEGRATION PASS: OpenXR Touch Plus pose, haptic, menu and calibration");
            }
            finally
            {
                InputSystem.RemoveDevice(left);
                InputSystem.RemoveDevice(right);
                InputSystem.RemoveLayout(syntheticLayout);
                if (needsRegistration) InputSystem.RemoveLayout(layout);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        private static void Finish(int code)
        {
            if (testMouse != null) { InputSystem.RemoveDevice(testMouse); testMouse = null; }
            if (testKeyboard != null) { InputSystem.RemoveDevice(testKeyboard); testKeyboard = null; }
            SessionState.EraseBool(Running);
            EditorApplication.update -= Update;
            if (Application.isBatchMode) EditorApplication.Exit(code);
            else EditorApplication.ExitPlaymode();
        }
    }
}
