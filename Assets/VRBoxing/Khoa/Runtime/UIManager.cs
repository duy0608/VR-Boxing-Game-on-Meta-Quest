using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using VRBoxing.Phung;

namespace VRBoxing.Khoa
{
    [DisallowMultipleComponent]
    public sealed partial class UIManager : MonoBehaviour
    {
        public GameManager gameManager;
        public Camera viewCamera;
        public bool useWorldSpaceInXR = true;
        [Range(.7f, 4f)] public float panelDistance = 2.4f;
        [Range(.7f, 3f)] public float panelWidth = 1.8f;
        public Font font;
        public string desktopControlsHint;
#if ENABLE_INPUT_SYSTEM
        public UnityEngine.InputSystem.InputActionReference xrSelectAction;
#endif

        public Canvas Canvas { get; private set; }
        public bool IsWorldSpace { get { return Canvas != null && Canvas.renderMode == RenderMode.WorldSpace; } }
        private RectTransform content;
        private GameObject menu, hud, phasePanel, resultPanel, demoPanel;
        private Text menuInfo, bestScore, playerHealthText, enemyHealthText;
        private Text playerScore, enemyScore, roundText, clockText, phaseTitle, phaseHint;
        private Text resultTitle, resultDetail, pauseText, muteText;
        private HealthGauge playerBar, enemyBar;
        private Button pauseButton;
        private Text menuHint, desktopHint, impactLabel, defenceLabel, comboLabel, pauseHint;
        private GameObject commandRow, recenterButton, aimDot, pauseCard;
        private Fighter player;
        private float impactTime, defenceTime, resultAt;
        private int landed, guarded, longestChain;
        private Text knockout;
        private bool awaitingResult;
        private static readonly Color Ice = new Color(.26f, .82f, 1f);
        private static readonly Color Coral = new Color(1f, .35f, .27f);
        private readonly Button[] difficultyButtons = new Button[3];
        private MatchAudio matchAudio;
        private VRBoxing.Duy.PlayerTracking tracking;
        private Text modeLabel, arenaLabel, deviceLabel;
        private DemoCombatDriver demo;
        private float nextRefresh;
        private bool dirty = true;
        private bool lastXR;
        private Camera lastCamera;

        private static readonly Color Navy = new Color(.035f, .055f, .10f, .98f);
        private static readonly Color Card = new Color(.075f, .105f, .17f, .98f);
        private static readonly Color Accent = new Color(1f, .38f, .15f, 1f);
        private static readonly Color Muted = new Color(.66f, .72f, .82f, 1f);

        private void Start()
        {
            if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
            if (gameManager == null)
            {
                Debug.LogError("UIManager needs a Khoa GameManager.", this);
                enabled = false;
                return;
            }
            gameManager.Initialize();
            matchAudio = FindFirstObjectByType<MatchAudio>();
            tracking = FindFirstObjectByType<VRBoxing.Duy.PlayerTracking>();
            demo = FindFirstObjectByType<DemoCombatDriver>();
            if (viewCamera == null) viewCamera = Camera.main;
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Build();
            gameManager.MatchStarted += ResetStats;
            gameManager.RoundReset += ClearCues;
            gameManager.StateChanged += MarkDirty;
            gameManager.Impact += Impact;
            foreach (var fighter in FindObjectsByType<Fighter>(FindObjectsSortMode.None))
                if (fighter.matchBridge.side == FighterSide.Player) player = fighter;
            Refresh();
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-ximi-online") >= 0)
                OpenOnlineLobby();
#endif
            Debug.Log($"Ximi menu ready | {Application.productName} | {Application.version} | {Net.Endpoint}");
        }

        private void OpenOnlineLobby()
        {
            Net.Open();
            dirty = true;
        }

        private void Update()
        {
            if (Canvas == null) return;
            RecordInput();
            if (viewCamera == null) viewCamera = Camera.main;
            bool xr = useWorldSpaceInXR && XRSettings.isDeviceActive;
            if (lastXR != xr || lastCamera != viewCamera) ConfigureCanvas();
            if (dirty || Time.unscaledTime >= nextRefresh)
            {
                Refresh();
                nextRefresh = Time.unscaledTime + .1f;
                dirty = false;
            }
            if (hud.activeSelf && !gameManager.Match.IsPaused)
            {
                float delta = Time.unscaledDeltaTime;
                UpdateCue(impactLabel, ref impactTime, delta);
                UpdateCue(defenceLabel, ref defenceTime, delta);
                int chain = player != null && gameManager.CombatEnabled ? player.Combo : 0;
                if (chain >= 2 && (!comboLabel.enabled || chain != displayedCombo))
                {
                    comboLabel.text = chain + "  LIÊN ĐÒN";
                    displayedCombo = chain;
                }
                comboLabel.enabled = chain >= 2;
                playerBar.Animate(delta);
                enemyBar.Animate(Time.unscaledDeltaTime);
            }
        }

        private int displayedCombo;

        private static void UpdateCue(Text label, ref float time, float delta)
        {
            if (time <= 0f) return;
            time = Mathf.Max(0f, time - delta);
            Color tint = label.color;
            tint.a = Mathf.Clamp01(time * 4f);
            label.color = tint;
            label.transform.localScale = Vector3.one * (1f + .08f * Mathf.InverseLerp(.58f, .72f, time));
        }

        private void ResetStats()
        {
            landed = guarded = longestChain = 0;
            awaitingResult = false;
            ClearCues();
        }

        private void ClearCues()
        {
            impactLabel.text = defenceLabel.text = "";
            impactTime = defenceTime = 0f;
            comboLabel.enabled = false;
            playerBar.Set(1f, 1f, true);
            enemyBar.Set(1f, 1f, true);
        }

        private void Impact(Fighter target, float damage)
        {
            bool incoming = target.matchBridge.side == FighterSide.Player;
            Text cue = incoming ? defenceLabel : impactLabel;
            if (incoming && target.WasBlocked) guarded++;
            if (!incoming && !target.WasBlocked)
            {
                landed++;
                if (player != null) longestChain = Mathf.Max(longestChain, player.Combo);
            }
            if (incoming) defenceTime = .72f;
            else impactTime = .72f;
            cue.color = target.WasBlocked ? Ice : incoming ? Coral : Color.white;
            cue.text = target.WasBlocked ? (incoming ? "ĐỠ THÀNH CÔNG" : "BỊ CHẶN") : target.LastHitZone switch
            {
                HitZone.Head => "ĐẦU", HitZone.Neck => "CỔ", HitZone.Body => "NGỰC",
                HitZone.Abdomen => "BỤNG", HitZone.Pelvis => "HÔNG", HitZone.UpperArm => "BẮP TAY",
                HitZone.Forearm => "CẲNG TAY", HitZone.Glove => "GĂNG", HitZone.Thigh => "ĐÙI",
                HitZone.Shin => "CẲNG CHÂN", _ => "BÀN CHÂN"
            };
        }

        private void Build()
        {
            GameObject root = new GameObject("Boxing UI", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            Canvas = root.GetComponent<Canvas>();
            Canvas.sortingOrder = 50;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1100f, 760f);
            // Match the limiting dimension so all controls stay inside narrow windows.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(root.transform, false);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(.5f, .5f);
            content.sizeDelta = new Vector2(1100f, 760f);

            menu = Group("Main menu", content);
            const TextAnchor right = TextAnchor.MiddleRight;
            const TextAnchor middle = TextAnchor.MiddleCenter;
            const FontStyle bold = FontStyle.Bold;
            Box(menu.transform, "Backdrop", 36, 36, 1028, 688, Navy);
            Box(menu.transform, "Blue corner", 36, 36, 670, 6, Ice);
            Box(menu.transform, "Red corner", 706, 36, 358, 6, Coral);
            Label(menu.transform, "BOXING", 82, 55, 310, 95, 71, Color.white, FontStyle.BoldAndItalic);
            Label(menu.transform, "VR", 390, 55, 135, 95, 71, Ice, FontStyle.BoldAndItalic);
            profileLabel = MakeButton(menu.transform, "NHẬP TÊN VÕ SĨ", 560, 61, 452, 53,
                () => EditName(AfterName.Menu), RecordBlue).GetComponentInChildren<Text>();
            Readable(profileLabel, 15);
            bestScore = Label(menu.transform, "", 560, 118, 452, 35, 18, Muted, bold, middle);
            Readable(bestScore, 14);
            Box(menu.transform, "Divider", 86, 164, 926, 2, Card);
            Label(menu.transform, "ĐỘ KHÓ", 88, 180, 415, 37, 21, Ice, bold);
            Label(menu.transform, "ĐIỀU KHIỂN", 560, 180, 440, 37, 21, Ice, bold);
            string[] names = { "DỄ", "VỪA", "KHÓ" };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                difficultyButtons[i] = MakeButton(menu.transform, names[i], 88 + i * 139,
                    230, 128, 57, delegate { gameManager.SetDifficulty(index); });
            }
            menuInfo = Label(menu.transform, "", 88, 296, 424, 112, 21, Muted);
            menuHint = Label(menu.transform, "", 560, 215, 455, 205, 20, Color.white);
            Readable(menuHint, 15);
            MakeButton(menu.transform, "LỊCH SỬ THI ĐẤU", 88, 435, 406, 58, ShowHistory, RecordBlue);
            MakeButton(menu.transform, "BẢNG XẾP HẠNG", 560, 435, 452, 58, ShowRanks, RecordBlue);
            MakeButton(menu.transform, "ĐẤU VỚI AI", 88, 508, 406, 76, StartNamedMatch, new Color(.06f,.37f,.77f));
            mainOnline = MakeButton(menu.transform, "PVP  /  GOOGLE", 560,508,452,76,
                OpenOnlineLobby, Jade).GetComponentInChildren<Text>();
            Readable(mainOnline,16);
            Button sound = MakeButton(menu.transform, "", 88, 668, 406, 43, ToggleSound);
            muteText = sound.GetComponentInChildren<Text>();
            MakeButton(menu.transform, "THOÁT", 560, 668, 452, 43, QuitGame, new Color(.35f,.13f,.17f));
            modeLabel = MakeButton(menu.transform, "", 88, 600, 406, 57,
                () => tracking?.ToggleSimulation()).GetComponentInChildren<Text>();
            MakeButton(menu.transform, "−", 560, 600, 70, 57, () => matchAudio?.AdjustArena(-20));
            arenaLabel = Label(menu.transform, "", 635, 600, 302, 57, 19, Ice, bold, middle);
            MakeButton(menu.transform, "+", 942, 600, 70, 57, () => matchAudio?.AdjustArena(20));

            hud = Group("Match HUD", content);
            var devicePanel = Box(hud.transform, "Simulator controls", 425, 705, 660, 44, new Color(.024f,.042f,.08f,.86f));
            deviceLabel = Label(devicePanel.transform, "", 6, 0, 648, 44, 16, Ice, bold, middle);
            Box(hud.transform, "Player card", 18, 15, 406, 118, Navy);
            Box(hud.transform, "Enemy card", 676, 15, 406, 118, Navy);
            Box(hud.transform, "Clock", 465, 15, 170, 61, Navy);
            Label(hud.transform, "BẠN", 38, 19, 92, 32, 21, Ice, bold);
            enemyCaption = Label(hud.transform, "ĐỐI THỦ", 696, 19, 192, 32, 21, Coral, bold);
            Readable(enemyCaption,13);
            BuildEnergy(hud.transform,38,out myEnergy,out myEnergyText);
            BuildEnergy(hud.transform,696,out theirEnergy,out theirEnergyText);
            playerHealthText = Label(hud.transform, "", 236, 19, 166, 32, 20, Color.white, bold, right);
            enemyHealthText = Label(hud.transform, "", 894, 19, 166, 32, 20, Color.white, bold, right);
            playerBar = HealthBar(hud.transform, 38, 52, Ice);
            enemyBar = HealthBar(hud.transform, 696, 52, Coral);
            playerScore = Label(hud.transform, "", 38, 98, 140, 29, 17, Muted, bold);
            enemyScore = Label(hud.transform, "", 696, 98, 140, 29, 17, Muted, bold);
            defenceLabel = Label(hud.transform, "", 163, 98, 231, 29, 16, Color.white, bold, middle);
            impactLabel = Label(hud.transform, "", 825, 98, 231, 29, 16, Color.white, bold, middle);
            comboLabel = Label(hud.transform, "", 432, 78, 236, 36, 16, Accent, bold, middle);
            roundText = Label(hud.transform, "", 465, 16, 170, 23, 16, Accent, bold, middle);
            clockText = Label(hud.transform, "", 465, 34, 170, 42, 31, Color.white, bold, middle);
            aimDot = Box(hud.transform, "Aim", 547, 377, 6, 6, new Color(.01f,.02f,.05f,.50f)).gameObject;
            Box(aimDot.transform, "Sight", 1.5f, 1.5f, 3, 3, new Color(1f,1f,1f,.86f));
            pauseHint = Label(hud.transform, "ESC   TẠM DỪNG", 18, 714, 395, 31, 15, Color.white, bold);
            pauseHint.gameObject.AddComponent<Shadow>();
            phasePanel = Group("Countdown rest and pause", hud.transform);
            Box(phasePanel.transform, "Phase card", 310, 212, 480, 192, Navy);
            pauseCard = Box(phasePanel.transform, "Controls", 245, 420, 610, 227, Navy).gameObject;
            phaseTitle = Label(phasePanel.transform, "", 305, 220, 490, 95, 53, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            phaseHint = Label(phasePanel.transform, "", 322, 309, 456, 84, 20, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);

            commandRow = Group("Match actions", hud.transform);
            pauseButton = MakeButton(commandRow.transform, "TẠM DỪNG", 100, 672, 220, 58, gameManager.TogglePause);
            pauseText = pauseButton.GetComponentInChildren<Text>();
            MakeButton(commandRow.transform, "VỀ MENU", 340, 672, 203, 58, gameManager.ReturnToMenu);
            MakeButton(commandRow.transform, "THOÁT GAME", 563, 672, 210, 58, QuitGame, new Color(.42f, .12f, .15f));
            recenterButton = MakeButton(commandRow.transform, "ĐẶT LẠI BẢNG", 793, 672, 207, 58, RecenterWorldCanvas).gameObject;
            desktopHint = Label(phasePanel.transform, "", 260, 428, 580, 212, 18, Color.white, bold, middle);
            desktopHint.gameObject.AddComponent<Shadow>();

            demoPanel = Group("Demo controls", hud.transform);
            Label(demoPanel.transform, "THỬ ĐÒN ĐÁNH BẰNG NÚT BẤM", 160, 530, 780, 35,
                21, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            MakeButton(demoPanel.transform, "ĐẤM ĐỐI THỦ", 110, 580, 280, 60,
                delegate { if (demo != null) demo.HitEnemy(); }, Accent);
            MakeButton(demoPanel.transform, "NHẬN MỘT ĐÒN", 410, 580, 280, 60,
                delegate { if (demo != null) demo.HitPlayer(); });
            MakeButton(demoPanel.transform, "HAI BÊN CÙNG GỤC", 710, 580, 280, 60,
                delegate { if (demo != null) demo.DoubleKnockout(); });

            knockout = Label(hud.transform, "K.O.", 380, 127, 340, 110, 84, Color.white, FontStyle.BoldAndItalic, middle);
            knockout.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3f, -4f);
            // Created last so the result covers match and demo controls.
            resultPanel = Group("Match result", hud.transform);
            Box(resultPanel.transform, "Result card", 200, 195, 700, 445, Navy);
            resultTitle = Label(resultPanel.transform, "", 225, 225, 650, 75, 50, Accent, FontStyle.Bold, TextAnchor.MiddleCenter);
            resultDetail = Label(resultPanel.transform, "", 235, 315, 630, 145, 25, Color.white, FontStyle.Normal, TextAnchor.MiddleCenter);
            replayCaption = MakeButton(resultPanel.transform, "CHƠI LẠI", 245, 505, 285, 70, gameManager.Replay,
                new Color(.06f,.37f,.77f)).GetComponentInChildren<Text>();
            MakeButton(resultPanel.transform, "VỀ MENU", 570, 505, 285, 70, () =>
            {
                gameManager.ReturnToMenu();
                Net.Back();
            });

            BuildRecords();
            BuildArena();
            MenuPointerInput pointer = root.AddComponent<MenuPointerInput>();
            pointer.ui = this;
#if ENABLE_INPUT_SYSTEM
            pointer.xrSelectAction = xrSelectAction;
#endif
            ConfigureCanvas();
        }

        private void ConfigureCanvas()
        {
            lastXR = useWorldSpaceInXR && XRSettings.isDeviceActive;
            lastCamera = viewCamera;
            Canvas.worldCamera = viewCamera;
            RectTransform rect = Canvas.GetComponent<RectTransform>();
            if (lastXR)
            {
                Canvas.renderMode = RenderMode.WorldSpace;
                rect.sizeDelta = new Vector2(1100f, 760f);
                rect.localScale = Vector3.one * (panelWidth / 1100f);
                RecenterWorldCanvas();
            }
            else
            {
                Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                rect.localScale = Vector3.one;
            }
        }

        public void RecenterWorldCanvas()
        {
            if (!IsWorldSpace || viewCamera == null) return;
            Vector3 forward = Vector3.ProjectOnPlane(viewCamera.transform.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
            Canvas.transform.position = viewCamera.transform.position + forward * panelDistance;
            Canvas.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
        }

        private void Refresh()
        {
            if (menu == null) return;
            MatchController m = gameManager.Match;
            bool inMenu = m.Phase == MatchPhase.Menu;
            RefreshRecords(inMenu);
            RefreshArena(inMenu);
            bool duel = gameManager.InDuel;
            if (!inMenu)
            {
                Energy(gameManager.Blue,myEnergy,myEnergyText);
                Energy(gameManager.Red,theirEnergy,theirEnergyText);
                enemyCaption.text = duel ? Net.Opponent : "ĐỐI THỦ";
                replayCaption.text = duel ? "PHÒNG PVP" : "CHƠI LẠI";
            }
            hud.SetActive(!inMenu);
            const string guide = "WASD di chuyển    •    Rê chuột để nhìn\nQ / E nghiêng né trái / phải\nJ / K hoặc chuột trái / phải để đấm\nShift đỡ    •    C hạ người\nShift + J / K móc ngang\nShift + J + K móc lên    •    Esc tạm dừng";
            bool sim = tracking != null && tracking.Simulating;
            modeLabel.transform.parent.gameObject.SetActive(!IsWorldSpace && tracking != null);
            modeLabel.text = sim ? "F2    GIẢ LẬP VR  •  BẬT" : "F2    BẬT GIẢ LẬP VR";
            modeLabel.color = sim ? Ice : Color.white;
            arenaLabel.text = matchAudio == null ? "" : "NỀN VÕ ĐÀI    " + matchAudio.ArenaLevel + "%";
            string notice = tracking == null ? null : tracking.InputNotice;
            deviceLabel.transform.parent.gameObject.SetActive((sim || notice != null) && m.CombatEnabled);
            if (notice != null) deviceLabel.text = notice;
            else if (sim)
            {
                if (tracking.SimTarget == 0)
                    deviceLabel.text = IsWorldSpace ? "Giữ nút trái / phải để chọn găng    •    Thả để đấm" :
                        "Q / E nghiêng né    •    Rê chuột để nhìn    •    Giữ trái / phải để chọn găng";
                else
                    deviceLabel.text = (tracking.SimTarget == 1 ? "TAY TRÁI" : "TAY PHẢI") +
                        "   •   " + tracking.SimRange + " cm   •   Kéo theo hướng đấm   •   Thả để đấm";
            }
            const string simGuide = "Rê chuột để xoay góc nhìn\nGiữ nút trái / phải, kéo găng mọi hướng\nKéo lên cao và xa, kéo xuống thấp và gần\nThả để đấm   •   WASD đi   •   Q/E nghiêng né\nShift đỡ    •    C né    •    P tạm dừng\nF3 đổi giữa chuột và tay cầm XR";
            string controls = sim ? (IsWorldSpace ? simGuide.Replace("Rê chuột để xoay góc nhìn", "Xoay đầu để nhìn quanh") : simGuide)
                : IsWorldSpace ? VRBoxing.Duy.PlayerTracking.VRControlsHint : guide;
            if (notice != null && (inMenu || m.IsPaused)) controls = notice + "\n" + controls;
            pauseHint.text = sim ? "P   TẠM DỪNG" : "ESC   TẠM DỪNG";
            if (duel) pauseHint.text = Net.ExitPrompt ? "NHẤN ESC LẦN NỮA ĐỂ RỜI TRẬN" : "PVP   •   ESC HAI LẦN ĐỂ RỜI";
            menuHint.text = demo != null ? "Thử giao đấu bằng các nút trên màn hình." : controls;
            desktopHint.text = controls;
            pauseCard.SetActive(m.IsPaused && demo == null);
            desktopHint.gameObject.SetActive(pauseCard.activeSelf);
            commandRow.GetComponent<RectTransform>().anchoredPosition = IsWorldSpace ? Vector2.zero : new Vector2(114f, 0f);
            aimDot.SetActive(!IsWorldSpace && m.CombatEnabled && demo == null);
            pauseHint.gameObject.SetActive(duel && m.Phase != MatchPhase.Finished || aimDot.activeSelf);
            commandRow.SetActive(m.Phase != MatchPhase.Finished && (m.IsPaused || IsWorldSpace || demo != null));
            recenterButton.SetActive(IsWorldSpace);
            if (m.Phase != MatchPhase.Fighting)
            {
                impactLabel.text = defenceLabel.text = "";
                impactTime = defenceTime = 0f;
            }
            menuInfo.text = gameManager.settings.RoundCount + " hiệp   /   " + gameManager.settings.RoundSeconds.ToString("0") +
                " giây mỗi hiệp\n\n" + (gameManager.settings.Difficulty == Difficulty.Easy ? "Đòn đơn, nhiều thời gian để né." :
                gameManager.settings.Difficulty == Difficulty.Normal ? "Đổi tầm, phản công và nối đòn." : "Áp sát nhanh, thường đánh liên tiếp.");

            muteText.text = matchAudio != null && matchAudio.Muted ? "ÂM THANH: TẮT" : "ÂM THANH: BẬT";
            for (int i = 0; i < difficultyButtons.Length; i++)
            {
                Button button = difficultyButtons[i];
                bool selected = i == (int)gameManager.settings.Difficulty;
                button.interactable = !selected;
                button.image.color = selected ? Ice : new Color(.15f,.21f,.31f);
                button.GetComponentInChildren<Text>().color = selected ? Navy : Color.white;
            }
            if (inMenu)
            {
                playerBar.Set(1f, 1f, true);
                enemyBar.Set(1f, 1f, true);
                return;
            }

            playerHealthText.text = m.PlayerHealth.ToString("0") + " / " + m.PlayerMaxHealth.ToString("0");
            enemyHealthText.text = m.EnemyHealth.ToString("0") + " / " + m.EnemyMaxHealth.ToString("0");
            playerBar.Set(m.PlayerHealth, m.PlayerMaxHealth, m.Phase == MatchPhase.Countdown);
            enemyBar.Set(m.EnemyHealth, m.EnemyMaxHealth, m.Phase == MatchPhase.Countdown);
            playerScore.text = "ĐIỂM  " + m.PlayerScore;
            enemyScore.text = "ĐIỂM  " + m.EnemyScore;
            roundText.text = "HIỆP " + m.CurrentRound.Number + " / " + m.TotalRounds;
            int seconds = Mathf.CeilToInt(m.Phase == MatchPhase.Fighting ? m.TimeLeft : m.CurrentRound.TimeLeft);
            clockText.text = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
            clockText.color = m.Phase == MatchPhase.Fighting && seconds <= 10 ? Accent : Color.white;
            bool finished = m.Phase == MatchPhase.Finished;
            phasePanel.SetActive(!finished && (m.IsPaused || m.Phase != MatchPhase.Fighting));
            if (finished && !awaitingResult)
            {
                awaitingResult = true;
                resultAt = Time.unscaledTime + (m.FinishReason == FinishReason.Points || demo != null ? 0f : 1.15f);
            }
            if (!finished) awaitingResult = false;
            knockout.enabled = finished && Time.unscaledTime < resultAt;
            resultPanel.SetActive(finished && !knockout.enabled);
            demoPanel.SetActive(demo != null && m.CombatEnabled);
            pauseButton.gameObject.SetActive(!duel);
            pauseButton.interactable = !finished;
            pauseText.text = m.IsPaused ? "TIẾP TỤC" : "TẠM DỪNG";
            if (m.IsPaused)
            {
                phaseTitle.text = "TẠM DỪNG";
                phaseHint.text = "Nghỉ một chút. Chọn TIẾP TỤC khi bạn sẵn sàng.";
            }
            else if (m.Phase == MatchPhase.Countdown)
            {
                phaseTitle.text = Mathf.CeilToInt(m.TimeLeft).ToString();
                phaseHint.text = "Giơ tay phòng thủ và sẵn sàng!";
            }
            else if (m.Phase == MatchPhase.Rest)
            {
                phaseTitle.text = "NGHỈ " + Mathf.CeilToInt(m.TimeLeft) + "s";
                phaseHint.text = "Kết thúc hiệp " + m.CurrentRound.Number + ". Hít thở và chuẩn bị hiệp tiếp theo.";
            }
            if (finished)
            {
                resultTitle.text = m.Winner == MatchWinner.Player ? "BẠN THẮNG!" :
                    (m.Winner == MatchWinner.Enemy ? "BẠN THUA" : "HÒA TRẬN");
                string reason = m.FinishReason == FinishReason.Points ? "Kết quả tính theo tổng điểm" :
                    (m.FinishReason == FinishReason.DoubleKnockout ? "Hai võ sĩ cùng gục" : "Kết thúc bằng KO");
                resultTitle.color = m.Winner == MatchWinner.Player ? Ice :
                    m.Winner == MatchWinner.Enemy ? Coral : Color.white;
                resultDetail.text = reason + "\nBạn  " + m.PlayerScore + "     /     " + m.EnemyScore + "  Đối thủ" +
                    (duel ? "\n\nPvP   •   " + Net.Opponent : demo == null ? "\n\nTrúng  " + landed + "     •     Đỡ  " + guarded + "     •     Chuỗi dài nhất  " + longestChain :
                     "\nĐiểm cao nhất  " + gameManager.BestScore);
            }
        }

        private void ToggleSound()
        {
            if (matchAudio != null) matchAudio.ToggleMute();
            dirty = true;
        }

        public void QuitGame()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void MarkDirty() { dirty = true; }

        private static GameObject Group(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return go;
        }

        private static RectTransform Place(GameObject go, Transform parent, float x, float y, float w, float h)
        {
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private static void Background(Transform parent, Color color)
        {
            GameObject go = Group("Background", parent);
            Image image = go.AddComponent<Image>();
            image.color = color; image.raycastTarget = false;
            go.transform.SetAsFirstSibling();
        }

        private static Image Box(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            Place(go, parent, x, y, w, h);
            Image image = go.GetComponent<Image>();
            image.color = color; image.raycastTarget = false;
            return image;
        }

        private Text Label(Transform parent, string text, float x, float y, float w, float h,
            int size, Color color, FontStyle style = FontStyle.Normal, TextAnchor align = TextAnchor.MiddleLeft)
        {
            GameObject go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            Place(go, parent, x, y, w, h);
            Text label = go.GetComponent<Text>();
            label.font = font; label.text = text; label.fontSize = size; label.color = color;
            label.fontStyle = style; label.alignment = align; label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        private Button MakeButton(Transform parent, string text, float x, float y, float w, float h,
            Action action, Color? background = null)
        {
            Image image = Box(parent, text, x, y, w, h, background ?? new Color(.15f, .21f, .31f));
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f);
            colors.pressedColor = new Color(.75f, .75f, .75f);
            colors.disabledColor = Color.white;
            button.colors = colors;
            button.onClick.AddListener(delegate { action(); });
            Label(image.transform, text, 8, 0, w - 16, h, 22, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            return button;
        }

        private HealthGauge HealthBar(Transform parent, float x, float y, Color color)
        {
            Image track = Box(parent, "Health track", x, y, 365, 20, new Color(.14f, .18f, .26f));
            Image trail = Group("Damage trail", track.transform).AddComponent<Image>();
            Image fill = Group("Health fill", track.transform).AddComponent<Image>();
            Image sheen = Group("Highlight", fill.transform).AddComponent<Image>();
            sheen.rectTransform.anchorMin = new Vector2(0f, .72f);
            sheen.color = new Color(1f, 1f, 1f, .20f);
            sheen.raycastTarget = fill.raycastTarget = trail.raycastTarget = false;
            for (int i = 1; i < 10; i++)
                Box(track.transform, "Health tick", i * 36.5f - 1f, 0f, 2f, 20f, new Color(.025f, .04f, .08f, .42f));
            Image edge = Box(track.transform, "Impact edge", 0, 0, 3, 20, Color.clear);
            edge.rectTransform.pivot = Vector2.one;
            Text loss = Label(track.transform, "", 225, 32, 140, 28, 18, Color.white, FontStyle.Bold, TextAnchor.MiddleRight);
            loss.name = "Health lost";
            loss.rectTransform.pivot = Vector2.one;
            return new HealthGauge(fill, trail, edge, loss, color);
        }

        private sealed class HealthGauge
        {
            private readonly Image fill, trail, edge;
            private readonly Text loss;
            private readonly Color color;
            private float target = 1f, shown = 1f, lag = 1f, elapsed = 1f, lost, pulseTime;
            private float startFill, startTrail;

            public HealthGauge(Image fill, Image trail, Image edge, Text loss, Color color)
            {
                this.fill = fill;
                this.trail = trail;
                this.edge = edge;
                this.loss = loss;
                this.color = color;
                Set(1f, 1f, true);
            }

            public void Set(float health, float maximum, bool reset)
            {
                float value = maximum > 0f ? Mathf.Clamp01(health / maximum) : 0f;
                if (reset || value > target)
                {
                    shown = lag = startFill = startTrail = value;
                    elapsed = 1f;
                    lost = 0f;
                    loss.text = "";
                }
                else if (value < target)
                {
                    lost = (elapsed < .45f ? lost : 0f) + (target - value) * maximum;
                    loss.text = "−" + lost.ToString("0");
                    startFill = shown;
                    startTrail = lag;
                    elapsed = 0f;
                }
                else return;
                target = value;
                Animate(0f);
            }

            public void Animate(float delta)
            {
                if (elapsed >= 1f && target >= .3f && delta > 0f) return;
                elapsed = Mathf.Min(1f, elapsed + delta);
                float hit = Mathf.Clamp01(1f - elapsed / .18f);
                shown = Mathf.Lerp(target, startFill, hit * hit * hit);
                lag = elapsed >= .62f ? target : Mathf.SmoothStep(startTrail, target, Mathf.InverseLerp(.19f, .62f, elapsed));
                fill.rectTransform.anchorMax = new Vector2(shown, 1f);
                trail.rectTransform.anchorMax = new Vector2(lag, 1f);
                trail.color = Color.Lerp(new Color(1f, .49f, .12f), new Color(1f, .95f, .73f), hit);
                float critical = 1f - Mathf.InverseLerp(.08f, .30f, target);
                pulseTime = critical > 0f ? pulseTime + delta : 0f;
                float pulse = critical * (.5f + .5f * Mathf.Sin(pulseTime * 7f));
                Color health = Color.Lerp(color, new Color(1f, .18f, .10f), critical);
                fill.color = Color.Lerp(health, Color.white, hit * .65f + pulse * .14f);
                edge.rectTransform.anchorMin = edge.rectTransform.anchorMax = new Vector2(shown, 1f);
                edge.rectTransform.anchoredPosition = Vector2.zero;
                edge.color = new Color(1f, 1f, 1f, shown < .01f ? 0f : .38f + .6f * hit + .18f * pulse);

                float fade = Mathf.InverseLerp(.86f, .47f, elapsed);
                loss.color = new Color(1f, .53f + .47f * hit, .23f + .77f * hit, fade);
                loss.rectTransform.anchoredPosition = new Vector2(365f, -23f + 6f * Mathf.Sqrt(elapsed));
                loss.rectTransform.localScale = Vector3.one * (1f + .16f * hit);
            }
        }

        private void OnDestroy()
        {
            UnbindKeyboard();
            if (gameManager == null) return;
            gameManager.MatchStarted -= ResetStats;
            gameManager.RoundReset -= ClearCues;
            gameManager.StateChanged -= MarkDirty;
            gameManager.Impact -= Impact;
        }
    }
}
