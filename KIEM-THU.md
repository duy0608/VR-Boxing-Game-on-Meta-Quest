# Kiểm tra tính năng lưu kết quả

Xem [nhật ký kiểm tra SQLite và giao diện mô phỏng](Database/Kiem-thu.txt). Các kịch bản gốc dưới đây vẫn dùng được để kiểm tra luật trận.

# Kiểm tra phần của Khoa

## Đã chạy tự động

`Tools/Test-Core.ps1` biên dịch trực tiếp các tệp C# trong `Core` và chạy 24 trường hợp kiểm tra. Kết quả trên môi trường soạn dự án: **24/24 đạt**.

Các nhóm đã kiểm tra: đồng hồ và thời gian dư qua nhiều trạng thái; đếm ngược; hết hiệp; tạm dừng; thắng/thua theo điểm; hòa; KO và cùng KO; chặn kết quả đòn ngoài thời gian giao đấu; đặt lại trận; giữ máu giữa hiệp; dữ liệu không hợp lệ; tràn số điểm.

## Cảnh BoxingIntegrated

Chọn **VR Boxing → Integration → Test Integrated Combat** khi đã khôi phục model. Bài kiểm tra chạy trong Play Mode, gồm cả chạm găng, trừ máu theo vùng, KO, chơi lại, AI và giả lập VR. Lọc Console theo từ khóa `INTEGRATION PASS`.

Để kiểm tra thủ công, bật F2 rồi chuyển giữa 1, 2 và 3. Xác nhận kéo chuột chỉ di chuyển tay đã chọn, giữ phải để xoay, giữ trái để vươn tay. Thử hạ người đỡ, nghiêng né và đặt lại bằng R. Khi trở về chế độ PC, cả hai tay phải hoạt động theo tổ hợp phím PC. Kiểm tra riêng âm nền 0% và tắt toàn bộ âm thanh.

## Các bước kiểm tra thủ công cho demo riêng của Khoa

Đã cài Unity Editor 6000.3.28f1, biên dịch và xuất demo Windows thành công; đã mở bản chạy để kiểm tra menu và đếm ngược. Bảng dưới đây là kịch bản kiểm tra đầy đủ, chưa xác nhận đạt toàn bộ. Chưa thử trên kính.

| Bước | Thao tác | Kết quả mong đợi |
| --- | --- | --- |
| 1 | Mở demo và Play | Không có lỗi Console; menu hiện đầy đủ, chữ tiếng Việt đọc được |
| 2 | Chọn lần lượt dễ, vừa, khó | Lựa chọn được lưu cho trận sắp bắt đầu |
| 3 | Bắt đầu | Đếm 3–2–1, có âm báo; chỉ sau đếm ngược mới nhận đòn |
| 4 | Đấm đối thủ một lần | Máu đối thủ giảm 12; điểm người chơi tăng 10 |
| 5 | Nhận một đòn | Ở độ khó vừa, máu người chơi giảm 10 và điểm đối thủ tăng 10 |
| 6 | Tạm dừng 5 giây rồi tiếp tục | Đồng hồ, máu và điểm không thay đổi khi dừng; tiếp tục đúng thời gian cũ |
| 7 | Chờ hết hiệp | Nghỉ 5 giây, đếm ngược lại; số hiệp tăng; máu và điểm giữ nguyên |
| 8 | Đấm đến khi đối thủ hết máu | Hiện bạn thắng bằng KO, không sang hiệp mới |
| 9 | Nhận đòn đến hết máu | Hiện bạn thua bằng KO |
| 10 | Bấm hai bên cùng gục | Hiện hòa do hai võ sĩ cùng gục |
| 11 | Chờ hết 3 hiệp với điểm khác nhau hoặc bằng nhau | Phía có tổng điểm cao hơn thắng; bằng điểm hòa |
| 12 | Chơi lại và về menu nhiều lần | Máu/điểm/hiệp được đặt lại; không nhân đôi HUD hoặc âm báo |
| 13 | Tắt âm thanh rồi mở lại game | Âm thanh vẫn tắt; bật lại được |
| 14 | Thu nhỏ/phóng to cửa sổ Game | Không mất nút hoặc cắt chữ quan trọng |
| 15 | Chuyển cửa sổ khác khi đang đấu | Trận tạm dừng; không tự đánh tiếp khi quay lại |
| 16 | Build Windows và mở bản build | Menu và luồng trận hoạt động như trong Editor |
| 17 | Bấm THOÁT ở menu chính hoặc THOÁT GAME sau khi nhấn Esc | Bản Windows đóng hẳn; Unity Editor dừng Play Mode |

Sau khi Duy ghép XR và Phụng ghép võ sĩ thật, kiểm tra thêm: bảng ở khoảng cách dễ đọc trong kính, A/X chọn đúng nút, không có hai camera/AudioListener trùng nhau, KO và chơi lại đặt lại võ sĩ thật, AI không đánh trong lúc nghỉ/tạm dừng, không có nút mô phỏng trong cảnh thật. Chưa có kết quả thử trên Meta Quest 3.


## Kiểm tra cảnh boxing tích hợp

Chạy **VR Boxing → Integration → Test Integrated Combat**. Kiểm tra tư thế đỡ, hướng đấm, chống cộng điểm trùng, di chuyển của AI, đầu vào XR tổng hợp, đấm trái khi ngồi, đấm phải khi đứng và KO. Các nút không được gán phải giữ nguyên máu và điểm. Kiểm tra đủ 11 vùng, thử ngồi nhìn xuống đấm trúng bàn chân, đấm hụt, chuỗi đòn liên tiếp và thanh máu về đầy khi chơi lại.

Kiểm tra thêm nhịp thu găng, chuỗi chuột trái và phải, ngắt chuỗi, bảng kết quả sau KO, chơi lại, tạm dừng và AI ở các mức Dễ, Vừa, Khó.
