# User API

Project: `JoyleeBook.UserService.Api`; database/login: `UserDb` / `joyleebook_user`; local port: 5109; Compose service `user`, cluster Gateway `user`. Chuẩn bị database bằng `docker compose up -d --build sqlserver`, sau đó cấu hình local và chạy bằng dotnet/IDE theo [README](../../README.md#local).

User API sở hữu xem/sửa hồ sơ cá nhân, tách khỏi Authentication. Authentication vẫn sở hữu tài khoản, mật khẩu, role, JWT, thu hồi token, đăng ký tác giả (`POST /api/auth/me/become-author`, vì đổi role phải cấp lại token), email đăng nhập và thông tin tài khoản như ngày tạo, thời điểm đồng ý điều khoản tác giả (`GET /api/auth/me/account`, `PUT /api/auth/me/email`). User API gọi hai endpoint này thay người dùng. Thống kê đọc thuộc Library (`GET /api/library/stats`).

## Cấu hình

- `ConnectionStrings:Database`: UserDb.
- `GatewayTrust:Key`: cùng giá trị với Gateway (`GATEWAY_TRUST_KEY`), ít nhất 32 UTF-8 byte.
- `Authentication:BaseUrl`: mặc định `http://localhost:5101/`; Compose đặt `http://authentication:8080/`.

Local: chép `appsettings.Local.example.json` sang file ignored `appsettings.Local.json` nếu chưa có, thay placeholder. Thiếu khóa hoặc khóa quá ngắn thì service không khởi động. Không lưu secret trong tracked configuration.

## Endpoints qua Gateway

- `GET /api/profiles/health`: public; 503 khi mất database.
- `GET /api/profiles/me`: đăng nhập; trả `ProfileResponse` `{ id, username, role, displayName, bio, avatarUrl, updatedAtUtc, account }` với `account = { email, createdAtUtc, authorTermsVersion, authorTermsAcceptedAtUtc, pendingEmail }` lấy từ Authentication (`email` là email đã xác minh). `username` và `role` lấy từ token hiện tại; người dùng chưa lưu hồ sơ nhận các trường trống và `updatedAtUtc = null`, không có bản ghi nào được tạo. `account = null` khi Authentication không phản hồi; Authentication trả 401 thì endpoint trả 401.
- `PUT /api/profiles/me`: body `{ displayName, bio, avatarUrl, email, currentPassword }` (tối đa 64/500/500/256; avatar phải là URL HTTPS tuyệt đối; email hợp lệ). Giá trị rỗng của các trường hồ sơ được lưu là null. `email`: null = giữ nguyên, chuỗi rỗng = xóa ngay, giá trị khác = gửi liên kết xác minh tới email đó (email hiện tại chỉ đổi sau khi xác minh, `account.pendingEmail` cho biết email đang chờ). Đổi hoặc xóa email bắt buộc `currentPassword` (chỉ chuyển tiếp cho Authentication, không lưu). User API gọi `PUT /api/auth/me/email` **trước** khi lưu hồ sơ; lỗi `400` (`Profile.InvalidPassword`, `Profile.PasswordNotSet`, `Profile.InvalidEmail`), `409` (email đã dùng), `429` (`Profile.EmailVerificationTooSoon`, `Profile.PasswordAttemptsExceeded`), `401` hoặc `503` (không gửi được email/Authentication lỗi) được trả nguyên và hồ sơ không bị lưu.

Lỗi nghiệp vụ trả ProblemDetails có `errorCode`; validation DTO trả ValidationProblemDetails.

## Luồng dữ liệu

- GET chỉ đọc. Bản ghi `UserProfiles` (khóa `UserId` = `X-User-Id`) được chèn ở lần `PUT` đầu tiên với đầy đủ giá trị; request đồng thời trùng khóa chuyển sang cập nhật bản ghi đã có. UserDb không lưu username/role. UserDb không lưu email (cột cũ bị drop bởi `RemoveEmailFromUserProfiles`). User API chuyển tiếp nguyên header `Authorization` mà Gateway giữ lại khi gọi Authentication; Authentication tự xác thực JWT. Dữ liệu hồ sơ cũ của Authentication không được chuyển sang.

## Danh tính

Gateway xác thực JWT, xóa header `X-User-*`/`X-Gateway-Key` do caller gửi, rồi gắn `X-Gateway-Key` (cluster `user` có metadata `ForwardGatewayTrust`), `X-User-Id`, `X-User-Role` và `X-User-Name`. Service kiểm tra khóa bằng constant-time comparison trước khi tạo claims; request không có khóa hoặc thiếu một trong ba header danh tính bị 401 ProblemDetails.

## Cấu trúc

Controller → Service → Repository → `UserDbContext`; `AuthAccountClient` gọi Authentication. Migrations nằm trong `Data/Migrations` (`InitialUserProfiles`, `RemoveEmailFromUserProfiles`). Health: `/health/live` không phụ thuộc SQL, `/health/ready` kiểm tra database. Swagger Development qua `/docs/user/swagger/index.html`.
