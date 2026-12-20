# Lưu kết quả VR Boxing trên thiết bị

Cảnh BoxingIntegrated đã nối với SQLite. Bản Windows dùng thư viện SQLite x64 kèm theo. Cơ sở dữ liệu nằm ở `Application.persistentDataPath/Ximi/VRBoxing_Ximi.db`. Game khởi tạo bảng khi dùng hồ sơ đầu tiên hoặc khi mở bảng xếp hạng. Dữ liệu mới bắt đầu trống. Không dùng file SQLite minh họa của báo cáo cũ làm dữ liệu thật.

## Luồng ghi và đọc

1. Trong menu, người chơi xác nhận tên. Hệ thống loại khoảng trắng thừa và chuẩn hóa Unicode. Khóa hồ sơ không phân biệt hoa thường. Tên gần nhất nằm trong PlayerPrefs để tự chọn khi mở lại. Hồ sơ xuất hiện trên bảng xếp hạng sau khi có trận hoàn tất.
2. Khi bắt đầu trận từ menu, `UIManager.Records.cs` chuyển tên cho `MatchRecorder`. Các bài kiểm tra tích hợp gọi trực tiếp StartMatch mà chưa chọn hồ sơ sẽ không làm thay đổi bảng xếp hạng.
3. Sự kiện `RoundEnded` lưu tạm HP và phần điểm tăng thêm của mỗi người trước khi hồi máu. Ví dụ HUD lần lượt hiển thị 24, 38 và 48 điểm thì mỗi hiệp lưu 24, 14 và 10 điểm.
4. Khi `MatchFinished` phát ra, game lấy kết quả từ MatchController, kể cả trường hợp cùng KO. Thông tin võ sĩ, trận và các hiệp được ghi trong một giao dịch. Nếu lỗi, thao tác ghi được hoàn tác. Nút thử lại dùng cùng mã trận để tránh ghi hai lần. Chỉ có thể thử lại trong lúc bảng kết quả còn mở.
5. Mỗi lần CHƠI LẠI tạo mã trận mới. Về menu giữa trận sẽ hủy phần đang ghi tạm. Mỗi trang lịch sử hoặc bảng xếp hạng hiển thị tối đa 6 mục.

## Các bảng và khung nhìn

| Đối tượng | Dữ liệu |
| --- | --- |
| players | Khóa người chơi và tên hiển thị của lần lưu đầu tiên. |
| matches | Mã trận, mã người chơi, giờ kết thúc theo UTC, độ khó, bên thắng và lý do kết thúc. |
| rounds | Khóa ghép mã trận và số hiệp, điểm ghi riêng từng hiệp, HP cuối hiệp. |
| match_results | Tổng điểm hai bên, số hiệp và kết quả. |
| leaderboard | Mỗi võ sĩ một dòng, số trận, số thắng, số hòa, tỷ lệ thắng và điểm tốt nhất. |

Tỷ lệ thắng bằng số trận thắng chia tổng số trận đã hoàn thành, gồm cả trận hòa. Bảng xếp hạng gộp các mức độ khó trên cùng thiết bị. Điểm cao nhất được tính từ những trận thực sự đã lưu. Kỷ lục chung cũ trong PlayerPrefs không gắn với hồ sơ cụ thể nên được giữ riêng.

`VRBoxing_Ximi.sql` là lược đồ SQLite phiên bản 1 được xuất từ chính lớp MatchDatabase. Chỉ chạy trên CSDL trống nếu muốn làm bài thử riêng. `TruyVan.sql` chứa ba truy vấn chỉ đọc dùng để trình diễn. Bản này lưu cả bên thắng và lý do kết thúc lấy từ game, đồng thời hỗ trợ cấu hình số hiệp của Unity. Vì vậy lược đồ khác bản minh họa cũ.

## Tệp cần xem trong mã nguồn

Các đường dẫn sau nằm dưới `Assets/VRBoxing/Khoa/`.

- `Runtime/GameManager.cs` tạo bộ ghi và kết nối sự kiện trong cảnh.
- `Runtime/UIManager.cs` và `Runtime/UIManager.Records.cs` xây dựng menu, bàn phím trên màn hình, lịch sử, bảng xếp hạng và thông báo lưu.
- `Storage/MatchRecords.cs` quản lý tên, điểm theo hiệp, kết quả và vòng đời từng trận.
- `Storage/MatchDatabase.cs` chứa lược đồ và truy vấn có tham số.
- `Storage/SqliteSession.cs` kết nối SQLite bằng giao diện C trên máy tính và Android SQLiteDatabase khi biên dịch cho Android.

## Kiểm tra lại

Từ thư mục `Ximi-VR-Boxing`, trên máy có .NET SDK 8, dùng lệnh sau để kiểm tra luật trận và SQLite trong thư mục tạm.

```powershell
dotnet run --project Tools/RecordsTests/RecordsTests.csproj
```

Cần kiểm tra trực tiếp trên Windows việc gõ tên có dấu, lưu kết quả sau KO, chơi lại, đổi hồ sơ và mở lại game. Khi xuất bản Quest 3, kiểm tra thêm bàn phím ảo bằng A/X và thao tác đọc ghi trên thiết bị. Gói Windows không cần cài .NET SDK để chơi.
