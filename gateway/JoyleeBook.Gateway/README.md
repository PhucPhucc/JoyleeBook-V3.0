# JoyleeBook.Gateway — routing và xác thực

Gateway .NET 8 dùng YARP, CORS, JWT/policy và kiểm tra trạng thái tài khoản/token qua Authentication API. Gateway không truy cập database hoặc chứa nghiệp vụ truyện. Xem [hai luồng chạy](../../README.md).

Team chọn xác thực JWT tập trung tại Gateway; không bổ sung JWT vào từng service nghiệp vụ. Service kiểm tra quyền/ownership trên danh tính được chuyển tiếp. Authentication API hiện vẫn có kiểm tra JWT cho endpoint riêng của nó; thay đổi này không sửa pipeline đó.

## Chạy cùng hệ thống

Demo/test: từ solution root chạy `docker compose up`. Compose đặt destinations thành `http://<service>:8080/`, publish Gateway tại `localhost:5081`.

Phát triển: chuẩn bị SQL bằng `docker compose up -d --build sqlserver`, chạy API bằng dotnet/IDE rồi Gateway:

```bash
[ -f gateway/JoyleeBook.Gateway/appsettings.Local.json ] || cp gateway/JoyleeBook.Gateway/appsettings.Local.example.json gateway/JoyleeBook.Gateway/appsettings.Local.json
dotnet watch --project gateway/JoyleeBook.Gateway run --launch-profile http
```

Trước khi chạy, thay `Jwt:Key` trong file local bằng cùng signing key của Authentication, ít nhất 32 UTF-8 byte. `.env` không được dotnet tự nạp. Gateway không cần connection string SQL.

Cấu hình local mặc định: Authentication 5101, Series 5107, Chapters 5103, Library 5104, Community 5105, Notification 5106. Gateway kiểm tra token qua `Authentication:BaseUrl`, local là `http://localhost:5101/`; Compose đặt `http://authentication:8080/`.

`Frontend:Origin` phải khớp FE, mặc định `http://localhost:5080`. Địa chỉ cluster là địa chỉ Gateway truy cập được; localhost trong container không phải host.

## Route và policy

- `/api/auth` → Authentication; sign-in/sign-up public, sign-out có Authorize tại API.
- `/api/users` → Authentication, Gateway yêu cầu Admin.
- `/api/series` → Series; đọc public, author routes và POST/PUT/DELETE yêu cầu Author/Admin.
- `/api/chapters`, `/api/library`, `/api/comments|reviews|reports`, `/api/notifications` → API tương ứng. Hiện bốn API chỉ có health; route chưa áp policy nghiệp vụ mặc định.

Gateway kiểm tra JWT signature/issuer/audience/lifetime, claims và gọi internal endpoint Authentication để kiểm tra revocation/trạng thái tài khoản. Khi chuyển request, Gateway bỏ các X-User-* do caller gửi và lấy lại danh tính từ claims.

Series hiện tin trực tiếp header nếu bị gọi bỏ qua Gateway. Xác thực tại Gateway không khắc phục được đường vào trực tiếp này; xem [review](../../docs/Project-Review.md).

Routes `/api/story`, `/api/authors`, `/api/categories` và `/docs/story` còn sót, trỏ `localhost:5102`, không có Story API hiện hành. Chúng được liệt kê để dọn, chưa bị xóa trong lần cập nhật tài liệu.

## Kiểm tra

```bash
curl -i http://localhost:5081/health/live
curl -i http://localhost:5081/api/series/health
curl -i http://localhost:5081/docs/series/swagger/v1/swagger.json
curl -i -H 'Origin: http://localhost:5080' http://localhost:5081/api/series/health
```

Gateway live chỉ phản ánh chính Gateway. Health API cần API và SQL hoạt động. Header CORS cho phép đúng origin FE; CORS không thay thế xác thực.

Swagger Development dùng `/docs/<service>/swagger/index.html`, với service authentication, series, chapters, library, community, notification. Proxy bỏ prefix docs của service, giữ JSON tương đối và OpenAPI server `/`. Production không có các route docs.

## Cấu hình và giới hạn

`Program.cs` hiện nạp appsettings.Local.json sau cấu hình mặc định, không giới hạn Development; file này có thể ghi đè biến môi trường. Không đóng gói hoặc triển khai file local. Đây là điểm cần sửa code riêng, không phải hành vi ưu tiên env đã được bảo đảm.

502 thường do API chưa sẵn sàng/destination sai; 503 từ health API thường do SQL; 401/403 cần kiểm tra token/role/ownership. Lệnh rebuild và chuyển chế độ nằm trong [bảo trì](../../README.md#maintenance). Hai luồng đang dùng Development; triển khai Production cần mạng riêng/TLS, secret và xử lý các vấn đề review trước.
