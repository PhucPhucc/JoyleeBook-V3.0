# Notification API

Project: `JoyleeBook.Notifications.Api`; database/login: `NotificationDb` / `joyleebook_notification`; local port: 5106. Chuẩn bị database bằng `docker compose up -d --build sqlserver`, sau đó cấu hình local và chạy bằng dotnet/IDE theo [README](../../README.md#local).

## Cấu hình Gateway trust

Gateway, Community và Notification dùng chung `GatewayTrust:Key`, ít nhất 32 UTF-8 byte và khác JWT signing key. Docker nhận khóa từ `GATEWAY_TRUST_KEY` trong `.env`; lệnh database-only không cần khóa này. Runtime thiếu khóa hoặc khóa quá ngắn sẽ không khởi động.

Local: chép `appsettings.Local.example.json` sang file ignored `appsettings.Local.json` nếu chưa tồn tại; thay password SQL và khóa. Đặt cùng khóa vào `GatewayTrust:Key` của Gateway và Community local. Không ghi đè các giá trị local đã có hoặc lưu secret trong tracked configuration. Biến môi trường ưu tiên hơn file local; file local Notification chỉ được nạp trong Development.

Gateway xác thực JWT, kiểm tra tài khoản/token với Authentication, xóa các header `X-User-*` và `X-Gateway-Key` do client gửi, rồi chuyển tiếp claims và khóa nội bộ. Notification xác minh khóa bằng constant-time comparison trước khi tạo claims; service tiếp tục kiểm tra role/ownership. Request trực tiếp chỉ có `X-User-*` bị trả 401. Khóa không được trả về response hoặc ghi log.

## Endpoints qua Gateway

- `GET /api/notifications/user/{userId}?page=1&pageSize=20`: đăng nhập; userId phải khớp người gọi, kể cả Admin. Response 200: `{ items, page, pageSize, totalCount }`. Mặc định 20, tối đa 100 mỗi trang; page từ 1; offset vượt giới hạn int cũng trả 400. Thứ tự `CreatedAt DESC`, `Id DESC`; trang rỗng vẫn trả 200 và totalCount.
- `POST /api/notifications`: chỉ Admin; body `{ userId, type, title, message, url? }`; response 201 là NotificationResponse. UserId không được Guid.Empty; type phải là 0/1/2; title/message bắt buộc, không toàn khoảng trắng, tối đa 200/1000 ký tự. `url` tùy chọn, tối đa 500 ký tự và phải là đường dẫn nội bộ bắt đầu bằng `/` (không nhận `//`, dấu `\`, scheme tuyệt đối hoặc ký tự điều khiển). Nội dung và `url` được trim khi lưu. Một request tạo một notification, chưa kiểm tra người nhận tồn tại qua Authentication.
- `PATCH /api/notifications/{notificationId}/seen`: không cần body, chỉ người nhận; response 200 là NotificationResponse. Cập nhật SQL có điều kiện giữ ReadAt/UpdatedAt của lần xem đầu tiên khi gọi lại hoặc gọi đồng thời. CreatedAt không đổi.

## Endpoint nội bộ

- `POST /internal/notifications`: dành cho service khác gọi trực tiếp (hiện là Community khi xử lý report); body và validation giống `POST /api/notifications`, response 201. Xác thực bằng scheme `ServiceKey`: chỉ cần `X-Gateway-Key` khớp `GatewayTrust:Key`, không cần `X-User-*`; header tùy chọn `X-Service-Name` chỉ dùng cho log. Gateway không có route tới `/internal/**` và **không được thêm**, vì Gateway tự gắn khóa này khi proxy tới cluster `notification`.

NotificationResponse gồm `id`, `userId`, `type`, `title`, `message`, `url`, `readAt`, `createdAt`, `updatedAt`. `url` là null khi thông báo không có đích điều hướng. Type là số: System=0, SubmissionStatus=1, Moderation=2. Thời gian response là UTC, ReadAt null nghĩa là chưa xem; ID và timestamps do server cấp.

Thiếu/sai danh tính trả 401; sai role/ownership trả 403; không có notification trả 404; validation trả 400. Service errors trả ProblemDetails có errorCode; DTO validation trả ValidationProblemDetails. Exception chưa xử lý trả lỗi 500 chung, không chứa chi tiết nội bộ.

Health `GET /api/notifications/health` public; `/health/live` độc lập SQL; `/health/ready` và service health trả 503 khi mất database. Swagger Development qua `/docs/notification/swagger/index.html`, JSON `./v1/swagger.json`, OpenAPI server `/`.

## Cấu trúc và kiểm thử

Controller → Service → Repository → NotificationDbContext. DTO và Result/Error thuộc project này, mapping bằng code, không tham chiếu project application khác. Không migrate trong HTTP startup; Development seed thông báo mẫu bằng `Data/NotificationDataSeeder` ([Seed data](../../docs/Seed-Data.md)); chưa có delivery email, SignalR hoặc RabbitMQ.

Ví dụ request nằm trong [file HTTP](JoyleeBook.Notifications.Api.http), chỉ chứa placeholder token. Kiểm thử tự động:

```bash
dotnet test tests/JoyleeBook.Notifications.Api.Tests --no-restore
```

xUnit kiểm tra validation, role/ownership, timestamps/idempotence và authentication/controller trong TestServer với repository giả. Atomic SQL update, phân trang thực tế và Gateway JWT/revocation cần kiểm chứng HTTP với SQL thật; xem [Verification](../../docs/Verification.md).
