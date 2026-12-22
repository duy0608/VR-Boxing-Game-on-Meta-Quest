# Ximi VR Boxing v2.0 · Nhóm 10

[Tải bản Windows v2.0](https://github.com/duy0608/VR-Boxing-Game-on-Meta-Quest/releases/tag/v2.0) · [Nhật ký thay đổi](CHANGELOG.md) · [Kiểm thử](KIEM-THU.md)

Đấu với máy trong 3 hiệp, mỗi hiệp 45 giây và nghỉ 8 giây giữa hai hiệp. Máu hồi khi sang hiệp, điểm được cộng dồn. Nhập tên võ sĩ để lưu kết quả, xem lịch sử từng hiệp và so sánh thành tích trên bảng xếp hạng. Dữ liệu được lưu trên máy bằng [SQLite](Database/README.md).

## Chơi trên Windows 64-bit

Tải `Ximi-VR-Boxing-v2.0-Windows-x64.zip` trong mục **Assets** của bản phát hành. Giải nén toàn bộ rồi mở `VRBoxing-Integrated.exe`. Bạn có thể chơi bằng bàn phím và chuột, không cần kính VR.

Dùng **WASD** để di chuyển, rê chuột để nhìn quanh, giữ **Q/E** để né trái hoặc phải và nhấn **Esc** để tạm dừng. Bật **F2** nếu muốn kéo từng găng bằng chuột.

### Chế độ PC thường khi tắt giả lập

| Phím | Hành động |
| --- | --- |
| F2 | Bật hoặc tắt giả lập VR trên máy tính |
| Giữ Q hoặc E | Nghiêng người né sang trái hoặc phải tại chỗ. Nhả phím để trở về giữa. Có thể kết hợp với C, Shift hoặc WASD. |
| J / K hoặc chuột trái / phải | Đấm trái / phải theo hướng nhìn khi đứng hoặc ngồi |
| Shift + J / K | Móc ngang trái / phải |
| Shift + J và K cùng lúc | Móc từ dưới lên |
| Shift / C + Shift | Đỡ đứng / đỡ thấp |

Giữ Shift để nâng cả hai găng lên che mặt. Thả Shift để hạ tay. Khi móc, tay còn lại giữ thế thủ và tay đánh tự thu về. C + Shift hạ tư thế thủ, còn đỡ trúng đòn sẽ có nhịp giật lùi nhẹ.

Hitbox bám theo xương và hình dáng của từng võ sĩ, từ đầu đến các ngón chân. Khi giữ C và nhìn xuống, nhân vật hạ thấp hơn để đấm vào chân nếu găng vươn tới. Chạm đúng găng hoặc cẳng tay đang đỡ sẽ giảm sát thương. Đòn lọt qua vùng hở vẫn tính đủ. Tầm đấm phụ thuộc chiều dài tay của avatar.

Giữ **C** để hạ người. Ở tư thế này J/K vẫn đấm theo hướng nhìn. Trong XR, đưa hai tay lên che mặt để đỡ, hạ người để né hoặc đỡ thấp. B dùng để hiệu chuẩn ngoài trận.

### Giả lập VR v2.0 trong Unity

Nhấn **F2** ở menu hoặc trong trận để bật giả lập. Vào trận, chờ hết đếm ngược và thao tác trong cửa sổ **Game**. Nhấn **F2** lần nữa để trở về chế độ PC thường. Bản này chạy trong Unity trên PC mà không cần kính hoặc Meta XR Simulator.

| Thao tác | Tác dụng |
| --- | --- |
| Rê chuột khi không giữ nút nào | Nhìn trái, phải, lên hoặc xuống. Hướng tâm ngắm vào vị trí muốn đánh. |
| Giữ chuột trái hoặc phải | Điều khiển găng cùng bên. Camera giữ nguyên góc trong lúc kéo. |
| Kéo theo hướng bất kỳ | Găng bám theo hướng rê chuột, kể cả khi kéo chéo. Kéo ngang chỉ chỉnh hướng sang trái hoặc phải. |
| Kéo lên hoặc xuống | Kéo lên để nâng găng và tăng tầm. Kéo xuống để hạ găng và giảm tầm. Màn hình hiện tay và tầm đang chỉnh theo cm. |
| Thả nút | Đấm theo hướng vừa kéo bằng găng tương ứng. Nhấp nhanh để đấm với tầm hiện tại. |
| W / A / S / D | Tiến, sang trái, lùi, sang phải. |
| ← / → | Xoay ngang bằng bàn phím. |
| Giữ Q / E | Nghiêng né tại chỗ sang trái / phải. Nhả phím để về giữa. Có thể kết hợp với giữ găng, đỡ và hạ người. |
| Giữ Shift / C | Đỡ và hủy thao tác kéo / hạ người né đòn. |
| P hoặc Esc | Tạm dừng hoặc tiếp tục. |
| R | Đặt lại góc nhìn và tầm của cả hai tay. |
| F3 | Đổi giữa chuột và tay cầm khi có phiên XR trên PC. Khi dùng kính thật, hướng nhìn do kính điều khiển. |

Mỗi găng lưu tầm riêng trong hiệp, mặc định 68 cm và có thể chỉnh từ 53 đến 81 cm. Tầm này là giá trị đặt cho găng. Đòn đánh còn phụ thuộc vào tư thế, chiều dài tay và va chạm với đối thủ.

Nếu giữ cả hai nút, rê chuột sẽ chỉnh găng của nút nhấn sau cùng. Thả nút đó để đấm, sau đó bạn có thể chỉnh tiếp găng còn đang giữ. Dùng J/K để đấm nhanh.

**Thử nhanh.** Ở cả chế độ PC thường và giả lập F2, giữ Q rồi đổi sang E. Đầu và thân trên nghiêng lần lượt sang trái, sang phải. Nhả phím để trở về thế đứng ban đầu.

Khi bật F2, rê chuột để nhìn đối thủ. Giữ nút trái, kéo chéo lên phải rồi thả. Giữ nút phải, kéo chéo xuống trái rồi thả. Thử kéo một vòng tròn với từng găng để kiểm tra khả năng đổi hướng. Camera giữ nguyên trong lúc kéo và xoay theo chuột khi thả cả hai nút.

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

## Mở dự án bằng Unity

Bản Windows đã tích hợp nhân vật và hoạt ảnh. Với mã nguồn trên GitHub, hãy khôi phục các tài nguyên bên dưới trước khi mở Unity. Giữ nguyên các tệp `.meta` để Unity nhận đúng tài nguyên trong cảnh.

### Tài nguyên nhân vật

Đặt các tệp `AImodel.fbx` và `player.fbx` của nhóm vào thư mục `model` cạnh thư mục dự án. Từ thư mục chứa `Assets`, chạy `python Tools/Install-CharacterModels.py ../model` để khôi phục hai nhân vật và ảnh màu.

1. Với bản mã nguồn tải về, tải nhân vật **X Bot** và các clip tương ứng từ [Mixamo](https://www.mixamo.com/), hoặc lấy bộ FBX nhóm đang dùng. Dùng định dạng **FBX for Unity**.
2. Đặt `X Bot.fbx` vào `Assets/VRBoxing/Integration/Models/Resources/VRBoxingModels/`.
3. Đặt các clip vào `Assets/VRBoxing/Integration/Models/Opponent/` với tên `X Bot@Idle (1).fbx`, `X Bot@Center Block.fbx`, `X Bot@Lead Jab.fbx`, `X Bot@Head Hit.fbx`, `X Bot@Hit To Body.fbx` và `X Bot@Knocked Out.fbx`. Giữ đúng tên để Unity dùng các tệp `.meta` đi kèm. Nếu đã mở Unity trước khi thêm FBX, đóng Editor và chép lại các tệp `.fbx.meta` từ ZIP trước khi mở lại.

### Chạy và đóng gói

1. Mở thư mục chứa `Assets`, `Packages` và `ProjectSettings` bằng Unity Hub với Unity **6000.3.28f1**.
2. Chọn **File → Build Profiles → Windows**, sau đó chọn **VR Boxing → Integration → Open Integrated Scene**. Cảnh tích hợp nằm tại `Assets/VRBoxing/Integration/BoxingIntegrated.unity`.
3. Nhấn **Play**, bấm vào tab **Game** và thử các thao tác ở trên. Chọn **VR Boxing → Integration → Build Integrated Windows** để tạo bản chạy trên Windows.
