# Kiểm định và ghép VR Boxing

Đã rà soát toàn bộ tám tệp C# trong hai thư mục nộp, ba tệp `.meta` của Phụng và cấu hình dự án Khoa. Hai thư mục `duy` và `phụng` được giữ làm bản đối chiếu. Cảnh `BoxingIntegrated` dùng mã đã ghép trong `Assets/VRBoxing/Duy`, `Assets/VRBoxing/Phung` và hệ thống trận đấu của Khoa.

## Phần Duy

| Hạng mục | Bằng chứng trong bản nộp | Thiếu sót | Bản đã ghép |
| --- | --- | --- | --- |
| Rig và tay cầm | `duy/Glove.cs:8–17`, `duy/HeightCalibrator.cs:4–15` tham chiếu `OVRCameraRig` và `OVRInput` | Chỉ có script. Không có scene, prefab rig/găng, SDK, action asset hoặc cấu hình Android/OpenXR | `XR Origin` có `XROrigin` của Core Utils, camera và hai anchor. `PlayerTracking` đọc `BoxingTracking.inputactions` với Touch Plus và Oculus Touch. Chế độ PC mô phỏng chuyển động găng, đi qua cùng bộ nhận diện và va chạm |
| Vận tốc và lọc | `Glove.cs:34–37` đổi vận tốc tay từ tracking space sang world. `PunchDetector.cs:10–16,37–65` có ngưỡng vào/ra, hướng trước mặt và giới hạn thời gian | Thiếu kiểm tra tracking, lọc nhiễu, quãng đường tiến tối thiểu và bắt buộc rút tay sau cú đấm. Chuyển động kéo dài có thể cấp ID mới ngay khi timeout | Lấy chênh lệch pose trong tracking space, lọc theo thời gian, loại mẫu nhảy, yêu cầu quãng tiến và rút tay. Hủy cú đang mở khi mất tracking hoặc `CanFight` tắt |
| Hợp đồng `Punch` | `duy/Punch.cs:6–16` có `Id` kiểu `int`, `Side`, `Speed`, `Damage`; ID tăng chung cho hai găng | Tên/kiểu lệch hợp đồng bắt buộc và lệch chữ thường trong bản Phụng. Thiếu nguồn găng và phía ra đòn để rung và chống tự đánh | `VRBoxing.Duy.Punch` có `Guid PunchId`, `Hand`, `Speed`, `BaseDamage`, `Attacker`, `SourceGlove` và trạng thái còn hiệu lực |
| Va chạm | `duy/Glove.cs:42–52` gửi đòn ở `OnTriggerEnter` | Có thể hụt khi chạm trước lúc cú đấm mở hoặc khi găng đi qua mục tiêu giữa hai bước vật lý. `duy/HitBox.cs` là stub trùng tên với bản thật | Dùng sweep hình cầu giữa hai mẫu và kiểm tra overlap ở hai đầu. Sắp theo khoảng cách va chạm, lọc đúng `LayerMask` và dùng `VRBoxing.Phung.HitBox` |
| Rung | `duy/Glove.cs:55–69` có `Vibrate`, bật/tắt rung bằng OVR | Phụng chưa gọi hàm này. Tên hàm lệch giao ước, chưa có binding OpenXR hoặc phép đo trên kính | `Glove.TriggerHaptic` gửi xung qua action của đúng tay, sau khi Phụng xác nhận sát thương. PC bỏ qua rung khi XR chưa chạy |
| Hiệu chỉnh | `duy/HeightCalibrator.cs:24–35` đo cao độ mắt, gọi recenter OVR | Thiếu rig để chạy thử, thiếu giới hạn giá trị hợp lệ và kết nối với chiều cao đối thủ | Nút B khi ngoài giao đấu đo cao độ mắt và điều chỉnh phần thân/đầu đối thủ trong giới hạn. Camera và vị trí tracking giữ theo thiết bị |

## Phần Phụng

| Hạng mục | Bằng chứng trong bản nộp | Thiếu sót | Bản đã ghép |
| --- | --- | --- | --- |
| Đầu/thân | `phụng/HitBox.cs:6–8,19–24` có `isHead` và `damageMultiplier` | Không có collider hoặc scene đã gán hệ số. `punch.punchID` và `punch.damage` không biên dịch với `Punch` của Duy | Cả hai võ sĩ có `HeadHitBox` và `BodyHitBox`. Đầu ×1,4, ngực ×1, bụng ×0,9. Xem đủ 11 vùng trong README. Dùng `OnHit(Punch)` thống nhất |
| Chống tính lặp | `HitBox.cs:10–17` có `HashSet<string>` riêng từng HitBox | Cùng ID vẫn có thể tính hai lần qua đầu và thân. ID bị lưu trước khi xác nhận owner/sát thương. Không có reset | `Fighter` giữ một `HashSet<Guid>` dùng chung cho mọi vùng và chỉ ghi khi đòn có sát thương hợp lệ. ID hết hiệu lực khi detector/AI kết thúc cú. Dọn bộ nhớ khi reset |
| Máu, đỡ, né | `phụng/Fighter.cs:20–40` giảm 50% khi đỡ và đánh dấu gục | Cờ đỡ chưa nối input. Né chưa thực hiện. Sự kiện máu chạy trước khi chặn máu âm. Chưa có reset combo, vị trí và animation | Hai vai dùng chung `Fighter` và phân biệt bằng `FighterBridge.side`. Đỡ giảm một nửa sát thương. Né bằng cách di chuyển hitbox khỏi quỹ đạo đã chốt. Chặn máu về 0 trước khi báo. Reset combo, guard, KO và animator nếu được gán |
| AI | `phụng/EnemyAI.cs:5–26` có chu kỳ và dừng khi gục | Chỉ ghi log. Chưa có đòn va chạm, guard, windup, recovery hoặc ba cấu hình độ khó | Máy trạng thái `Idle → Guard → Windup → Strike → Recovery`, thêm `KnockedOut`. AI chốt vị trí mục tiêu lúc windup và dùng cùng đường va chạm với găng người chơi |
| Haptics | `phụng/HitBox.cs:27–28` để TODO | Chưa có đường gọi rung và chưa phân biệt đòn đã được chấp nhận | `HitBox.OnHit` gọi `SourceGlove.TriggerHaptic` sau khi `Fighter.TryApplyHit` thành công. Cú đấm AI không có tay cầm để rung |
| Bridge và HUD | `phụng/Fighter.cs:11–13,34,48` có sự kiện riêng | Chưa gọi `ReportHitReceived`, chưa bắt các sự kiện bridge và chưa kiểm tra `CanFight` | Võ sĩ đăng ký hai sự kiện reset/giao đấu. AI đăng ký cả độ khó. Chỉ Khoa xử lý điểm, hiệp, HUD và kết quả trận. Tạm dừng giữ các đối tượng XR hoạt động |

## Quyết định tích hợp

- Điểm và sát thương tính theo 11 vùng trong HitBox.cs. Xem bảng trong README. Đỡ trúng găng hoặc cẳng tay giảm thêm 50% trước khi làm tròn.
- Cảnh ghép dùng 3 hiệp × 45 giây và nghỉ 8 giây. Bật `ResetHealthBetweenRounds` theo yêu cầu reset giữa hiệp. Máu và trạng thái võ sĩ được reset trước khi đếm ngược hiệp mới. Điểm tổng giữ nguyên. Cảnh demo Khoa dùng mặc định giữ máu giữa hiệp.
- Người chơi VR giữ vị trí thực tế của kính. Reset hiệp đặt lại găng mô phỏng, trạng thái đấu và combo. Đối thủ trở về vị trí xuất phát và giữ hiệu chỉnh chiều cao.
- Mô hình hiện dùng hình khối. Đòn AI có chuyển động găng bằng mã. Có trường `Animator` và trigger KO để gắn tài nguyên của Phụng khi bàn giao.
- OpenXR được dùng thay API OVR trong mã ghép vì bản nộp chưa kèm Meta XR SDK hoặc prefab OVR. Mã bàn giao được giữ nguyên để đối chiếu.

| Độ khó AI | Chờ trước guard | Guard | Báo đòn | Sát thương gốc | Điểm nhắm |
| --- | --- | --- | --- | --- | --- |
| Easy | 2,8 s | 0,30 s | 0,80 s | 9 | Thân |
| Normal | 2,0 s | 0,45 s | 0,55 s | 13 | Luân phiên đầu và thân |
| Hard | 1,55 s | 0,55 s | 0,38 s | 17 | Luân phiên đầu và thân |

## Nội dung gửi lại cho nhóm

### Gửi Duy

- Bổ sung bản xác nhận chạy trên Quest 3, gồm tracking hai tay, đúng bên trái/phải và rung đúng tay sau một đòn trúng.
- Đo lại ngưỡng vận tốc, quãng tiến và rút tay với đấm thẳng, vung tay, đỡ, mất tracking và reacquire. Gửi thông số đã thử cùng kết quả.
- Bàn giao model/prefab găng và ghi rõ pose offset, tỷ lệ theo mét, phiên bản gói XR. Giữ các trường `PunchId`, `Hand`, `Speed`, `BaseDamage` của bản ghép.

### Gửi Phụng

- Bàn giao model và Animator Controller của đối thủ, clip guard, windup, strike, recovery và KO. Ghi rõ trigger KO và tham số `CombatState` nếu dùng controller mới.
- Xác nhận HeadHitBox và BodyHitBox dùng chung sổ GUID của võ sĩ. Mỗi đòn hợp lệ chỉ báo một lần qua `FighterBridge.ReportHitReceived`.
- Thử cả ba độ khó, đỡ, né, KO và đổi hiệp trên kính. Chốt hệ số sát thương và điểm cùng Khoa. Giữ tracking hoạt động khi `CanFight` tắt.

Xem [hướng dẫn cấu hình và kiểm tra](CAI-DAT-CANH-TICH-HOP.md) để mở cảnh, kiểm tra Inspector và xuất bản chạy.
