# Ghép phần trận đấu của Khoa với Duy và Phụng

## Dựng cảnh chung

1. Chép thư mục `Assets/VRBoxing/Khoa` và các tệp `.meta` vào dự án nhóm. Giữ namespace `VRBoxing.Khoa` để không trùng tên với lớp của thành viên khác.
2. Dùng cảnh có XR camera và găng tay do Duy thiết lập. Không dùng `DemoBootstrap` hoặc `DemoCombatDriver` trong cảnh chơi thật.
3. Chọn **VR Boxing → Khoa → Add Match Systems To Current Scene**. Cảnh sẽ có một đối tượng `Khoa Match Systems` chứa `GameManager`, `UIManager`, `MatchAudio` và `AudioSource`.
4. Gán XR camera có tag `MainCamera` vào `UIManager.viewCamera`. Trong cảnh chỉ giữ một `AudioListener` đang bật.
5. Chỉnh số hiệp, thời lượng, nghỉ và máu tối đa trong `GameManager.settings`. Giá trị máu này phải trùng với cấu hình võ sĩ thật.
6. Gắn `FighterBridge` vào võ sĩ người chơi và võ sĩ đối thủ. Gán cùng `GameManager` cho cả hai; chọn `side = Player` hoặc `Enemy` tương ứng.

Không cần liên kết thủ công các nhãn giao diện: `UIManager` dựng toàn bộ UI khi chạy. Có thể gán font hỗ trợ tiếng Việt vào `UIManager.font` nếu muốn thay font mặc định.

## Trách nhiệm dữ liệu

**Phụng giữ quyền tính sát thương và máu thật.** Khoa không tự tính sát thương từ tốc độ tay và không gọi lại `TakeDamage`. Sau khi xử lý va chạm, đỡ đòn, hệ số đầu/thân và chống tính trùng cú đấm, gửi kết quả một lần cho `FighterBridge` của người bị trúng.

Ví dụ đặt trong lớp võ sĩ của Phụng, sau khi đã trừ máu:

```csharp
using UnityEngine;
using VRBoxing.Khoa;

// Trong lớp võ sĩ đang có:
// public FighterBridge matchBridge;
// float health;
// float maxHealth;

// Trước khi nhận hoặc gây sát thương:
// if (!matchBridge.CanFight) return;

// Sau khi đòn đánh hợp lệ đã được xử lý và health đã cập nhật:
// matchBridge.ReportHitReceived(health, maxHealth, attackerPoints: 10);

// Nếu chỉ đồng bộ máu, không cộng điểm:
// matchBridge.ReportHealth(health, maxHealth);
```

`attackerPoints` cộng cho phía đối diện với `FighterBridge.side`. Không gọi cả `ReportHitReceived` lẫn một hàm cộng điểm khác cho cùng một cú đấm. Đòn đỡ hoàn toàn hoặc trượt có thể gửi 0 điểm theo quy tắc nhóm chốt.

Gọi từ `FixedUpdate`, callback va chạm hoặc `Update`. `GameManager` gom kết quả và xét KO trong `LateUpdate`, thứ tự thực thi 1000. Nếu dùng `LateUpdate` để báo đòn, đặt thứ tự thực thi của bộ xử lý đòn nhỏ hơn 1000. Hai kết quả KO cùng một lô sẽ được xét cùng nhau, tránh bên báo trước mặc định thắng.

## Đặt lại võ sĩ khi bắt đầu trận

Ở Inspector của mỗi `FighterBridge`, nối các UnityEvent sau với lớp võ sĩ/AI:

| Sự kiện | Tham số | Hàm cần có ở võ sĩ hoặc AI |
| --- | --- | --- |
| `resetHealthRequested` | `float maxHealth` | Đặt lại máu, vị trí, trạng thái gục, combo và trạng thái hoạt ảnh cho trận mới |
| `combatEnabledChanged` | `bool enabled` | Cho phép hoặc dừng tấn công, nhận sát thương và đếm thời gian AI |
| `difficultyChanged` | `int difficulty` | Đổi độ khó: 0 dễ, 1 vừa, 2 khó |

Ví dụ các hàm công khai trong lớp của Phụng:

```csharp
public void ResetForMatch(float newMaxHealth)
{
    maxHealth = newMaxHealth;
    health = maxHealth;
    // Reset combo, knockedOut, animation, vị trí... theo mã của Phụng.
}

public void SetCombatEnabled(bool value)
{
    canFight = value;
    // Các đồng hồ AI cũng chỉ chạy khi canFight == true.
}

public void SetDifficulty(int value)
{
    // 0 = Easy, 1 = Normal, 2 = Hard.
}
```

Không dùng `SetActive(false)` cho toàn bộ võ sĩ để tạm dừng trận; giữ các phần theo dõi kính và tay hoạt động, chỉ dừng logic giao đấu. Phần Khoa không đổi `Time.timeScale`, vì vậy AI và sát thương phải kiểm tra `CanFight` hoặc cờ `canFight`.

Máu giữ nguyên giữa các hiệp. `resetHealthRequested` chỉ phát khi bắt đầu trận hoặc chơi lại. Nếu nhóm muốn hồi máu giữa hiệp, thống nhất lại luật và cập nhật cả võ sĩ lẫn dữ liệu gửi sang HUD.

## Nối sự kiện ở mức trận

`GameManager` có UnityEvent trong Inspector:

- `onMatchStarted`: đặt lại các dữ liệu bên ngoài trận.
- `onRoundStarted(int round)`: hoạt ảnh hoặc âm thanh mở hiệp.
- `onRoundEnded(int round)`: xử lý kết thúc hiệp.
- `onMatchFinished`: xử lý kết quả trận.

Trong C# có thể đọc `gameManager.Match` để lấy trạng thái, máu, điểm, người thắng và lý do kết thúc. Dùng `StateChanged` để đánh dấu giao diện cần cập nhật; tránh đăng ký nhiều lần mà không hủy đăng ký khi đối tượng bị hủy/tắt.

## Phối hợp với Duy

- Duy đọc tay cầm, nhận diện cú đấm và cung cấp rung phản hồi.
- Phụng quyết định cú đấm có chạm/đỡ/trượt và sát thương cuối cùng; gọi rung của Duy khi xác nhận đòn trúng.
- Sau đó Phụng gửi kết quả qua `FighterBridge`; Khoa cập nhật HUD và kết quả trận.
- XR camera, OpenXR/XR provider, Android Build Support và cấu hình Quest do Duy đưa vào dự án nhóm. Đầu vào menu hiện có là hướng nhìn + A/X dự phòng; nhóm có thể bổ sung tia chọn từ tay cầm theo bộ XR đang sử dụng.
