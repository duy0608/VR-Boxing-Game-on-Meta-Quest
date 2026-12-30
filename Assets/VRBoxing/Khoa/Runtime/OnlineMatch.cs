using System;
using UnityEngine;
using VRBoxing.Phung;
using VRBoxing.Duy;

namespace VRBoxing.Khoa
{
    [Serializable]
    internal sealed class ArenaPacket
    {
        public string type, room, alias, code;
        public int seq, round, hand, kind, guard;
        public bool guest;
        public float yaw;
        public Vector3 root, head, left, right;

        // Receive-only fields are populated by Unity JsonUtility when reading the server frame.
        public string name = "", message = "", url = "";
        public bool guests = false, google = false, tired = false, otherTired = false;
        public bool blocked = false, otherBlocked = false;
        public int version = 0, ack = 0, phase = 0, hp = 0, otherHp = 0;
        public int score = 0, otherScore = 0, zone = 0, otherZone = 0;
        public float seconds = 0f, energy = 0f, otherEnergy = 0f;
        public Vector3 mine = default;
    }

    // One connection owns one account and at most one queue ticket/room.
    internal sealed class OnlineMatch : IDisposable
    {
        private float retryAt, wakeUntil;
        private bool loginOnConnect;
        internal string Endpoint { get; private set; } = ArenaRouting.Online;
        internal bool Cloud => Endpoint == ArenaRouting.Online;
        internal bool Connecting => !Connected && (wire != null || retryAt > 0);
        internal bool LoginPending => loginOnConnect;
        private readonly GameManager manager;
        private ArenaSocket wire;
        private PlayerTracking tracking;
        private EnemyAI rival;
        private float lastSeen, nextPing, nextPose, exitUntil;
        private bool previousBackground, joining;
        private int seq, pendingStrike, round;
        private string room;
        internal bool Panel, Connected, Google, Guests, Queued, Signing, NeedPin;
        internal string Account = "", Opponent = "", Status = "";
        internal bool InMatch => room != null;
        internal bool ExitPrompt => Time.realtimeSinceStartup < exitUntil;
        internal bool Busy => Queued || joining;
        internal bool CanJoin => Connected && !Signing && !Busy && (Account.Length > 0 || Guests);

        internal OnlineMatch(GameManager game)
        {
            manager = game;
        }

        internal void Open()
        {
            Panel = true;
            if (wire == null || !Cloud) OnlineServer();
        }

        internal void OnlineServer() => Connect(ArenaRouting.Online);
        internal void LocalServer() => Connect(ArenaRouting.Local);
        internal void Retry() => Connect(Endpoint);

        internal void PasteLan(string address)
        {
            if (Cloud) return;
            if (ArenaRouting.TryLan(address, out var endpoint)) Connect(endpoint);
            else Status = "Hãy sao chép IPv4 của máy chủ LAN, ví dụ 192.168.1.20.";
        }

        private void Connect(string endpoint)
        {
            if (InMatch || Busy || Signing) return;
            Dispose();
            Endpoint = endpoint;
            previousBackground = Application.runInBackground;
            Application.runInBackground = true;
            wakeUntil = Time.realtimeSinceStartup + (Cloud ? ArenaRouting.WakeWindow : 0f);
            Status = Cloud ? "Đang kết nối Ximi Online…" : "Đang kết nối phòng tập…";
            StartSocket();
        }

        private void StartSocket()
        {
            retryAt = 0;
            lastSeen = Time.realtimeSinceStartup;
            nextPing = lastSeen + 2;
            wire = new ArenaSocket(new Uri(Endpoint));
        }

        private void Post(ArenaPacket p) => wire?.Post(JsonUtility.ToJson(p));
        internal void Login()
        {
            if (Connecting && Cloud)
            {
                loginOnConnect = !loginOnConnect;
                Status = loginOnConnect ? "Sẽ mở Google khi máy chủ sẵn sàng." : "Đang kết nối Ximi Online…";
                return;
            }
            if (Signing || Account.Length > 0)
            {
                Post(new ArenaPacket { type="logout" });
                Signing = NeedPin = false;
                Account = "";
                Status = "Đã đóng phiên Google.";
            }
            else if (Connected && Google && !Busy)
            {
                Signing = true;
                Status = "Đang mở trình duyệt…";
                Post(new ArenaPacket { type="login" });
            }
        }

        internal void Verify(string pin)
        {
            if (!NeedPin || pin.Length != 6) return;
            NeedPin = false;
            Status = "Đang xác nhận…";
            Post(new ArenaPacket { type="verify", code=pin });
        }

        internal void Join(string alias)
        {
            if (!Panel || !CanJoin || manager.Match.Phase != MatchPhase.Menu) return;
            tracking = UnityEngine.Object.FindFirstObjectByType<PlayerTracking>();
            rival = UnityEngine.Object.FindFirstObjectByType<EnemyAI>();
            if (!tracking || !rival || !rival.animator)
            {
                Status = "Cần cảnh BoxingIntegrated và model đối thủ. Kiểm tra Console.";
                return;
            }
            joining = true;
            Status = "Đang gửi yêu cầu…";
            Post(new ArenaPacket { type="join", guest=Account.Length==0, alias=alias });
        }

        internal void Cancel()
        {
            joining = Queued = false;
            Post(new ArenaPacket { type="leave" });
            Status = "Đã hủy tìm trận.";
        }

        internal void Back()
        {
            if (Busy) Cancel();
            if (Signing) Login();
            Panel = false;
            if (!Cloud || !Connected) Dispose();
        }

        internal void AskLeave()
        {
            if (ExitPrompt) manager.ReturnToMenu();
            else exitUntil = Time.realtimeSinceStartup + 2.5f;
        }

        internal void Leave(bool tellServer = true)
        {
            if (!InMatch) return;
            if (tellServer) Post(new ArenaPacket {type="leave"});
            room = null;
            if (rival) rival.EndRemote();
            exitUntil = 0;
            pendingStrike = 0;
            Panel = true;
            Status = "Đã về phòng chờ.";
        }

        internal void Pump()
        {
            float now = Time.realtimeSinceStartup;
            if (wire == null)
            {
                if (retryAt == 0 || !Panel || now < retryAt) return;
                StartSocket();
            }
            while (wire.Inbox.TryDequeue(out string json))
            {
                lastSeen = now;
                try { Receive(JsonUtility.FromJson<ArenaPacket>(json)); }
                catch (Exception ex)
                {
                    Debug.LogWarning("Ximi PvP: " + ex.GetType().Name);
                    wire.Dispose();
                    break;
                }
            }
            if (wire.Closed || now-lastSeen > 12)
            {
                // A sleeping Render instance can take longer than a single WebSocket handshake.
                // Retry only before hello. Never replay a PIN, queue ticket or live fight.
                if (!Connected && Cloud && Panel && now < wakeUntil)
                {
                    wire.Dispose();
                    wire = null;
                    retryAt = now + 3f;
                    Status = loginOnConnect ? "Máy chủ đang khởi động. Google sẽ tự mở khi kết nối xong." :
                        "Máy chủ đang khởi động, game đang tự kết nối lại…";
                    return;
                }
                if (InMatch && manager.Match.Phase != MatchPhase.Finished)
                {
                    Leave(false);
                    manager.ReturnToMenu();
                }
                Dispose();
                Status = "Mất kết nối. Kiểm tra Internet hoặc mạng LAN, sau đó chọn Thử lại.";
                return;
            }
            if (Connected && now >= nextPing)
            {
                Post(new ArenaPacket {type="ping"});
                nextPing = now+2;
            }
        }

        private void Receive(ArenaPacket p)
        {
            switch (p.type)
            {
                case "hello":
                    if (Connected || p.version != 1) { wakeUntil = 0; wire.Dispose(); return; }
                    Connected = true;
                    Guests = !Cloud && p.guests;
                    Google = p.google && (Cloud || new Uri(Endpoint).IsLoopback);
                    if (Cloud) Debug.Log($"Ximi Online | protocol {p.version} | Google {Google}");
                    Status = Guests ? "Sẵn sàng tập PvP. Hai người cần chọn cùng loại tài khoản." :
                        Google ? "Hãy đăng nhập Google để đấu trực tuyến." : "Máy chủ chưa bật đăng nhập Google.";
                    bool requestLogin = loginOnConnect;
                    loginOnConnect = false;
                    if (requestLogin && Panel && Google) Login();
                    break;
                case "authorize":
                    if (!Signing || !Google || !Panel) break;
                    var target = new Uri(p.url);
                    if (target.Scheme != "https" || target.Host != "accounts.google.com" ||
                        !target.IsDefaultPort || target.UserInfo.Length > 0 ||
                        target.AbsolutePath != "/o/oauth2/v2/auth") { wire.Dispose(); return; }
                    Status = "Chọn tài khoản Google trong trình duyệt, rồi quay lại game.";
                    Application.OpenURL(target.AbsoluteUri);
                    break;
                case "pin":
                    if (!Signing) break;
                    NeedPin = true;
                    Status = string.IsNullOrEmpty(p.message) ? "Nhập mã ghép 6 chữ số vừa hiện trong trình duyệt." : p.message;
                    break;
                case "account":
                    Signing = NeedPin = false;
                    Account = p.name ?? "";
                    Status = Account.Length == 0 ? "Đã đăng xuất." : "Đã xác minh tài khoản Google.";
                    break;
                case "queued":
                    if (joining)
                    {
                        joining = false;
                        Queued = true;
                        Status = "Đang tìm đối thủ… Tự hủy sau 120 giây.";
                    }
                    break;
                case "error":
                    joining = Signing = NeedPin = Queued = false;
                    Status = p.message ?? "Yêu cầu thất bại.";
                    break;
                case "matched":
                    if (!Busy || !Panel || manager.Match.Phase != MatchPhase.Menu)
                    {
                        Cancel();
                        return;
                    }
                    joining = Queued = Panel = false;
                    Opponent = p.alias ?? "Đối thủ";
                    room = p.room;
                    round = 1;
                    seq = pendingStrike = 0;
                    nextPose = 0;
                    rival.BeginRemote();
                    manager.StartDuel();
                    break;
                case "frame":
                    if (InMatch && p.room == room && manager.Match.Phase != MatchPhase.Finished) Apply(p);
                    break;
                case "left":
                    if (!InMatch) break;
                    Leave(false);
                    manager.ReturnToMenu();
                    Status = p.message;
                    break;
            }
        }

        private void Apply(ArenaPacket f)
        {
            if (round != f.round) { pendingStrike = 0; round = f.round; }
            manager.Match.ImportArena(f.phase, f.round, f.seconds, f.hp, f.otherHp, f.score, f.otherScore);
            if (f.ack >= pendingStrike || f.phase != (int)MatchPhase.Fighting)
                manager.Blue.Sync(f.energy,f.tired);
            manager.Red.Sync(f.otherEnergy,f.otherTired);
            tracking.player.ApplyNetwork(f.hp, f.zone, f.blocked);
            rival.aiFighter.ApplyNetwork(f.otherHp, f.otherZone, f.otherBlocked);
            rival.SetRemote(f.root,f.yaw,f.head,f.left,f.right,f.guard);
            // Correct divergent origins without rewinding ordinary motion on every packet.
            var delta = f.mine - tracking.transform.position;
            delta.y = 0f;
            if (delta.sqrMagnitude > .09f && tracking.HeadTracked && !UnityEngine.XR.XRSettings.isDeviceActive)
                tracking.transform.position += delta * .45f;
        }

        internal void Strike(Punch punch)
        {
            if (!InMatch || punch.Attacker.side != FighterSide.Player) return;
            SendPose((int)punch.Hand, (int)punch.Kind);
            pendingStrike = seq;
        }

        internal void LateTick()
        {
            if (manager.CombatEnabled && Time.realtimeSinceStartup >= nextPose) SendPose(-1,0);
        }

        private void SendPose(int hand,int kind)
        {
            if (!tracking || !tracking.HeadTracked || wire == null) return;
            nextPose = Time.realtimeSinceStartup + .032f;
            var f = tracking.player;
            var origin = tracking.transform.position;
            if (UnityEngine.XR.XRSettings.isDeviceActive)
            {
                origin = tracking.head.position - tracking.SlipOffset;
                origin.y = 0;
            }
            Post(new ArenaPacket { type="pose", room=room, round=round, seq=++seq,
                root=origin, yaw=tracking.head.eulerAngles.y, head=tracking.head.position,
                left=tracking.leftPunch.glove.Center, right=tracking.rightPunch.glove.Center,
                guard=f.IsDefending ? (f.IsLowGuard ? 2 : 1) : 0, hand=hand, kind=kind });
        }

        public void Dispose()
        {
            if (wire != null || retryAt > 0) Application.runInBackground = previousBackground;
            loginOnConnect = false;
            wakeUntil = retryAt = 0;
            wire?.Dispose();
            wire = null;
            Account = "";
            Google = Guests = Connected = Queued = joining = Signing = NeedPin = false;
        }
    }
}
