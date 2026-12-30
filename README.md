# Ximi-VR-Boxing v3.0

**Nhóm 10 · Ximi** | Game boxing góc nhìn thứ nhất trên Unity. Đấu với AI ngoại tuyến hoặc ghép trận 1v1 qua Internet. Có thể chơi trên Windows bằng bàn phím, chuột và chế độ giả lập VR (F2).

**[Tải game Windows x64](https://github.com/duy0608/VR-Boxing-Game-on-Meta-Quest/releases/download/v3.0/Ximi-VR-Boxing-v3.0-Windows-x64.zip)** · [Bản phát hành v3.0](https://github.com/duy0608/VR-Boxing-Game-on-Meta-Quest/releases/tag/v3.0) · [Điều khiển](#điều-khiển) · [Thể lực](#thể-lực) · [Luật đấu](#luật-đấu) · [SQLite](#dữ-liệu-sqlite) · [Unity](#mở-bằng-unity) · [Quest](#quest-3-và-openxr) · [Kiểm thử](#kiểm-thử)

## Chơi PvP qua Internet

1. Cả hai người cùng tải **bản Windows x64 v3.0**, giải nén toàn bộ vào thư mục mới và mở `Ximi-VR-Boxing.exe`. Giữ nguyên thư mục `Ximi-VR-Boxing_Data` bên cạnh tệp chạy.
2. Chọn **PVP / GOOGLE**. Game tự kết nối đến Ximi Online trên Render. Hai máy có thể dùng hai mạng Wi-Fi khác nhau. Người chơi chỉ cần Internet và trình duyệt.
3. Bấm **ĐĂNG NHẬP GOOGLE** một lần. Nếu máy chủ đang khởi động, game sẽ thử kết nối lại và mở trình duyệt khi sẵn sàng. Nếu hết thời gian chờ, chọn **THỬ LẠI**.
4. Chọn tài khoản Google trong trình duyệt. Quay lại game, nhập mã **6 số** từ trang Ximi trong **90 giây** rồi bấm **XÁC NHẬN**. Giữ kín mã này.
5. Hai người dùng hai tài khoản khác nhau và cùng bấm **TÌM TRẬN • GOOGLE**. Máy chủ ghép người theo thứ tự vào hàng chờ. Khi đủ hai người, trận đấu bắt đầu sau 3 giây.

**Mở thẳng phòng chờ trên Windows.** Trong thuộc tính shortcut, thêm một dấu cách và `-ximi-online` sau đường dẫn tệp EXE. Ví dụ `"D:\Games\Ximi-VR-Boxing\Ximi-VR-Boxing.exe" -ximi-online`. Mở bình thường vẫn vào menu chính để chọn AI hoặc PvP.

**Tập ngoại tuyến và phát triển.** Chọn **ĐẤU VỚI AI** để chơi một mình. Muốn tập với bạn trong mạng riêng, xem [thử trên một máy](#thử-trên-một-máy) hoặc [hai máy cùng LAN](#hai-máy-cùng-lan). Trong phòng tập, chọn **TRỰC TUYẾN** để về Render. Đăng xuất trước khi đổi máy chủ nếu đang có phiên Google. Nếu mở mã nguồn công khai bằng Unity, hãy [khôi phục model](#khôi-phục-nhân-vật-trước-khi-mở-editor) trước khi mở Editor.

## Thử trên một máy

1. Thêm thư mục **Ximi-VR-Boxing** trong Unity Hub và mở bằng **6000.3.28f1**. Chọn Windows, mở **VR Boxing → Integration → Open Integrated Scene**. Nhấn **Play** rồi chọn **ĐẤU VỚI AI** để thử thể lực. Chế độ này hoạt động ngoại tuyến.
2. Để thử PvP, dừng Play, chọn **VR Boxing → Integration → Build Integrated Windows**. Có thể đóng Editor và chạy [Build-Windows.cmd](Tools/Build-Windows.cmd) nếu Unity nằm ở đường dẫn mặc định của Hub. Với thư mục khác, đặt biến `UNITY_EDITOR` trỏ tới `Unity.exe` hoặc dùng menu Unity.
3. Máy chạy máy chủ cần **Python 3.11 trở lên**. Chạy [Start-Local.cmd](Server/Start-Local.cmd). Lần đầu cần Internet để tạo môi trường riêng và cài thư viện. Giữ cửa sổ này mở. Kiểm tra [trạng thái máy chủ](http://127.0.0.1:8787/health) trên máy đó, tìm chữ `Ximi`.
4. Chạy [Play-Two.cmd](Tools/Play-Two.cmd) để mở hai cửa sổ của bản vừa build. Cũng có thể mở một bản EXE và một phiên Play trong Editor. Đặt hai tên võ sĩ khác nhau để dễ đối chiếu. Trong mỗi cửa sổ chọn **PVP / GOOGLE → TẬP LAN → MÁY NÀY → TÌM TRẬN • KHÁCH LAN**. Sau khi ghép, cả hai bắt đầu đếm ngược 3 giây.
5. Dùng **Alt + Tab** để chuyển cửa sổ. Bàn phím và chuột điều khiển cửa sổ đang được chọn. Thử tiến một bước bằng **W**, nhắm vào đầu và nhấn **J**. Đối chiếu hai thanh máu, điểm số và thể lực giữa hai cửa sổ. Dùng hai máy để hai người có thể di chuyển và đánh cùng lúc.

Chỉ mở **một** máy chủ cho mỗi nhóm. Nếu muốn đổi chế độ, đóng máy chủ cũ bằng **Ctrl + C**, mở tệp tương ứng và chọn lại **MÁY NÀY** hoặc **DÁN ĐỊA CHỈ** trong phòng tập.

## Hai máy cùng LAN

| Máy | Thao tác |
| --- | --- |
| A · chủ phòng | Mở [Start-LAN.cmd](Server/Start-LAN.cmd) thay cho Start-Local. Xem IPv4 của Wi-Fi hoặc Ethernet đang dùng, ví dụ `192.168.1.20`. Mở game và chọn **PVP / GOOGLE → TẬP LAN → MÁY NÀY**. |
| B · người chơi | Chép toàn bộ thư mục `Builds/Integrated-Windows` từ máy A. Mở `Ximi-VR-Boxing.exe`, sao chép IPv4 của A rồi chọn **PVP / GOOGLE → TẬP LAN → DÁN ĐỊA CHỈ**. Game tự thêm cổng và đường dẫn `/ws`. Máy B chỉ cần game. |
| Cả hai | Chờ **ĐÃ KẾT NỐI**, cùng chọn **TÌM TRẬN • KHÁCH LAN**. Có thể thử F2, nghiêng Q/E, đỡ Shift và đỡ thấp C + Shift. |

**Nếu kết nối lỗi**, từ B thử mở `http://192.168.1.20:8787/health` với IP thực của A. Kiểm tra hai máy cùng mạng, Wi-Fi cho phép các thiết bị kết nối với nhau và tường lửa trên A cho phép Python nhận TCP 8787 trong mạng riêng. Địa chỉ `127.0.0.1` luôn trỏ về chính máy đang thao tác. Chế độ khách dùng WebSocket không mã hóa và chỉ dành cho LAN tin cậy. Không chuyển tiếp cổng 8787 ra Internet.

## Đăng nhập Google

**Máy chủ trực tuyến của nhóm.** Bản v3.0 dùng cố định `wss://ximi-vr-boxing.onrender.com/ws` trong [ArenaRouting.cs](Assets/VRBoxing/Khoa/Core/ArenaRouting.cs). Máy chủ dùng `PUBLIC_ORIGIN=https://ximi-vr-boxing.onrender.com` và URI chuyển hướng `https://ximi-vr-boxing.onrender.com/oauth/google/callback`. Các khóa OAuth chỉ đặt trên máy chủ. Nếu thay tên miền, nhóm cần cập nhật cả máy chủ, Google Cloud và bản game.

### Thử OAuth cục bộ cho nhà phát triển

Chế độ khách đủ để demo hai máy. Để thử tài khoản Google thật trên máy chủ cục bộ, dùng trình duyệt của **chính máy chạy server và game**, có Internet.

1. Trong [Google Cloud Console](https://console.cloud.google.com/auth/clients), tạo hoặc chọn dự án, cấu hình màn hình đồng ý của Google Auth Platform và thêm người thử nếu dự án đang ở chế độ Testing.
2. Tạo OAuth client loại **Web application**. Trong **Authorized redirect URIs**, đăng ký chính xác `http://localhost:8787/oauth/google/callback`. Không thêm dấu gạch chéo cuối. Xem [hướng dẫn OAuth cho ứng dụng web của Google](https://developers.google.com/identity/protocols/oauth2/web-server).
3. Chạy [Start-Google.cmd](Server/Start-Google.cmd) rồi nhập **Client ID** và **Client Secret** ở cửa sổ máy chủ. Phần nhập Secret được ẩn. Có thể đặt sẵn hai biến môi trường `GOOGLE_CLIENT_ID` và `GOOGLE_CLIENT_SECRET` chỉ cho tiến trình server. Không đặt chúng trong Unity, tệp CMD, ảnh chụp, Git hoặc ZIP.
4. Trong game chọn **PVP / GOOGLE → TẬP LAN → MÁY NÀY → ĐĂNG NHẬP GOOGLE**, chọn tài khoản trong trình duyệt. Trở lại đúng cửa sổ game, bấm 6 số vừa hiện trên trình duyệt và **XÁC NHẬN** trong 90 giây. Mã này do Ximi tạo cho phiên ghép. Không chia sẻ mã. Có thể bấm **ĐĂNG XUẤT** ngay tại phòng chờ.
5. Để thử ghép trận bằng Google trên một máy, đăng nhập **hai tài khoản khác nhau** ở hai cửa sổ, rồi cùng chọn **TÌM TRẬN • GOOGLE**. Khách và người đã xác minh nằm ở hai hàng chờ riêng. Một tài khoản chỉ được có một lượt tìm trận hoặc một trận đang diễn ra.

[login.py](Server/login.py) xử lý mã ủy quyền và kiểm tra chữ ký ID token, nhà phát hành, thời hạn, đối tượng nhận và nonce. Unity nhận tên hiển thị của chính người chơi. Đối thủ thấy bí danh võ sĩ. Phiên Google chỉ tồn tại trong bộ nhớ đến khi đăng xuất hoặc ngắt kết nối. Tài khoản không đồng bộ lịch sử SQLite giữa các máy.

## Thể lực

Mỗi võ sĩ có **100 điểm** dùng chung cho hai tay. Hai thanh nằm dưới thanh máu. Một cú đấm thẳng tốn **20**, móc ngang **25**, móc lên **30**. Khi đã tung đòn, đánh hụt hay bị đỡ vẫn mất thể lực. Động tác ngắm hoặc hủy trước khi tung đòn không mất điểm.

- Sau **1,25 giây** không tung đòn, võ sĩ hồi **16 điểm mỗi giây** trong thời gian giao đấu. Mỗi hiệp mới bắt đầu với 100 điểm.
- Dưới **20 điểm**, thanh chuyển đỏ, hiện **ĐUỐI SỨC** và khóa đòn mới cho đến khi hồi đủ **40**. Võ sĩ vẫn có thể di chuyển, né và đỡ. AI cũng phải nghỉ và ngừng nối đòn khi thiếu thể lực.
- Để kiểm tra, lùi khỏi tầm đánh và luân phiên J/K năm cú thẳng nhanh. Cú thứ sáu bị chặn. Sau khoảng **3,75 giây** từ cú cuối, thanh từ 0 lên 40 và có thể đấm lại.

## Ghép trận và tính điểm PvP

[OnlineMatch.cs](Assets/VRBoxing/Khoa/Runtime/OnlineMatch.cs) gửi tư thế và tín hiệu đấm. [Máy chủ](Server/server.py) ghép hai người theo thứ tự chờ cùng loại tài khoản. Mỗi cặp có mã phòng riêng. Bấm **HỦY TÌM TRẬN** hoặc chờ 120 giây để hủy. Không có bot thay người đang chờ.

[Luật PvP](Server/arena.py) do máy chủ xử lý khoảng 30 lần mỗi giây. Hai phía nhận cùng diễn biến hiệp, vị trí, hướng, găng, trạng thái đỡ, HP, thể lực và điểm. PvP xét ba vùng **đầu, ngực, bụng**. Đỡ cao che đầu và ngực, đỡ thấp che ngực và bụng. Khi đỡ đúng hướng và đúng vùng, sát thương và điểm giảm một nửa trước khi làm tròn. Các mức độ khó và 11 vùng chi tiết bên dưới áp dụng khi đấu AI.

Mỗi trận có ba hiệp 45 giây, nghỉ 8 giây, hồi máu và thể lực giữa hiệp. Có thể thắng KO hoặc theo tổng điểm. PvP không tạm dừng. Nhấn **Esc hai lần trong 2,5 giây** để rời trận. Nếu một bên rời hoặc mất kết nối, hệ thống hủy trận và báo cho bên còn lại. Sau khi đấu xong, chọn **PHÒNG PVP** để tìm đối thủ mới. Kết quả PvP độc lập với lịch sử và bảng xếp hạng AI.

## Điều khiển

Trên PC, nhấn **F2** ở menu hoặc trong trận để chuyển chế độ. Trong Unity Editor, bấm vào tab **Game** trước khi thử phím.

| Thao tác | PC thường | Giả lập VR bằng F2 |
| --- | --- | --- |
| Di chuyển | W / A / S / D | W / A / S / D |
| Nhìn quanh | Rê chuột | Rê chuột khi thả cả hai nút. Có thể dùng ← / → để xoay ngang |
| Đấm trái / phải | J / K hoặc nhấp chuột trái / phải | Giữ nút chuột cùng bên, kéo và thả để đấm. Nhấp nhanh hoặc bấm J / K để ra đòn ngay |
| Chỉnh hướng và tầm | Ngắm theo góc nhìn | Kéo ngang, dọc hoặc chéo. Kéo lên để nâng găng và đấm xa hơn, kéo xuống để hạ găng và đấm gần hơn |
| Móc ngang / móc lên | Shift + J hoặc Shift + K / Shift + J + K cùng lúc | Kéo để chỉnh hướng găng, không có phím móc riêng |
| Nghiêng né | Giữ Q sang trái hoặc E sang phải | Giữ Q hoặc E, kể cả khi đang kéo găng |
| Hạ người / đỡ thấp | C / C + Shift | C / C + Shift |
| Đỡ cao | Giữ Shift | Giữ Shift để đỡ và hủy cú đang chuẩn bị |
| Tạm dừng / tiếp tục khi đấu AI | Esc | P hoặc Esc |
| Đặt lại góc nhìn và tầm | — | R |

**Thử một chuỗi đòn với F2.** Rê chuột để nhìn vào ngực đối thủ. Giữ chuột trái, kéo chéo lên phải rồi thả để đấm cao. Giữ chuột phải, kéo chéo xuống trái rồi thả để đánh thấp. Khi kéo găng, camera giữ nguyên góc nhìn. Thả cả hai nút để nhìn quanh.

Mỗi găng có tầm riêng trong hiệp, mặc định **68 cm**, điều chỉnh được từ **53 đến 81 cm**. Nếu giữ cả hai nút, găng của nút nhấn sau nhận chuyển động chuột. Thả nút nào thì găng đó ra đòn. Màn hình hiển thị tay và tầm đang chỉnh. Khoảng cách thực tế còn phụ thuộc vào tư thế và va chạm.

Khi có phiên XR trên PC, **F3** chuyển giữa chuột và tay cầm. Hướng nhìn vẫn theo kính. Nếu chưa nhận đủ hai tay cầm, game tiếp tục cho dùng chuột.

## Luật đấu

Phần này mô tả trận đấu với AI trong cảnh chính.

- Mỗi trận có **3 hiệp**, mỗi hiệp **45 giây**, nghỉ **8 giây** giữa hai hiệp. Cảnh `BoxingIntegrated` hồi máu hai bên về **100 HP** trước hiệp mới và giữ tổng điểm.
- Hạ đối thủ xuống 0 HP để thắng bằng KO. Hai võ sĩ cùng gục trong một lần xử lý thì hòa. Hết hiệp cuối, bên nhiều điểm hơn thắng. Bằng điểm thì hòa.
- Mỗi cú đấm chỉ tính một lần dù đi qua nhiều vùng. Đỡ trúng bằng găng hoặc cẳng tay giảm một nửa sát thương và điểm trước khi làm tròn. Đòn lọt qua vùng hở vẫn tính đủ.
- Đánh trúng liên tiếp để nối chuỗi. Chuỗi kết thúc sau 1,05 giây không đánh trúng, khi bị chặn hoặc khi nhận đòn không đỡ được. Độ dài chuỗi không làm tăng sát thương.
- Thanh máu có 10 vạch. Màu cam biểu thị phần máu vừa mất. Khi còn dưới 30% máu, thanh đổi màu và nhấp nhẹ. Trong menu, dùng **− / +** để chỉnh âm nền hoặc tắt toàn bộ âm thanh.

<details>
<summary><strong>Sát thương và điểm của 11 vùng cơ thể</strong></summary>

Các cột đòn đánh là lượng HP mất khi trúng đòn bàn phím ở chế độ PC thường, khi không đỡ. Trong XR, vận tốc tay quyết định lực đấm. Đối thủ dùng sát thương theo độ khó.

| Vùng chạm | Hệ số | Đấm thẳng | Móc ngang | Móc lên | Điểm |
| --- | --- | --- | --- | --- | --- |
| Đầu | 1,40 | 22 | 28 | 32 | 14 |
| Cổ | 1,10 | 18 | 22 | 25 | 11 |
| Ngực | 1,00 | 16 | 20 | 23 | 10 |
| Bụng | 0,90 | 14 | 18 | 21 | 9 |
| Hông | 0,70 | 11 | 14 | 16 | 7 |
| Vai và bắp tay | 0,60 | 10 | 12 | 14 | 6 |
| Đùi | 0,50 | 8 | 10 | 12 | 5 |
| Cẳng tay | 0,40 | 6 | 8 | 9 | 4 |
| Găng | 0,30 | 5 | 6 | 7 | 3 |
| Cẳng chân | 0,30 | 5 | 6 | 7 | 3 |
| Bàn chân và ngón chân | 0,15 | 2 | 3 | 3 | 2 |

</details>

<details>
<summary><strong>Độ khó và cách đối thủ ra đòn</strong></summary>

Thông số cơ bản lấy từ [EnemyAI.cs](Assets/VRBoxing/Phung/EnemyAI.cs). Thời điểm tấn công thực tế còn phụ thuộc vào khoảng cách, góc đối mặt và tư thế của người chơi.

| Mức | Khoảng chờ | Chuẩn bị đấm | Giữ thế thủ | Sát thương gốc |
| --- | ---: | ---: | ---: | ---: |
| Dễ | 1,50 giây | 0,42 giây | 0,27 giây | 9 |
| Vừa | 1,05 giây | 0,30 giây | 0,22 giây | 13 |
| Khó | 0,72 giây | 0,23 giây | 0,18 giây | 17 |

Đối thủ quan sát vùng hở khi chuẩn bị đấm và chốt mục tiêu khi vươn tay. Hãy bước ngang hoặc nghiêng né khi đối thủ bắt đầu ra đòn. Ở mức Vừa và Khó, đối thủ có thể nối thêm đòn sau khi thu tay.

</details>

## Dữ liệu SQLite

**Nâng cấp từ bản cũ trên Windows.** Khi chưa có tệp mới, game tìm lại cơ sở dữ liệu trong thư mục sản phẩm `Khoa-VR-Boxing` cũ và tiếp tục dùng tệp đó tại chỗ. Hãy giữ thư mục cũ trong LocalLow. Bạn có thể cần nhập lại tên võ sĩ trước đây để xem đúng hồ sơ.

Game tạo `Application.persistentDataPath/Ximi/VRBoxing_Ximi.db` trên thiết bị khi dùng hồ sơ hoặc mở bảng xếp hạng lần đầu. Không cần cài máy chủ cơ sở dữ liệu. Tên võ sĩ được chuẩn hóa Unicode, bỏ khoảng trắng thừa và so khớp không phân biệt chữ hoa, chữ thường. `PlayerPrefs` ghi nhớ hồ sơ gần nhất và kỷ lục chung cũ.

| Bảng hoặc khung nhìn | Nội dung |
| --- | --- |
| `players` | Mã võ sĩ và tên hiển thị khi lưu lần đầu |
| `matches` | Mã trận, võ sĩ, thời điểm kết thúc theo UTC, độ khó, bên thắng và lý do kết thúc |
| `rounds` | Điểm riêng và HP cuối hiệp của hai bên. Khóa gồm mã trận và số hiệp |
| `match_results` | Tổng điểm hai bên, số hiệp, kết quả và lý do kết thúc |
| `leaderboard` | Số trận, số thắng, số hòa, tỷ lệ thắng và điểm cao nhất của từng võ sĩ |

**Cách đọc kết quả.** Nếu điểm tích lũy cuối ba hiệp là 24, 38 và 48 thì lịch sử ghi 24, 14 và 10 điểm. Bảng xếp hạng gộp cả ba độ khó, ưu tiên điểm cao nhất, sau đó đến số trận thắng và tỷ lệ thắng. Tỷ lệ thắng tính trên toàn bộ trận hoàn tất, gồm cả trận hòa. Mỗi trang hiển thị tối đa 6 mục.

<details>
<summary><strong>Ghi dữ liệu, xử lý lỗi và truy vấn mẫu</strong></summary>

1. [UIManager.Records.cs](Assets/VRBoxing/Khoa/Runtime/UIManager.Records.cs) chuyển hồ sơ cho [MatchRecorder](Assets/VRBoxing/Khoa/Storage/MatchRecords.cs). Bài kiểm tra chạy trực tiếp khi chưa chọn hồ sơ sẽ không thay đổi bảng xếp hạng.
2. Khi nhận `RoundEnded`, bộ ghi lưu tạm điểm tăng thêm và máu trước khi hồi. Về menu giữa trận sẽ hủy dữ liệu tạm.
3. Khi nhận `MatchFinished`, [MatchDatabase](Assets/VRBoxing/Khoa/Storage/MatchDatabase.cs) ghi hồ sơ, trận và các hiệp trong một giao dịch. Nếu lỗi, SQLite hoàn tác. Bấm thử lại khi bảng kết quả còn mở để lưu cùng mã trận, tránh ghi trùng. **CHƠI LẠI** tạo mã trận mới.
4. [SqliteSession.cs](Assets/VRBoxing/Khoa/Storage/SqliteSession.cs) dùng giao diện SQLite trên máy tính và `SQLiteDatabase` khi biên dịch cho Android.

Dùng [lược đồ phiên bản 1](Database/VRBoxing_Ximi.sql) với một cơ sở dữ liệu thử nghiệm trống. Tệp [TruyVan.sql](Database/TruyVan.sql) có ba truy vấn chỉ đọc để xem lịch sử, chi tiết trận gần nhất và bảng xếp hạng. [Nguồn thư viện SQLite x64](Database/SQLite-nguon.txt) có kèm mã kiểm tra của thư viện.

</details>

## Mở bằng Unity

Dự án dùng **Unity 6000.3.28f1**. Thư mục gốc chứa `Assets`, `Packages` và `ProjectSettings`. Cảnh chính là [BoxingIntegrated.unity](Assets/VRBoxing/Integration/BoxingIntegrated.unity).

### Khôi phục nhân vật trước khi mở Editor

Kho công khai giữ cấu hình nhập của Unity trong các tệp `.meta`. Nhóm quản lý riêng FBX gốc và ảnh màu. Bản Windows đã đóng gói các tài nguyên để chơi ngay.

1. Tạo thư mục `model` cạnh thư mục dự án, đặt hai tệp gốc `AImodel.fbx` và `player.fbx` của nhóm vào đó. Trong thư mục gốc dự án, chạy `python Tools/Install-CharacterModels.py ../model`. [Script cài nhân vật](Tools/Install-CharacterModels.py) dùng Python 3 để chép hai model và tách ảnh màu nhúng trong FBX.
2. Dùng bộ hoạt ảnh của nhóm hoặc tải **X Bot** và các clip tương ứng từ [Mixamo](https://www.mixamo.com/) theo định dạng **FBX for Unity**. Đặt `X Bot.fbx` vào `Assets/VRBoxing/Integration/Models/Resources/VRBoxingModels/`.
3. Đặt các clip vào `Assets/VRBoxing/Integration/Models/Opponent/`. Giữ tên khớp với các tệp [cấu hình nhập](Assets/VRBoxing/Integration/Models/Opponent) để Unity liên kết đúng hoạt ảnh. Nếu đã mở Unity khi thiếu FBX, đóng Editor và khôi phục các tệp `.fbx.meta` gốc trước khi mở lại.

<details>
<summary><strong>Tên tệp hoạt ảnh trong thư mục Opponent</strong></summary>

- `X Bot@Center Block.fbx`
- `X Bot@Head Hit.fbx`
- `X Bot@Hit To Body.fbx`
- `X Bot@Idle (1).fbx`
- `X Bot@Jab Cross.fbx`
- `X Bot@Knocked Out.fbx`
- `X Bot@Lead Jab.fbx`

</details>

### Chạy và đóng gói trên Windows

1. Trong Unity Hub, thêm thư mục gốc của dự án và đợi Unity nhập xong các gói. Chọn **File → Build Profiles → Windows**.
2. Mở **VR Boxing → Integration → Open Integrated Scene**, nhấn **Play** và bấm vào tab **Game**. Dùng **F2** để thử hai găng bằng chuột ngay trong Unity.
3. Chọn **VR Boxing → Integration → Build Integrated Windows** để xuất `Builds/Integrated-Windows/Ximi-VR-Boxing.exe`. Khi gửi game, nén toàn bộ thư mục `Integrated-Windows`.
4. Để đóng gói mã nguồn cho nhóm, chạy `.\Tools\Package-Project.ps1` bằng PowerShell từ thư mục gốc. Script tạo `Ximi-VR-Boxing-Project.zip` bên cạnh thư mục dự án. Gói này chứa cả thư mục `Assets` trên máy. Hãy kiểm tra tài nguyên riêng trước khi chia sẻ công khai.

## Quest 3 và OpenXR

**Chơi bằng chuột trên PC** chỉ cần chế độ F2. **Quest Link** chạy game trên máy tính và dùng kính để hiển thị. Muốn chạy độc lập trên Quest 3, hãy tạo APK cho Android. Hai bản phát hành hiện cung cấp gói chơi trên Windows.

<details>
<summary><strong>Chạy qua Quest Link hoặc thử với Meta XR Simulator</strong></summary>

- Với Quest Link, chọn cấu hình **Windows**, kết nối kính, chọn Meta Quest Link làm OpenXR runtime trên PC, rồi chạy **VR Boxing → Integration → Enable Quest Link for Editor and PC**.
- Khi thử Meta XR Simulator, nếu cả cửa sổ **Game** và trình giả lập chỉ hiện nền tối, dừng Play. Vào **Edit → Project Settings → XR Plug-in Management → OpenXR → PC**, chuyển **Render Mode** sang **Multi-pass** rồi chạy lại. Đây là cấu hình đã giúp hiển thị menu và võ đài khi nhóm thử dự án.
- Trong phiên XR, camera lấy tư thế từ kính. Dùng **F3** nếu cần đổi nguồn điều khiển hai tay trên PC. Khi thử bàn phím và chuột trong Editor, đặt tiêu điểm vào tab **Game**.

</details>

<details>
<summary><strong>Tạo APK và thử trên kính Quest 3</strong></summary>

1. Trong Unity Hub, cài **Android Build Support**, **Android SDK & NDK Tools** và **OpenJDK** cho phiên bản Editor của dự án. Dùng bộ công cụ đi kèm Unity trong **Preferences → External Tools**.
2. Chuyển **File → Build Profiles** sang **Android**. Dùng cảnh `BoxingIntegrated` và chạy **VR Boxing → Integration → Configure Quest Android**. Công cụ cấu hình IL2CPP, ARM64, Vulkan và API tối thiểu 29.
3. Trong **Project Settings → XR Plug-in Management → Android**, kiểm tra **OpenXR** và **Initialize XR on Startup**. Bật **Meta Quest Support**, **Meta Quest Touch Plus Controller Profile** và **Oculus Touch Controller Profile**. Kiểm tra thiết bị đích Quest 3, **Active Input Handling → Input System Package (New)** và xử lý lỗi trong **Project Validation**.
4. Chọn **VR Boxing → Integration → Build Quest APK**. Bật Developer Mode và cho phép USB debugging trên kính. Dùng **Build and Run** hoặc cài từ thư mục dự án bằng lệnh sau.

```sh
adb install -r Builds/Quest/VRBoxing-Integrated.apk
```

5. Nhìn vào nút rồi bấm **A/X** để chọn. Trước khi giao đấu, bấm **B** tay phải để căn chiều cao đối thủ. Trong trận, dùng cần trái để di chuyển theo hướng nhìn. Kiểm tra hướng tay, rung sau đòn trúng và vị trí HUD trên kính.

Tham khảo [quy trình phát triển cho Meta Quest](https://docs.unity3d.com/6000.0/Documentation/Manual/xr-meta-quest-develop.html), [OpenXR Input và haptics](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.16/manual/input.html) và [Meta Quest Support](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.16/manual/features/metaquest.html).

</details>

## Kiến trúc

| Thành viên | Phần việc | Thành phần chính |
| --- | --- | --- |
| [Duy](Assets/VRBoxing/Duy) | Theo dõi kính và hai tay, điều khiển PC, giả lập, nhận diện cú đấm, phản hồi rung | `PlayerTracking`, `BoxingSimulator`, `PunchDetector`, `Glove`, `HeightCalibrator` |
| [Phụng](Assets/VRBoxing/Phung) | Võ sĩ, va chạm, đỡ đòn, máu và hành vi đối thủ | `Fighter`, `HitBox`, `EnemyAI` |
| [Khoa](Assets/VRBoxing/Khoa) | Luật trận, đồng hồ, điểm, giao diện và âm thanh | `MatchController`, `Round`, `GameManager`, `FighterBridge`, `UIManager`, `MatchAudio` |

Thư mục [Integration](Assets/VRBoxing/Integration) ghép ba phần vào một cảnh, điều khiển tư thế và gắn vùng trúng đòn lên nhân vật. [Khoa/Core](Assets/VRBoxing/Khoa/Core) chứa luật trận bằng C# độc lập với Unity. [Khoa/Storage](Assets/VRBoxing/Khoa/Storage) quản lý hồ sơ, hiệp đấu và SQLite.

### Từ cú đấm đến kết quả trận AI

[Stamina.cs](Assets/VRBoxing/Khoa/Core/Stamina.cs) quản lý thể lực. Khi võ sĩ chuẩn bị tung đòn, `GameManager.CommitSwing` kiểm tra và trừ chi phí một lần, kể cả khi cú đấm sau đó không trúng.

1. `PlayerTracking` đọc đầu vào. Với tay được theo dõi, `PunchDetector` lọc vận tốc, kiểm tra quãng tiến và yêu cầu thu tay trước cú tiếp theo. Mỗi [Punch](Assets/VRBoxing/Duy/Punch.cs) có `PunchId` riêng, tay, tốc độ, sát thương gốc, bên tấn công và găng nguồn.
2. `Glove` quét quãng đường găng di chuyển giữa hai mẫu. `HitBox` chuyển vùng va chạm cho `Fighter`. Võ sĩ kiểm tra trạng thái giao đấu, phe, trận và mã đòn. Mọi vùng của một võ sĩ dùng chung `HashSet<Guid>` để ngăn trừ máu hai lần.
3. `Fighter` tính máu và điểm, gọi `FighterBridge.ReportHitReceived` đúng một lần trên bên nhận đòn. `HitBox` chỉ yêu cầu rung tay tương ứng khi đòn hợp lệ. Muốn đồng bộ riêng máu, dùng `ReportHealth`.
4. `GameManager` gom kết quả trong `LateUpdate` theo thứ tự thực thi 1000 để xét cả trường hợp cùng KO. `MatchController` quyết định kết quả. `UIManager` cập nhật HUD, `MatchAudio` phát âm báo và `MatchRecorder` lưu khi kết thúc trận.

<details>
<summary><strong>Cấu hình cảnh, Inspector và va chạm</strong></summary>

Giữ một camera có tag `MainCamera` và một `AudioListener` hoạt động. Đặt `XR Origin` tại sàn, giữ tỷ lệ `(1, 1, 1)` và hướng đối thủ theo trục `+Z`. Giữ nguyên tệp [BoxingTracking.inputactions](Assets/VRBoxing/Integration/BoxingTracking.inputactions) khi ghép lại cảnh.

| Đối tượng | Thành phần và liên kết cần kiểm tra |
| --- | --- |
| `Arena` | Sàn, góc đài và dây đài |
| `Khoa Match Systems` | `GameManager.settings` đặt 3 hiệp, mỗi hiệp 45 giây, đếm 3 giây, nghỉ 8 giây, 100 HP và bật `ResetHealthBetweenRounds`. `UIManager` dùng camera chính và `Tracking/Select`. `MatchAudio` dùng cùng `GameManager` |
| `XR Origin / Camera Offset` | `XROrigin` dùng chế độ `Floor`. Gán `Main Camera`, `LeftHand`, `RightHand` và hai `PunchDetector` cho `PlayerTracking`. `HeightCalibrator` tham chiếu camera, sàn và `Enemy_AI/Anatomy` |
| `Player` và `Enemy_AI` | Mỗi `Fighter` có `FighterBridge` đúng phía, cùng tham chiếu một `GameManager`. Đặt `owner` và `zone` đúng trên từng `HitBox`, bật `Is Trigger`. Đối thủ trở về vị trí ban đầu khi reset |
| Găng người chơi | `Glove` tham chiếu bridge của Player, chỉ nhắm `EnemyHitBox` và dùng `Tracking/LeftHaptic` hoặc `Tracking/RightHaptic` đúng bên. `PunchDetector` dùng `Camera Offset` và camera chính |
| `Enemy_AI / Anatomy` | `EnemyAI` cần hai võ sĩ, `HeadHitBox`, `BodyHitBox` của người chơi và `StrikingGlove`. Găng AI nhắm `PlayerHitBox` và không cần action rung |

Găng dùng `SphereCollider` ở chế độ trigger và `Rigidbody` kinematic, tắt trọng lực. Ngưỡng nhận diện cú đấm trong cảnh là 1,55 m/s để mở, 0,75 m/s để kết thúc, tiến tối thiểu 7,5 cm và thu tay 5,5 cm. Cần thử lại các ngưỡng khi đổi thiết bị.

Trong **Project Settings → Physics → Layer Collision Matrix**, chỉ bật hai cặp sau cho bốn layer giao đấu. Giữ nguyên cấu hình của các layer khác. Kiểm tra `Glove.targetLayers` khớp với từng cặp.

| Găng | Vùng được phép nhận va chạm |
| --- | --- |
| `PlayerGlove` (8) | `EnemyHitBox` (11) |
| `EnemyGlove` (9) | `PlayerHitBox` (10) |

</details>


<details>
<summary><strong>Ghép mô-đun vào cảnh khác và nối sự kiện</strong></summary>

1. Giữ ba thư mục `Duy`, `Phung`, `Khoa` dưới `Assets/VRBoxing` cùng các tệp `.meta`. Giữ namespace của từng phần. Chỉ dùng `DemoBootstrap` và `DemoCombatDriver` trong cảnh demo.
2. Nếu cảnh chưa có hệ thống trận, chọn **VR Boxing → Khoa → Add Match Systems To Current Scene**. Gán `UIManager.viewCamera`, kiểm tra `gameManager` của hai bridge và chọn đúng `side`. HUD được tạo khi chạy. Có thể gán font tiếng Việt vào `UIManager.font`.
3. Các lớp trong cảnh tích hợp đăng ký sự kiện bằng C# khi bật và hủy đăng ký khi tắt. Tránh nối lại cùng hàm qua Inspector. Khi tạm dừng, khóa logic đánh và nhận sát thương qua `CanFight`, giữ theo dõi kính và tay hoạt động.

| Sự kiện [FighterBridge](Assets/VRBoxing/Khoa/Runtime/FighterBridge.cs) | Xử lý |
| --- | --- |
| `resetHealthRequested(float)` | `Fighter.ResetForRound` dọn mã đòn, trạng thái gục và chuỗi đòn. `EnemyAI.ResetForRound` và `PlayerTracking.ResetPreview` đặt lại trạng thái tương ứng |
| `combatEnabledChanged(bool)` | `Fighter` và `EnemyAI` bật hoặc khóa giao đấu khi đếm ngược, nghỉ, tạm dừng hay kết thúc |
| `difficultyChanged(int)` | `EnemyAI.SetDifficulty` nhận 0 cho Dễ, 1 cho Vừa, 2 cho Khó |

Ở cấp trận, [GameManager](Assets/VRBoxing/Khoa/Runtime/GameManager.cs) phát `onMatchStarted`, `onRoundStarted`, `onRoundEnded` và `onMatchFinished`. Đọc `gameManager.Match` để lấy máu, điểm và kết quả. Dùng `StateChanged` để cập nhật giao diện. Nếu báo đòn trong `LateUpdate`, đặt thứ tự chạy nhỏ hơn 1000.

Khi đổi Animator, đối chiếu giá trị `CombatState` với `EnemyAI.State` gồm Idle (0), Guard (1), Windup (2), Strike (3), Recovery (4), KnockedOut (5) và Crouch (6). Chỉ gán `knockoutTrigger` nếu controller có trigger tương ứng. Giữ một nguồn điều khiển vị trí găng và quét va chạm theo chuyển động thực tế của găng.

</details>

<details>
<summary><strong>Những thay đổi khi ghép ba phần của dự án</strong></summary>

| Vấn đề trong bản ghép ban đầu | Cách xử lý trong cảnh tích hợp |
| --- | --- |
| Mã tay cầm tham chiếu OVR, thiếu rig và cấu hình thiết bị | Dùng OpenXR, XR Origin và Input System với hai cấu hình Touch Plus và Oculus Touch. Hủy cú đấm đang mở khi mất tín hiệu theo dõi hoặc khóa giao đấu |
| Hai mô-đun dùng tên và kiểu dữ liệu khác nhau cho cú đấm | Dùng chung `VRBoxing.Duy.Punch` và `VRBoxing.Phung.HitBox`. Găng và võ sĩ đều biết bên ra đòn |
| Chỉ bắt đầu va chạm khi găng đi vào vùng nhận đòn | Kiểm tra cả quãng di chuyển và điểm tiếp xúc giữa các lần cập nhật để giảm bỏ sót cú đấm nhanh |
| Mỗi vùng cơ thể ghi mã đòn độc lập | Dùng chung tập mã ở cấp võ sĩ và dọn khi đặt lại hiệp. Chỉ ghi nhận đòn trúng hợp lệ |
| Đối thủ ban đầu chỉ mô phỏng nhịp tấn công | AI chọn mục tiêu, thủ, chuẩn bị đòn, ra đòn và thu tay. Máy và người chơi dùng cùng quy tắc va chạm, tính điểm và kết thúc trận |
| Hệ thống trận dùng đòn mô phỏng để phát triển độc lập | Kết nối hai võ sĩ qua bridge, đồng bộ thời gian, HP, điểm và kết quả. Giữ cảnh demo riêng để kiểm tra luật trận |

</details>

## Kiểm thử

[GitHub Actions](.github/workflows/arena-checks.yml) chạy kiểm thử luật trận, thể lực, địa chỉ kết nối, SQLite, máy chủ và hai máy khách C#. Sau đó, máy Windows mở gói phát hành để kiểm tra tiêu đề, phiên bản, menu và địa chỉ mặc định. Bước kiểm tra trực tuyến chỉ đọc phản hồi khởi tạo WebSocket, không đăng nhập tài khoản Google. Nếu dịch vụ tạm ngừng, bước này ghi cảnh báo.

Khi đã mở một trong các tệp Start trên Windows, chạy từ thư mục gốc của dự án trong PowerShell với .NET SDK 8.

```powershell
.\Server\.venv\Scripts\python.exe -m unittest discover -s Server -v
dotnet run --project Tools/ArenaTests/ArenaTests.csproj
```

Bộ 16 kiểm thử Python tự mở các máy chủ tạm. Bộ ArenaTests dùng hai máy khách C# kết nối tới máy chủ đang chạy ở cổng 8787. Hãy để hàng chờ khách trống khi chạy thử. Các ca Google dùng phản hồi mô phỏng và khóa thử cục bộ. Cần dùng tài khoản thật để kiểm tra bước đồng ý trong trình duyệt.

| Thử trực tiếp trong Unity | Kết quả mong đợi |
| --- | --- |
| Đấm hụt, hủy động tác F2, đợi hồi, đổi hiệp | Mất đúng thể lực khi tung đòn, không mất khi hủy, hồi đúng ngưỡng và đặt lại hai bên |
| Cho bot Khó đánh liên tục, sau đó tạm dừng | Thể lực bot giảm khi ra đòn, không hồi khi tạm dừng |
| Mở hai cửa sổ, một bên tìm rồi hủy | Không tự ghép với phiên đã hủy. Tìm lại ở cả hai cửa sổ để vào cùng trận |
| Đấm, nghiêng Q/E, đỡ, KO hoặc hết ba hiệp | HP, thể lực và tổng điểm hiển thị đối xứng. Chuông phát một lần khi chuyển hiệp |
| Đóng một cửa sổ giữa trận, về menu rồi đấu AI | Bên còn lại thấy thông báo, bot hoạt động lại, lịch sử cũ được giữ nguyên |
| Thử Google với hai tài khoản và một lần nhập sai mã | Chỉ ghép tài khoản sau khi xác nhận đúng. Đăng xuất xong có thể trở lại hàng chờ khách |

Từ thư mục gốc, dùng **.NET SDK 8** để kiểm tra luật trận và SQLite trong thư mục tạm. Người chỉ chơi bản Windows không cần cài SDK.

```powershell
dotnet run --project Tools/RecordsTests/RecordsTests.csproj
```

Để kiểm tra riêng luật trận trong PowerShell, chạy `.\Tools\Test-Core.ps1`. [Nhật ký kiểm thử lưu trong dự án](Database/Kiem-thu.txt) ghi nhận 24 ca luật trận và 25 ca SQLite đạt trên Linux, cùng 12 ca mô phỏng giao diện. Kết quả đó chưa xác nhận trải nghiệm trên Quest 3 thật.

Trong Editor, chọn cấu hình Windows, chạy **VR Boxing → Integration → Test Integrated Combat** và tìm `INTEGRATION PASS` trong Console. Khi chạy tự động, dùng Unity Editor với `-batchmode -nographics -projectPath <thư_mục_dự_án> -executeMethod VRBoxing.Integration.Editor.IntegratedSmokeChecks.Run`.

<details>
<summary><strong>Danh sách kiểm tra thủ công cho v2.0</strong></summary>

| Tình huống | Kết quả cần kiểm tra |
| --- | --- |
| PC thường và giả lập F2 | Giữ Q, E lần lượt rồi giữ cả hai. Đầu và thân nghiêng đúng bên, chân giữ vị trí. Thả cả hai hoặc giữ đồng thời để về giữa. Thử thêm với WASD, Shift và C |
| Kéo từng găng | Thử bốn hướng chính và bốn hướng chéo cho mỗi tay. Kéo lên, xuống để đổi độ cao và tầm. Camera đứng yên khi kéo. Mỗi lần thả chỉ ra một đòn |
| Hai nút chuột | Đổi thứ tự giữ và thả. Nút nhấn sau nhận chuyển động. Thả cả hai để xoay camera. Nhấn R để đặt lại |
| Hủy thao tác | Giữ Shift khi đang kéo, hoặc nhấn P, thả chuột rồi tiếp tục. Kiểm tra không tự đấm khi trở lại trận hoặc đổi cửa sổ |
| XR trên PC | Khi chưa nhận đủ hai tay cầm, F3 giữ điều khiển bằng chuột. Khi đã nhận đủ, F3 chuyển qua lại giữa hai nguồn |
| Va chạm | Thử đủ 11 vùng, cú hụt, đỡ cao và thấp, đấm khi ngồi, một cú đi qua nhiều vùng và găng chạm chính mình. Chỉ cộng điểm một lần cho đòn hợp lệ |
| Trận đấu | Thử cả ba mức khó. Kiểm tra đếm ngược, AI phản công, chuỗi đòn, nghỉ, hồi máu, tạm dừng, KO, hòa, hết giờ và chơi lại |
| Hồ sơ | Thử tên tiếng Việt, đổi hồ sơ, kết thúc trận bằng KO và bằng điểm, thoát giữa trận rồi mở lại. Đối chiếu lịch sử từng hiệp và bảng xếp hạng |
| Giao diện và âm thanh | Đổi kích thước cửa sổ, tắt âm, chỉnh âm nền, chơi lại và thoát. Kiểm tra HUD, âm báo và thiết lập đã lưu |
| Quest 3 thật | Kiểm tra A/X, bàn phím ảo, độ cao HUD, vị trí và rung đúng tay, mất rồi nhận lại tín hiệu theo dõi, đổi hiệp và đọc ghi SQLite trên thiết bị |

</details>

<details>
<summary><strong>Kiểm tra riêng phần điều phối trận của Khoa</strong></summary>

Mở **VR Boxing → Khoa → Open Demo Scene** để dùng [KhoaDemo](Assets/VRBoxing/Khoa/Scenes/KhoaDemo.unity). Cảnh này dùng đòn mô phỏng, mỗi hiệp 30 giây, nghỉ 5 giây và giữ máu giữa các hiệp. Tại độ khó Vừa, một lần đánh đối thủ trừ 12 HP và cộng 10 điểm. Một lần bị đánh trừ 10 HP và cộng 10 điểm cho đối thủ.

Thử tạm dừng 5 giây để kiểm tra thời gian, máu và điểm giữ nguyên. Thử cả hai bên cùng gục, hết giờ bằng điểm, chơi lại và về menu nhiều lần. Kiểm tra HUD và âm báo chỉ xuất hiện một lần. Chọn **VR Boxing → Khoa → Build Windows Demo** để xuất riêng cảnh này.

</details>

<details>
<summary><strong>Ghi chú từ các lần kiểm tra tích hợp trước đây</strong></summary>

Nhóm đã ghi nhận các lần kiểm tra va chạm, chống tính đòn trùng, đỡ, tạm dừng, đặt lại hiệp và AI đánh trúng trong Play Mode. Thiết bị Touch Plus mô phỏng được dùng để kiểm tra liên kết tín hiệu tay trái, tay phải và chọn menu. Các bước này vẫn cần được kiểm tra lại trên phần cứng thật.

Trong một lần đóng gói Android trước đây, Gradle báo `Unable to establish loopback connection` khi chạy từ Unity ở chế độ nền. Nhóm đã chạy Gradle trên dự án Android do Unity xuất, với `jdk.net.unixdomain.tmpdir` trỏ đến một đường dẫn tạm ngắn. Bản APK thử nghiệm đó dùng ARM64 và chữ ký debug. Để thử mã nguồn v2.0, hãy tạo APK từ phiên bản này theo [hướng dẫn Quest 3](#quest-3-và-openxr).

</details>

## Video demo phiên bản trước
https://youtu.be/eiswt6RK0b8

## Nhật ký thay đổi

### v3.0 · PvP trực tuyến, Google và thể lực

**Chơi trên Windows x64** bằng cách tải `Ximi-VR-Boxing-v3.0-Windows-x64.zip`, giải nén toàn bộ rồi mở `Ximi-VR-Boxing.exe`. Mỗi máy chọn **PVP / GOOGLE → ĐĂNG NHẬP GOOGLE**, nhập mã 6 số từ trình duyệt, bấm **XÁC NHẬN → TÌM TRẬN • GOOGLE**. Hai người dùng hai tài khoản Google khác nhau.

- Kết nối tự động đến Ximi Online trên Render và thử lại khi máy chủ đang khởi động. Người chơi có thể dùng hai mạng Internet khác nhau.
- Ghép trận 1v1, đồng bộ vị trí, đòn đánh, máu, điểm và thể lực. Giữ chế độ tập qua LAN và đấu với AI ngoại tuyến.
- Thêm thanh thể lực cho người chơi và đối thủ. Mỗi loại đòn có chi phí riêng, kể cả khi đấm hụt.
- Đổi tiêu đề cửa sổ và tệp chạy thành Ximi-VR-Boxing. Thêm tùy chọn `-ximi-online` để mở thẳng phòng chờ.
- Tiếp tục dùng dữ liệu SQLite ở thư mục sản phẩm cũ khi chưa có cơ sở dữ liệu mới.

Gói Windows dùng Unity Player và tài nguyên đã đóng gói của v2.0 cùng mã C# biên dịch lại từ v3.0 và thông tin sản phẩm mới. Gói mã nguồn công khai không kèm model và hoạt ảnh gốc. [So sánh v2.0 với v3.0](https://github.com/duy0608/VR-Boxing-Game-on-Meta-Quest/compare/v2.0...v3.0).

### [v2.0 · Điều khiển từng găng và nghiêng né](https://github.com/duy0608/VR-Boxing-Game-on-Meta-Quest/releases/tag/v2.0)

[Bản Windows x64 v2.0 cũ](https://github.com/duy0608/VR-Boxing-Game-on-Meta-Quest/releases/download/v2.0/Ximi-VR-Boxing-v2.0-Windows-x64.zip) chỉ có chế độ đấu với máy.

- Điều khiển trực tiếp từng găng bằng nút chuột cùng bên. Kéo đa hướng, thay đổi độ cao và tầm theo chiều dọc, rồi thả để đấm. Mỗi tay ghi nhớ tầm riêng trong hiệp.
- Rê chuột tự do để nhìn quanh. Khi kéo găng, góc nhìn được giữ ổn định. Bỏ bước chọn thiết bị bằng phím số, Tab và chỉnh tầm bằng con lăn.
- Thêm Q/E để nghiêng né trong cả hai chế độ trên PC. Có thể hủy đòn bằng Shift, đặt lại bằng R và chuyển nguồn điều khiển tay bằng F3 khi có XR.
- Giữ hồ sơ, lịch sử và bảng xếp hạng SQLite của v1.0. [So sánh mã nguồn hai phiên bản](https://github.com/duy0608/VR-Boxing-Game-on-Meta-Quest/compare/v1.0...v2.0).

### [v1.0 · Đấu với máy và lưu kết quả](https://github.com/duy0608/VR-Boxing-Game-on-Meta-Quest/releases/tag/v1.0)

- Đấu ba hiệp với ba mức độ khó, tính sát thương theo vùng và xác định kết quả bằng điểm hoặc KO.
- Lưu hồ sơ, kết quả từng hiệp, lịch sử và bảng xếp hạng trên thiết bị bằng SQLite.
- Phiên bản này dùng F2 để giả lập VR. Phím 1 chọn kính, 2 chọn tay trái, 3 chọn tay phải và Tab chuyển lần lượt giữa các thiết bị.

## Nguồn tài nguyên

- Mẫu găng **Boxing gloves for 3D printing** của **ule71** được tách thành hai tay, bỏ phần đỡ in 3D, giảm số đa giác, chỉnh trục, tỷ lệ và màu. Xem [nguồn và giấy phép CC BY 4.0](Assets/VRBoxing/Integration/Models/Resources/VRBoxingModels/BoxingGlove-Credits.txt).
- Nhân vật và hoạt ảnh dùng tài nguyên [Mixamo](https://www.mixamo.com/). Nhóm giữ các tệp FBX gốc ngoài kho mã công khai.
