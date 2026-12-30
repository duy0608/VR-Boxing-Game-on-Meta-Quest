using UnityEngine;
using UnityEngine.UI;

namespace VRBoxing.Khoa
{
    public sealed partial class UIManager
    {
        private OnlineMatch Net => gameManager.Online;
        private GameObject lobby, pinPad;
        private Button joinButton, googleButton, retryButton, pasteButton, homeButton, modeButton;
        private Text connection, accountInfo, statusInfo, serverInfo, aliasInfo, pinText, lobbyHelp, onlineHint;
        private Text enemyCaption, replayCaption, mainOnline;
        private Image myEnergy, theirEnergy;
        private Text myEnergyText, theirEnergyText;
        private string digits = "";
        private static readonly Color Jade = new Color(.04f,.40f,.37f);
        private const TextAnchor Center = TextAnchor.MiddleCenter;

        private void BuildEnergy(Transform parent, int x, out Image gauge, out Text value)
        {
            Box(parent, "Stamina background", x, 83, 238, 9, new Color(.15f,.22f,.29f));
            gauge = Box(parent, "Stamina", x, 83, 238, 9, Mint);
            value = Label(parent,"",x+241,73,124,28,15,Mint,FontStyle.Bold,TextAnchor.MiddleRight);
            Readable(value,12);
        }

        private static void Energy(Stamina bar, Image gauge, Text label)
        {
            float n = bar.Value / Stamina.Maximum;
            var color = bar.Exhausted ? Coral : n < .4f ? new Color(1,.78f,.28f) : Mint;
            gauge.rectTransform.sizeDelta = new Vector2(n*238,9);
            gauge.color = label.color = color;
            label.text = (bar.Exhausted ? "ĐUỐI SỨC " : "THỂ LỰC ") + Mathf.FloorToInt(bar.Value);
        }

        private void BuildArena()
        {
            lobby = RecordPage("Phòng PvP");
            Transform t = lobby.transform;
            Label(t,"ĐỐI KHÁNG  /  1V1",85,58,635,64,39,Color.white,FontStyle.Bold);
            MakeButton(t,"VỀ MENU",803,63,208,55,()=> { digits=""; Net.Back(); dirty=true; });
            connection = Label(t,"",88,126,925,39,19,Mint,FontStyle.Bold);
            Readable(connection,14);
            Box(t,"Server",87,181,925,113,Card);
            serverInfo = Label(t,"",106,187,626,43,21,Ice,FontStyle.Bold);
            Readable(serverInfo,14);
            onlineHint = Label(t,"",106,228,617,51,17,Muted);
            Readable(onlineHint,14);
            modeButton = MakeButton(t,"TẬP LAN",741,204,250,61,()=>
            {
                digits="";
                if (Net.Cloud) Net.LocalServer(); else Net.OnlineServer();
                dirty=true;
            },RecordBlue);
            homeButton = MakeButton(t,"MÁY NÀY",104,231,259,50,Net.LocalServer,RecordBlue);
            pasteButton = MakeButton(t,"DÁN ĐỊA CHỈ",377,231,334,50,()=>Net.PasteLan(GUIUtility.systemCopyBuffer),RecordBlue);
            retryButton = MakeButton(t,"THỬ LẠI",740,125,250,43,Net.Retry,RecordBlue);
            accountInfo = Label(t,"",88,308,540,64,22,Color.white,FontStyle.Bold);
            Readable(accountInfo,15);
            googleButton = MakeButton(t,"ĐĂNG NHẬP GOOGLE",640,310,372,61,()=>{digits=""; Net.Login(); dirty=true;},RecordBlue);
            Readable(googleButton.GetComponentInChildren<Text>(),15);
            statusInfo = Label(t,"",86,384,928,66,21,Ice,FontStyle.Bold,Center);
            Readable(statusInfo,16);
            aliasInfo = Label(t,"",88,466,924,73,19,Muted,FontStyle.Normal,Center);
            Readable(aliasInfo,14);
            joinButton = MakeButton(t,"TÌM TRẬN",201,559,698,74,()=>
            {
                if (Net.Busy) Net.Cancel(); else Net.Join(activeName);
                dirty=true;
            }, Jade);
            Readable(joinButton.GetComponentInChildren<Text>(),16);
            lobbyHelp = Label(t,"",
                84,641,932,58,17,Muted,FontStyle.Normal,Center);
            Readable(lobbyHelp,14);

            pinPad = Group("Ximi pairing code", t);
            pinText = Label(pinPad.transform,"",88,449,924,50,30,Mint,FontStyle.Bold,Center);
            for (int i=0;i<10;i++)
            {
                string key = ((i+1)%10).ToString();
                MakeButton(pinPad.transform,key,99+i*91,510,83,56,()=>
                {
                    if (digits.Length<6) digits+=key;
                    dirty=true;
                },RecordBlue);
            }
            MakeButton(pinPad.transform,"XÓA",102,578,290,50,()=>{ digits=""; dirty=true; });
            MakeButton(pinPad.transform,"XÁC NHẬN",402,578,588,50,()=>
            {
                if (digits.Length==6) { Net.Verify(digits); digits=""; dirty=true; }
            },Jade);
            lobby.SetActive(false);
        }

        private void RefreshArena(bool inMenu)
        {
            bool open = inMenu && Net.Panel;
            lobby.SetActive(open);
            mainOnline.text = Net.Account.Length>0 ? "PVP  •  "+Net.Account : "PVP  /  GOOGLE";
            if (!open) return;
            if (!Net.NeedPin) digits="";
            bool logged = Net.Account.Length > 0;
            bool locked = Net.Busy || Net.Signing || Net.LoginPending || logged;
            connection.text = Net.Connecting ? "ĐANG KẾT NỐI…" : !Net.Connected ? "CHƯA KẾT NỐI" :
                Net.Cloud ? "ĐÃ KẾT NỐI    /    XIMI ONLINE" : "ĐÃ KẾT NỐI    /    PHÒNG TẬP LAN";
            connection.color = Net.Connected ? Mint : Muted;
            serverInfo.text = Net.Cloud ? "Đấu trực tuyến    •    1 đấu 1" : "Máy chủ    " + Net.Endpoint;
            onlineHint.gameObject.SetActive(Net.Cloud);
            onlineHint.text = logged ? "Đã đăng nhập. Chọn Tìm trận để gặp đối thủ." :
                "Đăng nhập Google và nhập mã 6 số từ trình duyệt.";
            modeButton.interactable = !locked;
            modeButton.GetComponentInChildren<Text>().text = Net.Cloud ? "TẬP LAN" : "TRỰC TUYẾN";
            pasteButton.gameObject.SetActive(!Net.Cloud);
            homeButton.gameObject.SetActive(!Net.Cloud);
            pasteButton.interactable = homeButton.interactable = !locked;
            retryButton.gameObject.SetActive(!Net.Connected && !Net.Connecting);
            lobbyHelp.text = Net.Cloud ? "Hai người dùng hai tài khoản Google khác nhau. Có thể chơi qua hai mạng Wi-Fi." :
                "Máy chủ chọn Máy này. Máy thứ hai sao chép IPv4 của máy chủ rồi chọn Dán địa chỉ.";
            accountInfo.text = logged ? "Google    /    "+Net.Account :
                !Net.Cloud && Net.Connected && !Net.Google ? "Khách LAN" : "Tài khoản thi đấu";
            googleButton.interactable = !Net.Busy && (Net.Connected && Net.Google || Net.Cloud && Net.Connecting);
            googleButton.GetComponentInChildren<Text>().text = Net.Signing || Net.LoginPending ? "HỦY ĐĂNG NHẬP" :
                logged ? "ĐĂNG XUẤT" : "ĐĂNG NHẬP GOOGLE";
            googleButton.image.color = googleButton.interactable && !logged ? new Color(.06f,.37f,.77f) : RecordBlue;
            statusInfo.text = Net.Status;
            joinButton.gameObject.SetActive(!Net.NeedPin);
            aliasInfo.gameObject.SetActive(!Net.NeedPin);
            pinPad.SetActive(Net.NeedPin);
            pinText.text = digits.PadRight(6,'_');
            string alias = string.IsNullOrEmpty(activeName) ? "Võ sĩ (số ngẫu nhiên)" : activeName;
            aliasInfo.text = "Tên đối thủ sẽ thấy    /    " + alias +
                "\n3 hiệp × 45 giây    •    Không tạm dừng    •    Tách khỏi xếp hạng AI";
            joinButton.interactable = Net.Busy || Net.CanJoin;
            joinButton.image.color = Net.Busy ? new Color(.57f,.18f,.17f) : Net.CanJoin ? Jade : Card;
            joinButton.GetComponentInChildren<Text>().text = Net.Busy ? "HỦY TÌM TRẬN" :
                logged ? "TÌM TRẬN  •  GOOGLE" : Net.Guests ? "TÌM TRẬN  •  KHÁCH LAN" : "TÌM TRẬN 1V1";
        }
    }
}
