# Phần thực hiện của Nguyễn Trọng Khoa

## Mục tiêu và phạm vi

Xây dựng phần điều phối trận đấu và giao diện cho game Boxing VR một người chơi trên Meta Quest 3. Hệ thống nhận kết quả va chạm và máu từ phần võ sĩ, điều khiển tiến trình hiệp đấu, hiển thị thông tin và xác định kết quả. Cảnh demo riêng dùng dữ liệu đòn đánh mô phỏng để có thể thử độc lập trước khi ghép nhóm.

## Thiết kế

`MatchController` chứa luật trận bằng C# độc lập với Unity. `Round` quản lý đồng hồ hiệp. `GameManager` kết nối luật trận với vòng cập nhật Unity, sự kiện, điểm cao nhất và dữ liệu đòn đánh. `UIManager` dựng menu và HUD; `MatchAudio` tạo âm báo. `FighterBridge` là điểm kết nối với võ sĩ của Phụng.

Luồng chính là **Menu → Countdown → Fighting → Rest → Countdown** cho hiệp tiếp theo. Hết hiệp cuối hoặc có KO chuyển sang **Finished**. Tạm dừng đóng băng tiến trình nhưng giữ trạng thái hiện tại để tiếp tục. Chơi lại đặt lại máu, điểm, hiệp và kết quả.

Các kết quả đòn đánh được gom trong một lần cập nhật trước khi xét KO để xử lý trường hợp hai bên cùng gục. Kết quả hết thời gian dựa trên tổng điểm; điểm bằng nhau hòa. Máu được giữ giữa các hiệp và đặt lại khi bắt đầu trận mới.

## Chức năng đã lập trình

Menu chọn độ khó; đếm ngược; hiển thị máu, điểm, hiệp và thời gian; nghỉ giữa hiệp; tạm dừng/tiếp tục; kết quả thắng/thua/hòa; chơi lại/về menu; âm báo và tắt âm; lưu điểm cao nhất; dựng UI trong không gian khi XR đang hoạt động; công cụ build Windows và xuất gói mã để ghép nhóm.

## Kết quả kiểm tra và phần còn lại

Đã chạy 24 kiểm tra tự động cho luật trận và tất cả đều đạt. Chưa chạy demo trong Unity Editor, chưa build bản chạy và chưa thử trên Meta Quest 3 vì môi trường soạn chưa có Unity Editor. Các bước kiểm tra giao diện, bản build và kính đã được ghi trong `KIEM-THU.md`.

Phần theo dõi kính/tay và cú đấm thật cần ghép với Duy; dữ liệu sát thương, đỡ đòn, võ sĩ và AI thật cần ghép với Phụng qua `FighterBridge`. Bộ khung hiện tại chưa phải game VR hoàn chỉnh hoặc APK để cài trên kính.
