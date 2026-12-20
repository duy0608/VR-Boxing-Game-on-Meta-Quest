# VR Boxing – Nhóm 10 Ximi

Bản tích hợp bổ sung hồ sơ võ sĩ, tự lưu kết quả, lịch sử từng hiệp và bảng xếp hạng trên thiết bị. Xem [hướng dẫn SQLite](Database/README.md) và [kết quả kiểm thử](Database/Kiem-thu.txt). Tài liệu gốc dưới đây mô tả cả cảnh tích hợp và cảnh demo riêng. Thông số của BoxingIntegrated trong gói này là 3 hiệp, 45 giây mỗi hiệp, đếm ngược 3 giây và nghỉ 8 giây. Máu được đặt lại khi sang hiệp, điểm vẫn cộng dồn.

# Phần của Khoa trong dự án Boxing VR

## Chạy bản VR Boxing tích hợp

- **Windows 64-bit:** Giải nén toàn bộ gói Windows rồi chạy `VRBoxing-Integrated.exe`. WASD để di chuyển, chuột để nhìn và Esc để tạm dừng. Dùng các tổ hợp phím bên dưới khi giao đấu.
- **Unity:** Mở thư mục có `Assets`, `Packages` và `ProjectSettings` bằng Unity `6000.3.28f1`. Nếu nhận mã nguồn đơn lẻ, khôi phục tài nguyên theo mục dưới trước khi mở. Chọn **VR Boxing → Integration → Open Integrated Scene**, sau đó nhấn **Play**. Dùng **Build Integrated Windows** trong cùng menu để tạo bản Windows.
- **GitHub:** Giải nén gói mã nguồn rồi đưa toàn bộ nội dung trong thư mục `Ximi-VR-Boxing` lên kho mã. Giữ các tệp `.meta`. Khi muốn chia sẻ bản chơi ngay, đính kèm ZIP Windows vào một bản phát hành GitHub.

### Điều khiển giao đấu trên Windows

| Phím | Hành động |
| --- | --- |
| F2 | Bật hoặc tắt giả lập VR trên máy tính |
| J / K hoặc chuột trái / phải | Đấm trái / phải theo hướng nhìn khi đứng hoặc ngồi |
| Shift + J / K | Móc ngang trái / phải |
| Shift + J và K cùng lúc | Móc từ dưới lên |
| Shift / C + Shift | Đỡ đứng / đỡ thấp |

Giữ Shift để nâng cả hai găng lên che mặt. Thả Shift để hạ tay. Khi móc, tay còn lại giữ thế thủ và tay đánh tự thu về. C + Shift hạ tư thế thủ, còn đỡ trúng đòn sẽ có nhịp giật lùi nhẹ.

Hitbox bám theo xương và hình dáng của từng võ sĩ, từ đầu đến các ngón chân. Khi giữ C và nhìn xuống, nhân vật hạ thấp hơn để đấm vào chân nếu găng vươn tới. Chạm đúng găng hoặc cẳng tay đang đỡ sẽ giảm sát thương. Đòn lọt qua vùng hở vẫn tính đủ. Tầm đấm phụ thuộc chiều dài tay của avatar.

Giữ **C** để hạ người. Ở tư thế này J/K vẫn đấm theo hướng nhìn. Trong XR, đưa hai tay lên che mặt để đỡ, hạ người để né hoặc đỡ thấp. B dùng để hiệu chuẩn ngoài trận.

### Giả lập VR bằng chuột và bàn phím

Chọn **Bật giả lập VR** trên menu hoặc nhấn **F2** trong trận. Có thể dùng ngay trong bản Windows hoặc khi bấm Play trong Unity. Game tạo ba thiết bị ảo qua Unity Input System. Chế độ này dùng trong trận boxing và không yêu cầu cài thêm XR Interaction Toolkit. Khi nhận kính XR thật, game ưu tiên thiết bị thật.

| Điều khiển | Chức năng trong giả lập |
| --- | --- |
| 1, 2, 3 hoặc Tab | Chọn kính, tay trái, tay phải hoặc chuyển lần lượt |
| Chuột khi chọn kính | Nhìn quanh. Bấm trái hoặc phải để vung tay tương ứng |
| Chuột khi chọn tay | Di chuyển ngang và dọc. Giữ chuột phải rồi rê để xoay cổ tay |
| Con lăn / giữ chuột trái | Chỉnh độ sâu / vươn nhanh tay đang chọn. Thả nút để thu về |
| WASD, Q / E, C | Di chuyển, nghiêng né trái / phải, hạ người |
| J / K, Shift | Vung tay trái / phải theo hướng nhìn, nâng cả hai tay để đỡ |
| R, Esc | Đặt lại hướng nhìn và tư thế tay, tạm dừng |

Thử chọn **2**, đưa găng trái vào ngang mặt đối thủ, giữ chuột trái để đấm rồi thả. Chọn **3** để thử tay phải. Nếu găng vươn hết mà vẫn hụt, bước lại gần bằng W. Bấm **1** để nhìn quanh. Tốc độ, quãng đường và va chạm của găng quyết định cú đấm có được tính hay không. Các tổ hợp móc bằng Shift trong bảng trên áp dụng ở chế độ PC thường.

### Cách chơi

Đưa chấm ngắm vào vùng muốn đấm rồi tiến đến vừa tầm. Đánh luân phiên hai tay để nối đòn. Nếu găng trúng cẳng tay đối thủ, thử đổi góc hoặc hạ tầm ngắm xuống bụng. Mỗi cú chỉ ghi điểm một lần.

- Ở mức Dễ, đối thủ chủ yếu ra đòn đơn. Mức Vừa và Khó có thêm đòn nối đổi tầm và phản công. Sau khi đánh trúng, hãy sẵn sàng đỡ hoặc bước ngang.
- Chuỗi đòn kết thúc sau 1,05 giây không đánh trúng, khi bị chặn hoặc khi nhận đòn không đỡ được. Chuỗi không nhân sát thương.
- Nhấn Esc để xem lại phím điều khiển, tiếp tục, về menu hoặc thoát. Sau KO, bảng kết quả hiện số cú trúng, số lần đỡ và chuỗi dài nhất.
- Menu có nút bật hoặc tắt toàn bộ âm thanh. Dùng − và + để chỉnh nền võ đài từ 0 đến 100%. Hạ nền về 0% vẫn nghe được chuông, bước chân, cú vung tay và tiếng va chạm. Game lưu mức đã chọn.

### Sát thương và thanh máu

Cùng một cú đấm sẽ trừ máu theo vùng găng chạm trước. Mỗi cú chỉ tính một lần, kể cả khi đi qua nhiều vùng. Các mức dưới đây dùng cho cả hai võ sĩ, khi chưa đỡ. Mỗi hiệp bắt đầu với 100 HP theo thiết lập mặc định.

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

Bảng dùng lực đấm bàn phím. Trong XR, lực phụ thuộc vận tốc tay. AI dùng lực theo độ khó. Đỡ bằng găng hoặc cẳng tay giảm một nửa sát thương và điểm trước khi làm tròn về số nguyên gần nhất. Đánh trúng tay, hông hoặc chân không làm AI mất lượt đấm.

Thanh máu có 10 vạch. Phần màu cam cho biết lượng máu vừa mất. Các cú liên tiếp cách nhau dưới 0,45 giây hiện chung một số. Dưới 30% máu, thanh đổi sắc và nhấp nhẹ.

### Tài nguyên Mixamo dùng khi mở mã nguồn

**Model nhân vật mới:** `AImodel.fbx` và `player.fbx` dùng Humanoid rig, texture gốc cùng bộ animation boxing hiện có. Sao chép bộ FBX gốc vào thư mục `model` cạnh project và chạy `python Tools/Install-CharacterModels.py ../model` từ thư mục project để khôi phục hai model và texture. Sau khi Unity import, chạy **VR Boxing → Integration → Open Integrated Scene** rồi Play hoặc **Build Integrated Windows**. Hai model và ảnh texture gốc không đưa lên kho GitHub công khai.

Gói Windows đã tích hợp model và animation. Kho mã lưu cấu hình nhập của Unity. Theo [hướng dẫn của Adobe](https://community.adobe.com/questions-696/mixamo-faq-licensing-royalties-ownership-eula-and-tos-589400), các FBX gốc chỉ dùng trong nhóm dự án và trong bản game đã tích hợp.

1. Với bản mã nguồn tải về, tải nhân vật **X Bot** và các clip tương ứng từ [Mixamo](https://www.mixamo.com/), hoặc lấy bộ FBX nhóm đang dùng. Dùng định dạng **FBX for Unity**.
2. Đặt `X Bot.fbx` vào `Assets/VRBoxing/Integration/Models/Resources/VRBoxingModels/`.
3. Đặt các clip vào `Assets/VRBoxing/Integration/Models/Opponent/` với tên `X Bot@Idle (1).fbx`, `X Bot@Center Block.fbx`, `X Bot@Lead Jab.fbx`, `X Bot@Head Hit.fbx`, `X Bot@Hit To Body.fbx` và `X Bot@Knocked Out.fbx`. Giữ đúng tên để Unity dùng các tệp `.meta` đi kèm. Nếu đã mở Unity trước khi thêm FBX, đóng Editor và chép lại các tệp `.fbx.meta` từ ZIP trước khi mở lại.

**Bản ghép nhóm** có cảnh `BoxingIntegrated`, dùng cùng đường va chạm cho găng mô phỏng trên PC, tay cầm VR và AI. Xem [báo cáo đối chiếu phần Duy và Phụng](BAO-CAO-GHEP-NHOM.md) và [cách mở, cấu hình và xuất bản chạy của cảnh ghép](CAI-DAT-CANH-TICH-HOP.md). Nội dung bên dưới mô tả cảnh demo riêng của Khoa.

Bộ khung Unity cho nhiệm vụ của Nguyễn Trọng Khoa, nhóm 10 ximi. Có quản lý trận đấu, menu chọn độ khó, đếm ngược, hiệp đấu và nghỉ giữa hiệp, giao diện máu và điểm, tạm dừng, kết quả, chơi lại, âm thanh và công cụ build demo Windows.

Demo riêng của Khoa dùng nút bấm để mô phỏng đòn đánh. Cảnh ghép nhóm sử dụng `FighterBridge` với phần găng, sát thương và AI đã nhập vào dự án.

## Mở và thử lần đầu

1. Cài Unity Hub từ [trang tải Unity chính thức](https://unity.com/download). Trong Hub, cài **Unity 6.3 LTS**. Dự án hiện ghi phiên bản `6000.3.28f1`. Windows Mono Build Support đi kèm bộ Editor Windows; không cần chọn thêm module này nếu Hub không liệt kê riêng.
2. Trong Unity Hub chọn **Projects → Add → Add project from disk**. Chọn thư mục **Ximi-VR-Boxing**, là thư mục có `Assets`, `Packages`, `ProjectSettings`. Không chọn thư mục cha `Vr Boxing`.
3. Mở dự án và chờ Unity nhập các tệp, tải gói giao diện lần đầu. Bước này cần mạng.
4. Trong Unity chọn **VR Boxing → Khoa → Open Demo Scene**. Cũng có thể mở `Assets/VRBoxing/Khoa/Scenes/KhoaDemo.unity` bằng cách nhấp đúp.
5. Bấm **Play** ở thanh công cụ trên cùng, chuyển sang tab **Game** và chọn độ khó rồi **BẮT ĐẦU TRẬN**.
6. Đợi đếm ngược. Bấm **ĐẤM ĐỐI THỦ** hoặc **NHẬN MỘT ĐÒN** để thử máu và điểm. Bấm **HAI BÊN CÙNG GỤC** để thử hòa do cùng KO.
7. Nhấn Esc để tạm dừng trên PC. Thử tiếp tục, về menu, thoát và chơi lại sau trận.

Trận demo có 3 hiệp, mỗi hiệp 30 giây, nghỉ 5 giây, đếm ngược 3 giây trước mỗi hiệp. Giá trị mặc định cho cảnh ghép thật là 3 hiệp × 60 giây, nghỉ 15 giây. Có thể chỉnh trong `GameManager.settings` ở Inspector; demo ghi đè thời lượng trong `DemoBootstrap` để thử nhanh.

## Các phần đã có

| Thành phần | Chức năng |
| --- | --- |
| `GameManager` | Bắt đầu, tạm dừng, về menu, chơi lại; gom kết quả đòn đánh theo khung hình; lưu điểm cao nhất |
| `MatchController` | Luật chuyển trạng thái, kiểm tra KO và tính kết quả theo tổng điểm |
| `Round` | Số hiệp, thời lượng và đồng hồ hiệp |
| `UIManager` | Menu, lựa chọn độ khó, HUD máu/điểm/thời gian, nghỉ, kết quả |
| `MatchAudio` | Tiếng đếm ngược, chuông hiệp và kết quả; bật/tắt âm thanh |
| `FighterBridge` | Kết nối dữ liệu võ sĩ của Phụng với phần trận đấu của Khoa |
| `MenuPointerInput` | Chuột trên PC; có đầu vào dự phòng bằng hướng nhìn và nút A/X khi XR đã hoạt động |
| `DemoCombatDriver` | Dữ liệu đòn đánh mô phỏng, chỉ dùng trong cảnh demo |
| `KhoaProjectTools` | Menu mở demo, thêm hệ thống vào cảnh nhóm, build Windows, xuất Unity package |

## Luật trận đang áp dụng

- Chỉ nhận kết quả đòn đánh khi đang giao đấu và không tạm dừng.
- Phụng tính sát thương và giữ máu thật; phần Khoa nhận máu sau xử lý để hiển thị và xét kết thúc trận.
- KO kết thúc trận ngay, không chuyển sang hiệp mới.
- Hai võ sĩ cùng về 0 máu trong cùng một lô cập nhật được tính hòa.
- Hết hiệp cuối, tổng điểm cao hơn thắng; điểm bằng nhau hòa. Không dùng lượng máu còn lại để phá hòa.
- Máu và tổng điểm được giữ giữa các hiệp. Bắt đầu trận mới hoặc chơi lại mới đặt lại máu và điểm.
- Giá trị điểm do phần xử lý đòn đánh gửi vào. Demo đang cộng 10 điểm cho một đòn; đây chưa phải luật chấm điểm boxing thi đấu.
- Mất focus hoặc ứng dụng chuyển nền sẽ tạm dừng. Người chơi phải chọn TIẾP TỤC khi quay lại.

## Đóng gói bản thử trên Windows

Trong Unity chọn **VR Boxing → Khoa → Build Windows Demo**. Khi build thành công, tệp chạy nằm ở `Builds/Windows/VRBoxing-Khoa.exe` và Unity mở thư mục chứa nó. Gửi **cả thư mục Windows**, không gửi riêng tệp `.exe`.

Để đưa mã vào dự án chung, có thể chép `Assets/VRBoxing/Khoa` cùng các tệp `.meta`, hoặc chọn **VR Boxing → Khoa → Export Khoa Unity Package**. Xem [hướng dẫn ghép nhóm](HUONG-DAN-GHEP-NHOM.md).

## Phần cần ghép để chạy trên Meta Quest 3

Dùng cảnh `BoxingIntegrated` và làm theo [hướng dẫn Quest 3](CAI-DAT-CANH-TICH-HOP.md#5-quest-3-và-openxr). Khi XR hoạt động, UI chuyển sang bảng trong không gian. Nhìn vào nút rồi nhấn **A** hoặc **X** để chọn.

Đây chưa phải bản game boxing VR hoàn chỉnh hoặc APK cài trên kính. Cảnh nhóm cần găng tay, va chạm và AI thật thay cho các nút mô phỏng.

## Trạng thái kiểm tra

Đã chạy **24 kiểm tra tự động** cho phần luật trận bằng C# độc lập với Unity. Các trường hợp gồm đồng hồ, chuyển hiệp, tạm dừng, thắng điểm, KO, cùng KO, chơi lại, giữ máu giữa hiệp và dữ liệu không hợp lệ.

Đã cài Unity Editor 6000.3.28f1, biên dịch và xuất demo Windows thành công; đã mở bản chạy để kiểm tra menu và đếm ngược. Chưa thử UI trên kính hoặc xuất APK. Xem [kịch bản kiểm tra trong Unity](KIEM-THU.md) trước khi nộp bài.

Để chạy lại kiểm tra luật trận trên Windows có PowerShell 7:

```powershell
pwsh -File .\Tools\Test-Core.ps1
```

## Nguồn API được đối chiếu

- [Unity 6000.3.0f1](https://unity.com/releases/editor/whats-new/6000.3.0f1)
- [Unity UI uGUI 2.0](https://docs.unity3d.com/Packages/com.unity.ugui@2.0/manual/index.html)
- [Unity XR Input](https://docs.unity.com/en-us/engine/6000.0/manual/input/xr_input)
- [AudioSource PlayOneShot](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/audiosource/playoneshot)
- [PlayerPrefs](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/playerprefs)
- [Application Quit](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/application/quit)
