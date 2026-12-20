# Cấu hình cảnh VR Boxing tích hợp

## 1 Mở cảnh và thử trên máy tính

1. Mở thư mục `Ximi-VR-Boxing` bằng Unity Hub, dùng Unity `6000.3.28f1`.
2. Chờ Unity nhập gói. Trong **File → Build Profiles**, chọn **Windows** khi thử bằng chuột và bàn phím. Chọn **VR Boxing → Integration → Open Integrated Scene**, hoặc mở `Assets/VRBoxing/Integration/BoxingIntegrated.unity`.
3. Bấm **Play**, vào tab **Game**, chọn độ khó và **BẮT ĐẦU TRẬN** bằng chuột. Chờ hết đếm ngược.
4. Dùng **W/A/S/D** để tiến, lùi, đi ngang hoặc đi chéo theo hướng nhìn. Di chuột để xoay camera góc nhìn người thứ nhất. Bấm **J/K** hoặc hai nút chuột để đấm theo hướng nhìn. Giữ **C** để hạ người (vẫn có thể nhắm lên mặt hoặc xuống thân), giữ **Shift** để đỡ. Bấm **Esc** để tạm dừng và trả chuột về menu.
5. Kiểm tra máu/điểm, AI phản công, tạm dừng, đổi hiệp, KO và chơi lại. **THOÁT GAME** dừng Play Mode hoặc đóng bản Windows.

Các đối tượng trong cảnh đã được gán sẵn. **VR Boxing → Integration → Build Integrated Windows** xuất `Builds/Integrated-Windows/VRBoxing-Integrated.exe`. Khi gửi bản Windows, gửi cả thư mục `Integrated-Windows`.

## 2 Cấu trúc Hierarchy

```text
BoxingIntegrated
├─ Arena
│  ├─ Floor
│  └─ Corners and ropes
├─ Khoa Match Systems
│  └─ Boxing UI                        được UIManager dựng khi Play
├─ XR Origin                            XROrigin, PlayerTracking, HeightCalibrator
│  └─ Camera Offset
│     ├─ Main Camera                    Camera, AudioListener, tag MainCamera
│     ├─ LeftHand
│     │  └─ Glove                       Glove, PunchDetector, SphereCollider, Rigidbody
│     └─ RightHand
│        └─ Glove                       Glove, PunchDetector, SphereCollider, Rigidbody
├─ Player                               Fighter, FighterBridge (Player)
│  ├─ HeadHitBox                        HitBox, SphereCollider
│  └─ BodyHitBox                        HitBox, CapsuleCollider
└─ Enemy_AI                             Fighter, FighterBridge (Enemy), EnemyAI
   └─ Anatomy                           điểm gốc cho hiệu chỉnh chiều cao
      ├─ HeadHitBox                     HitBox, SphereCollider, Visual
      ├─ BodyHitBox                     HitBox, CapsuleCollider, Visual
      ├─ StrikingGlove                   Glove, SphereCollider, Rigidbody
      └─ GuardGlove và mô hình chân       hình ảnh
```

Giữ một camera chính và một `AudioListener`. `XR Origin` ở sàn, scale `(1,1,1)`. Hướng `+Z` là hướng đối thủ. Vị trí đối thủ mặc định là `(0,0,0.98)` mét, quay mặt về người chơi. Căn lại khoảng cách sau khi thử tầm với trên kính. Giữ khoảng trống vận động quanh người chơi khi thử đòn.

## 3 Đối chiếu Inspector

| Đối tượng / Component | Trường cần gán | Giá trị trong cảnh ghép |
| --- | --- | --- |
| `Khoa Match Systems / GameManager` | `settings` | 3 hiệp, 45 giây/hiệp, đếm 3 giây, nghỉ 8 giây, 100 máu mỗi bên, bật `ResetHealthBetweenRounds` |
| `Khoa Match Systems / MatchAudio`, `UIManager` | `gameManager`, `viewCamera`, `xrSelectAction` | `GameManager` cùng đối tượng, `XR Origin/Camera Offset/Main Camera`, action `Tracking/Select` |
| `XR Origin / XROrigin` | `Camera`, `Camera Floor Offset GameObject`, `Requested Tracking Origin Mode` | `Main Camera`, `Camera Offset`, `Floor` |
| `XR Origin / PlayerTracking` | `actions`, `head`, `leftAnchor`, `rightAnchor`, `leftPunch`, `rightPunch` | `BoxingTracking.inputactions`, camera, hai anchor tay và `PunchDetector` tương ứng |
| `XR Origin / PlayerTracking` | `player`, `headHitBox`, `bodyHitBox`, `calibrator` | `Player/Fighter`, hai HitBox của Player và `HeightCalibrator` cùng rig |
| `XR Origin / HeightCalibrator` | `head`, `floor`, `opponentAnatomy` | camera, `XR Origin`, `Enemy_AI/Anatomy` |
| Mỗi võ sĩ / `FighterBridge` | `gameManager`, `side` | Cùng `Khoa Match Systems/GameManager`. Player chọn `Player`, Enemy chọn `Enemy` |
| Mỗi võ sĩ / `Fighter` | `matchBridge`, `resetSpawnPose`, `animator`, `knockoutTrigger` | Bridge cùng đối tượng. Bật reset vị trí cho Enemy. Animator và trigger KO để trống cho đến khi có asset phù hợp |
| `HeadHitBox`, `BodyHitBox` / `HitBox` | `owner`, `zone` | Chọn đúng Fighter. HitBox.DamageMultiplier lấy hệ số theo vùng. Đầu ×1,4, ngực ×1, bụng ×0,9. Xem bảng 11 vùng trong README. Collider bật `Is Trigger`. HitBox nằm cùng GameObject với collider |
| Găng người chơi / `Glove` | `side`, `matchBridge`, `targetLayers`, `hapticAction` | Đúng tay, bridge của Player, chỉ `EnemyHitBox`, `Tracking/LeftHaptic` hoặc `Tracking/RightHaptic` |
| Găng người chơi / `PunchDetector` | `glove`, `trackingSpace`, `head` | Găng cùng GameObject, `Camera Offset`, `Main Camera`. Ngưỡng mặc định 1,55 m/s để mở, 0,75 m/s để kết thúc, quãng tiến 7,5 cm, rút tay 5,5 cm |
| `Enemy_AI / EnemyAI` | `aiFighter`, `player`, `playerHead`, `playerBody`, `strikingGlove` | Fighter của hai bên, hai HitBox của Player, găng `StrikingGlove` |
| `StrikingGlove / Glove` | `matchBridge`, `targetLayers`, `hapticAction` | Bridge của Enemy, chỉ `PlayerHitBox`, không gán action rung. AI điều khiển chuyển động trực tiếp |

Mỗi găng có `SphereCollider` trigger và `Rigidbody` kinematic, tắt `Use Gravity`. Không thêm collider vào model trang trí của HitBox/găng nếu model đã có collider riêng ở đối tượng cha. Nếu thay model găng, giữ tâm và bán kính collider tương ứng với găng thật.

### Sự kiện Bridge

Các handler trong cảnh đã đăng ký bằng C# khi component bật. Dùng Inspector để xem đúng đối tượng và đúng phía. Các danh sách sự kiện có thể để trống, tránh nối lại các handler đã đăng ký.

| `FighterBridge` | Listener đã đăng ký | Vai trò |
| --- | --- | --- |
| `resetHealthRequested(float)` | `Fighter.ResetForRound`, `EnemyAI.ResetForRound` hoặc `PlayerTracking.ResetPreview` | Reset máu và trạng thái trước đếm ngược. Hủy đòn cũ, dọn GUID và reset combo |
| `combatEnabledChanged(bool)` | `Fighter.SetCombatEnabled`, `EnemyAI.SetCombatEnabled` | Khóa đánh/nhận đòn, hủy strike khi tạm dừng, nghỉ hoặc hết trận |
| `difficultyChanged(int)` | `EnemyAI.SetDifficulty` | `0 = Easy`, `1 = Normal`, `2 = Hard` |

Khi có Animator, gán controller vào đúng Fighter. Với AI, gán `EnemyAI.animator` và thêm tham số `CombatState` kiểu `Int`. Các giá trị là `Idle = 0`, `Guard = 1`, `Windup = 2`, `Strike = 3`, `Recovery = 4`, `KnockedOut = 5`. `Fighter.knockoutTrigger` chỉ gán nếu controller có trigger tương ứng. Chuyển động `StrikingGlove` hiện do `EnemyAI` điều khiển. Nếu thay bằng animation, giữ thời điểm mở/đóng `Punch` và gọi sweep từ pose thực của găng, tránh hai nguồn cùng ghi transform.

## 4 Layer Collision Matrix

Mở **Edit → Project Settings → Tags and Layers**. Cảnh dùng bốn layer 3D. Tag `MainCamera` dùng cho camera. Giao đấu phân biệt phe bằng layer và `FighterBridge.side`.

| Layer | ID | Chỉ bật va chạm với |
| --- | --- | --- |
| PlayerGlove | 8 | EnemyHitBox |
| EnemyGlove | 9 | PlayerHitBox |
| PlayerHitBox | 10 | EnemyGlove |
| EnemyHitBox | 11 | PlayerGlove |

Trong **Project Settings → Physics → Layer Collision Matrix**, bật hai cặp nêu trên. Tắt các cặp còn lại có một trong bốn layer này, kể cả chính nó, phe mình, găng đối găng và Default. Giữ nguyên các cặp giữa những layer khác. Sphere sweep dùng `Glove.targetLayers` và `QueryTriggerInteraction.Collide`, nên cũng cần đúng mask ở từng găng. `Fighter` kiểm tra cùng phe và cùng trận trước khi xử lý.

## 5 Quest 3 và OpenXR

1. Trong Unity Hub mở **Installs → Unity 6000.3.28f1 → Add modules**. Cài **Android Build Support**, **Android SDK & NDK Tools** và **OpenJDK** nếu các mục này còn thiếu.
2. Trong Unity chọn **File → Build Profiles**, thêm/chuyển sang **Android**. Cảnh khởi động là `BoxingIntegrated`. Menu **VR Boxing → Integration → Configure Quest Android** gán loader OpenXR, bật **Meta Quest Support**, **Meta Quest Touch Plus Controller Profile** và **Oculus Touch Controller Profile**, đồng thời đặt ARM64, IL2CPP, Vulkan và min API 29 trở lên.
3. Mở **Project Settings → XR Plug-in Management → Android**, xác nhận **OpenXR** và **Initialize XR on Startup**. Trong **OpenXR → Android**, kiểm tra hai profile và Meta Quest Support. Kiểm tra Quest 3 nằm trong danh sách thiết bị đích. Trong **Project Validation**, xử lý lỗi còn lại theo cấu hình máy.
4. Kiểm tra **Player → Active Input Handling** dùng **Input System Package (New)**. Trong **Preferences → External Tools** dùng SDK/NDK/JDK đi kèm Unity. Chọn **VR Boxing → Integration → Build Quest APK**. APK xuất tại `Builds/Quest/VRBoxing-Integrated.apk`.
5. Trên Quest 3, bật Developer Mode và cho phép kết nối USB debugging trên kính. Có thể cài bằng **Build and Run** hoặc dùng `adb install -r` với APK, sau đó mở game trong nhóm ứng dụng cài thử của kính. Thử hai găng theo đúng tay, chặn đòn, né, tạm dừng, giữ tracking, đổi hiệp và KO. Đánh trúng một lần và kiểm tra đúng một lần trừ máu, cộng điểm và rung đúng tay.
6. Trên kính, nhìn vào nút và bấm **A/X** để chọn. Khi chưa giao đấu, bấm **B** tay phải để căn cao độ mắt của đối thủ. Thử các ngưỡng tốc độ với đấm thật, vung tay và trường hợp mất tracking. Trong hiệp đấu, đẩy cần analog trái để di chuyển theo hướng nhìn. Camera tiếp tục lấy vị trí và hướng của kính.

Muốn dùng kính trong Editor qua Quest Link, đưa Build Profiles về **Windows**, kết nối Quest Link, chọn Meta Quest Link làm runtime OpenXR của PC rồi chạy **VR Boxing → Integration → Enable Quest Link for Editor and PC**. Sau khi Play, `PlayerTracking` chọn nguồn pose XR khi kính hoạt động. Windows mặc định dùng chuột và bàn phím.

Trên Windows, dùng J/K hoặc chuột trái và phải đấm theo hướng nhìn, Shift để đỡ, Shift + J/K để móc ngang và Shift + J + K để móc lên. Giữ C để hạ người hoặc C + Shift để đỡ thấp.

AI chọn mục tiêu đầu hoặc thân dựa theo tư thế phòng thủ. Cả hai võ sĩ có thể tiến, lùi, bước ngang và hạ người. Điểm và sát thương được tính một lần theo vùng găng tiếp xúc.

## 6 Luồng xử lý và tái kiểm thử

```text
Pose tay → PunchDetector → Punch có GUID → Glove quét va chạm
→ HitBox toàn thân → Fighter kiểm tra CanFight, phe, GUID, guard và sát thương
→ FighterBridge.ReportHitReceived(máu hiện tại, máu tối đa, điểm)
→ GameManager gom theo khung hình → MatchController → UIManager và MatchAudio
```

Khi `HitBox` nhận đòn hợp lệ, nó gọi `TriggerHaptic` của găng nguồn. Tùy chọn reset máu đồng thời đặt lại dữ liệu HUD và võ sĩ lúc chuyển sang đếm ngược của hiệp mới. AI báo sát thương theo cùng đường đi.

`Tools/Test-Core.ps1` chạy kiểm thử luật trận. `VRBoxing.Integration.Editor.IntegratedSmokeChecks.Run` chạy Play Mode bằng Unity `-batchmode -nographics -projectPath ... -executeMethod ...`, tự thoát và in `INTEGRATION PASS`. Cảnh thật được dùng để thử sweep, hai vùng một ID, tự đánh, guard, tạm dừng, reset hiệp, điểm và AI đánh trúng. Cần thử haptics và tracking bằng thiết bị thật.

## 7 Kết quả xác thực bản bàn giao

| Kiểm tra | Kết quả |
| --- | --- |
| Luật trận của Khoa | 24/24 đạt. Cảnh demo cũ tiếp tục dùng mặc định giữ máu giữa các hiệp |
| Cảnh ghép trong Play Mode | Đạt kiểm tra va chạm sweep, dùng chung GUID đầu/thân, lọc tự đánh, hệ số đỡ, điểm, khóa giao đấu khi tạm dừng, reset hiệp và đòn AI Easy báo về HUD |
| Input Touch Plus | Trên thiết bị mô phỏng, pose, trạng thái tracking và haptic của mỗi tay gắn đúng bên. Cả hai nút chọn menu đều được nhận diện |
| Bản Windows | Unity đã xuất `VRBoxing-Integrated.exe` |
| Bản Android | Unity sinh dữ liệu IL2CPP. Gradle đóng gói APK ký debug, ARM64, min SDK 29, target SDK 36. Kiểm tra chữ ký v2 và manifest có Quest 3 (`eureka`) đạt |
| Thiết bị Quest 3 | Cần cài APK lên kính để xác nhận tracking thực, rung, vị trí HUD và hiệu chỉnh ngưỡng cú đấm |

Trong lần build này, Gradle chạy từ tiến trình Unity nền báo `Unable to establish loopback connection`. APK bàn giao được đóng gói thành công bằng Gradle trên dự án Android do Unity tạo, với `jdk.net.unixdomain.tmpdir` trỏ vào thư mục tạm ngắn cho lần chạy. Các tệp build và mã nguồn dùng cùng cảnh tích hợp.

## Tài liệu Unity

- [Quy trình phát triển cho Meta Quest](https://docs.unity3d.com/6000.0/Documentation/Manual/xr-meta-quest-develop.html)
- [Unity OpenXR Input và haptics](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.16/manual/input.html)
- [Meta Quest Support trong OpenXR](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.16/manual/features/metaquest.html)
