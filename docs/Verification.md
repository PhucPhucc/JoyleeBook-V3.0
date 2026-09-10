# Kết quả triển khai — 10/09/2026

## Đã xác minh

- Solution nhận đủ 14 project net8.0: 8 ứng dụng và 6 project test. Các ứng dụng không tham chiếu project của nhau.
- dotnet restore thành công. dotnet build --no-restore -m:1 thành công, 0 warning và 0 error.
- dotnet test --no-build --no-restore -m:1: 24/24 test đạt. Các dòng log Unhealthy trong test là tình huống database lỗi có chủ đích.
- docker compose config --quiet hợp lệ; build thành công cả 8 image ứng dụng.
- Compose khởi động đủ 9 container thường xuyên; SQL Server healthy, sql-init Exited (0).
- Sáu API trả Healthy qua gateway với database thật. Chạy riêng sáu API local tại 5101–5106 cũng kết nối thành công tới database của mình.
- Sáu login có quyền database riêng và bị từ chối cả năm database còn lại, kiểm tra bằng EXECUTE AS LOGIN và HAS_DBACCESS.
- HTML Razor, api-client.js, Swagger UI HTML và OpenAPI JSON trả 200. JSON chỉ chứa health API tương ứng, server URL /; UI dùng ./v1/swagger.json.
- Kiểm tra các URL API được OpenAPI mô tả qua gateway thành công. CORS cho http://localhost:5080; origin khác không có Access-Control-Allow-Origin.
- Các nhóm route gốc và đường dẫn con chưa triển khai trả 404.
- Swagger API Production trả 404 trong test tích hợp; gateway Production chạy thật tại cổng 5181 trả 404 cho toàn bộ URL Swagger/JSON của sáu service.
- Dừng SQL Server: cả sáu API giữ liveness 200, readiness và health qua gateway trả 503 với thông báo chung.
- Khởi động lại SQL Server, chạy lại sql-init thành công. Extended property kiểm thử trong SeriesDb còn nguyên qua restart/khởi tạo lại, sau đó đã được xóa. Named volume và sáu database được giữ nguyên; không có bảng nghiệp vụ.

## Giới hạn kiểm tra

Phiên không có trình duyệt kết nối (công cụ báo No browser is available). Chưa xác minh bằng hiển thị thực tế việc JavaScript cập nhật sáu trạng thái trên trang, hoặc thao tác bấm Try it out / Execute. Đã kiểm tra HTTP, cấu hình URL tương đối, JSON và CORS hỗ trợ những luồng này.

Kiểm tra tay: mở http://localhost:5080, xác nhận sáu dòng Healthy; mở từng liên kết Swagger, chọn GET health → Try it out → Execute, xác nhận HTTP 200 và tên service đúng.

Các kiểm tra có thể chạy lại theo README.md. File .env local chứa mật khẩu ngẫu nhiên riêng, quyền 600, được loại khỏi Git và build context. Không đưa file này vào commit.
