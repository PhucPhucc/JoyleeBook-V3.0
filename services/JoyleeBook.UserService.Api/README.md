# User API

Project: `JoyleeBook.UserService.Api`; database/login: `UserDb` / `joyleebook_user`; local port: 5109; Compose service `user`, cluster Gateway `user`. Chuẩn bị database bằng `docker compose up -d --build sqlserver`, sau đó cấu hình local và chạy bằng dotnet/IDE theo [README](../../README.md#local).

User API sở hữu xem/sửa hồ sơ cá nhân, tách khỏi Authentication. Authentication vẫn sở hữu tài khoản, mật khẩu, role, JWT, thu hồi token, đăng ký tác giả (`POST /api/auth/me/become-author`, vì đổi role phải cấp lại token) và thông tin tài khoản như ngày tạo, thời điểm đồng ý điều khoản tác giả (`GET /api/auth/me/account`). Thống kê đọc thuộc Library (`GET /api/library/stats`).

## Cấu hình

- `ConnectionStrings:Database`: UserDb.
- `GatewayTrust:Key`: cùng giá trị với Gateway (`GATEWAY_TRUST_KEY`), ít nhất 32 UTF-8 byte.

Local: chép `appsettings.Local.example.json` sang file ignored `appsettings.Local.json` nếu chưa có, thay placeholder. Thiếu khóa hoặc khóa quá ngắn thì service không khởi động. Không lưu secret trong tracked configuration.

## Endpoints qua Gateway

- `GET /api/profiles/health`: public; 503 khi mất database.
- `GET /api/profiles/me`: đăng nhập; trả `ProfileResponse` `{ id, username, role, displayName, bio, avatarUrl, email, updatedAtUtc }`. `username` và `role` lấy từ token hiện tại; người dùng chưa lưu hồ sơ nhận các trường trống và `updatedAtUtc = null`, không có bản ghi nào được tạo.
- `PUT /api/profiles/me`: body `{ displayName, bio, avatarUrl, email }` (tối đa 64/500/500/256; avatar phải là URL HTTPS tuyệt đối; email hợp lệ). Giá trị rỗng được lưu là null.

Lỗi nghiệp vụ trả ProblemDetails có `errorCode`; validation DTO trả ValidationProblemDetails.

## Luồng dữ liệu

- GET chỉ đọc. Bản ghi `UserProfiles` (khóa `UserId` = `X-User-Id`) được chèn ở lần `PUT` đầu tiên với đầy đủ giá trị; request đồng thời trùng khóa chuyển sang cập nhật bản ghi đã có. UserDb không lưu username/role. User API không gọi API của service khác; dữ liệu hồ sơ cũ của Authentication không được chuyển sang. Khi màn hình cần dữ liệu từ nhiều service (ví dụ thống kê đọc ở Library), frontend gọi từng API qua Gateway.

## Danh tính

Gateway xác thực JWT, xóa header `X-User-*`/`X-Gateway-Key` do caller gửi, rồi gắn `X-Gateway-Key` (cluster `user` có metadata `ForwardGatewayTrust`), `X-User-Id`, `X-User-Role` và `X-User-Name`. Service kiểm tra khóa bằng constant-time comparison trước khi tạo claims; request không có khóa hoặc thiếu một trong ba header danh tính bị 401 ProblemDetails.

## Cấu trúc

Controller → Service → Repository → `UserDbContext`; không có HTTP client tới service khác. Migrations nằm trong `Data/Migrations` (`InitialUserProfiles`). Health: `/health/live` không phụ thuộc SQL, `/health/ready` kiểm tra database. Swagger Development qua `/docs/user/swagger/index.html`.
