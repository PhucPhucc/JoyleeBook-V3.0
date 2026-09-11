# JoyleeBook.Gateway — YARP

Gateway net8.0 chuyển tiếp HTTP giữa frontend và sáu API, xử lý CORS và route Swagger Development. Không có database, entity hoặc nghiệp vụ. [README tổng](../../README.md)

## Request đi đâu

Program.cs đăng ký CORS theo Frontend:Origin, nạp ReverseProxy từ cấu hình, mở /health/live và MapReverseProxy.

- /api/auth và /api/users → authentication.
- /api/series, /api/authors và /api/categories → series.
- /api/chapters → chapters.
- /api/library → library.
- /api/comments, /api/reviews và /api/reports → community.
- /api/notifications → notification.

Mỗi pattern có /{**catch-all}, bao phủ cả gốc lẫn con; không bỏ prefix /api. API chưa triển khai path đó trả 404. Gateway không tạo CRUD thay cho service.

appsettings.json có route API và destination localhost:5101–5106. appsettings.Development.json bổ sung /docs/<service>/swagger/{**catch-all}, bỏ /docs/<service> trước khi proxy. Production không nạp file Development nên docs không có route. Mỗi API cũng phải tự tắt Swagger ở Production.

Ví dụ /docs/series/swagger/v1/swagger.json → Series /swagger/v1/swagger.json. JSON server / làm Try it out gọi /api/series/health trên origin gateway. Probe /health/ready của API không được expose; /health/live của gateway chỉ phản ánh chính gateway.

## Chạy local khi sáu API local

Tại **thư mục gateway**, từ gốc solution: `cd gateway/JoyleeBook.Gateway`.

```bash
# Dừng container gateway đang publish 5081, nếu có:
(cd ../.. && docker compose stop gateway)
dotnet restore
dotnet watch run --launch-profile http
```

Profile http: Development, localhost:5081. Khởi động API theo [quy trình local](../../README.md#local). Không cần secret database cho gateway.

```bash
curl -i http://localhost:5081/health/live
curl -i http://localhost:5081/api/series/health
curl -i http://localhost:5081/docs/series/swagger/v1/swagger.json
curl -i -H 'Origin: http://localhost:5080' http://localhost:5081/api/series/health
```

Với API/SQL khỏe, health trả 200; CORS header Access-Control-Allow-Origin phải là http://localhost:5080. Origin khác không nhận header cho phép. CORS không thay thế authentication.

## Chạy gateway Docker

Tại **gốc solution**:

```bash
docker compose up -d --build gateway
docker compose logs --tail=100 gateway
```

Compose tự chạy sáu API, SQL/sql-init cần thiết và override destinations thành http://<service>:8080/. Gateway publish 5081 → 8080. Không dùng destination localhost:5102 cho gateway container để gọi API host; localhost đó là chính container.

Nếu sửa code/cấu hình trong image, khi dependencies đã chạy: `docker compose up -d --build --no-deps gateway`. Nếu chỉ sửa cấu hình Compose, up -d sẽ recreate khi cần; restart không nạp thay đổi environment trong Compose.

## Debug gateway local với API Docker

Để không phải chạy sáu API local, tại gốc solution tự tạo `compose.dev-gateway.yml` (mẫu chưa có sẵn):

```yaml
services:
  authentication:
    ports: ["127.0.0.1:5101:8080"]
  series:
    ports: ["127.0.0.1:5102:8080"]
  chapters:
    ports: ["127.0.0.1:5103:8080"]
  library:
    ports: ["127.0.0.1:5104:8080"]
  community:
    ports: ["127.0.0.1:5105:8080"]
  notification:
    ports: ["127.0.0.1:5106:8080"]
```

Dừng các watch API cũ đang giữ cổng. Tại **gốc solution**:

```bash
docker compose stop gateway
docker compose -f docker-compose.yml -f compose.dev-gateway.yml up -d --build authentication series chapters library community notification
dotnet watch --project gateway/JoyleeBook.Gateway run --launch-profile http
```

Nếu frontend container đã chạy, trình duyệt vẫn gọi localhost:5081 nên dùng được gateway local. Nếu chưa có frontend, mở terminal khác chạy Razor local; đừng chạy compose up frontend lúc debug vì dependency có thể khởi động lại gateway container và chiếm cổng 5081.

Sau khi debug, Ctrl+C gateway local và chạy `docker compose -f docker-compose.yml up -d --build` để trở về full Docker, bỏ các port API của override. Trường hợp chỉ một API local xem [hybrid](../../README.md#hybrid).

## Cấu hình cần biết

- Frontend:Origin / Frontend__Origin: origin trình duyệt được CORS cho phép; mặc định http://localhost:5080.
- ReverseProxy:Clusters:<service>:Destinations:primary:Address: địa chỉ backend mà tiến trình gateway truy cập được.
- Biến môi trường tương đương, ví dụ ReverseProxy__Clusters__series__Destinations__primary__Address.
- Swagger routes chỉ trong appsettings.Development.json; giữ JSON relative và OpenAPI server / bên API.

Không trỏ route Chapters sang /api/series nếu chưa thiết kế ưu tiên route; prefix hiện tại xác định rõ service sở hữu.

## Build, test và production

Tại **thư mục gateway**:

```bash
dotnet build JoyleeBook.Gateway.csproj -m:1
# Dừng watch trước khi kiểm tra Production trên cùng cổng:
DOTNET_ENVIRONMENT=Production ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_URLS=http://localhost:5081 dotnet run -c Release --no-launch-profile
```

Ở terminal khác, xác minh /health/live 200; các /docs/<service>/swagger/index.html và /swagger/v1/swagger.json dưới prefix docs trả 404. /api cần API đích đang chạy để thành công. Chưa có project xUnit riêng cho gateway; smoke đầy đủ chạy thêm gateway Production tạm tại 5181. Smoke cần full Compose, không chạy khi gateway container đang dừng để debug.

Tại **gốc solution**:

```bash
docker build -f gateway/JoyleeBook.Gateway/Dockerfile -t joyleebook-gateway:release-001 .
```

Production dùng destinations mạng riêng, Frontend__Origin bằng origin HTTPS thật và reverse proxy TLS phía trước. Xem [mẫu phát hành](../../README.md#production); không dùng localhost destinations mặc định trong container hoặc bật Development để chữa docs 404.

502 thường là backend không truy cập được; 503 body tên service thường là SQL lỗi ở API; 404 có thể là endpoint chưa triển khai hoặc docs bị tắt. Kiểm tra response/log và môi trường trước khi sửa route.
