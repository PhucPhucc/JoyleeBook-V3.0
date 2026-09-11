# JoyleeBook.Authentication.Api

Tài khoản, đăng nhập, hồ sơ và vai trò là phạm vi nghiệp vụ dự kiến của service. Hiện API chỉ có health check và Swagger; chưa có controller nghiệp vụ, entity, DbSet hoặc migration.

[Hướng dẫn toàn hệ thống](../../README.md) · [Test tương ứng](../../tests/JoyleeBook.Authentication.Tests/README.md) · [SQL Server](../../infrastructure/sqlserver/README.md)

## Service hoạt động như thế nào

1. Program.cs đăng ký controller, EF Core SQL Server, AuthenticationDbContext, database health check và Swagger v1.
2. Gateway nhận /api/auth, /api/users cùng đường dẫn con, giữ nguyên path khi chuyển tới API.
3. GET /api/auth/health gọi HealthCheckService với tag ready. DatabaseHealthCheck dùng Database.CanConnectAsync trên AuthenticationDbContext.
4. Kết nối được thì HTTP 200 với `{"service":"Authentication","status":"Healthy"}`; thất bại trả HTTP 503 và status Unhealthy, không trả exception/connection string.
5. Probe /health/live chỉ kiểm tra tiến trình; /health/ready kiểm tra SQL, trả 200 hoặc 503. Hai probe không nằm trong Swagger và không được route qua gateway.

Database sở hữu: **AuthenticationDb**; login local: **joyleebook_authentication**; biến mật khẩu Compose: **AUTHENTICATION_DB_PASSWORD**. Không dùng sa hoặc database của service khác. Cổng local **5101**, container **8080**, DNS Compose **authentication**. Dữ liệu cần từ service khác phải đi qua HTTP/API, không join xuyên database.

## Cấu trúc code

- Controllers/HealthController.cs: hợp đồng HTTP health hiện tại.
- HealthChecks/DatabaseHealthCheck.cs: kiểm tra khả năng kết nối SQL, trả thông báo chung khi lỗi.
- Data/AuthenticationDbContext.cs: DbContext trống; Data/Configurations và Data/Migrations dành cho mapping/migration sau này.
- Services/Interfaces, Services, DTOs/Authentication, Entities: nơi mở rộng nghiệp vụ theo yêu cầu, hiện giữ folder bằng .gitkeep.
- appsettings*.json: cấu hình không bí mật; Properties/launchSettings.json: profile http Development.
- Dockerfile: publish Release bằng SDK 8, chạy ASP.NET Runtime 8 với user app.

## Chạy local để code/debug

Các lệnh ở mục này chạy tại **thư mục chứa README này**: `services/JoyleeBook.Authentication.Api`. Nếu đang ở gốc solution: `cd services/JoyleeBook.Authentication.Api`.

Trước hết tạo .env ở gốc solution theo [chuẩn bị](../../README.md#setup), rồi chạy SQL trong subshell; terminal vẫn ở thư mục API:

```bash
(cd ../.. && docker compose up -d sqlserver && docker compose run --rm sql-init)
printf 'Nhập AUTHENTICATION_DB_PASSWORD trong .env (không hiển thị): '
read -r -s joyleebook_db_password
printf '\n'
dotnet user-secrets set 'ConnectionStrings:Database' "Server=localhost,14333;Database=AuthenticationDb;User Id=joyleebook_authentication;Password=$joyleebook_db_password;Encrypt=True;TrustServerCertificate=True;Connect Timeout=3"
unset joyleebook_db_password
dotnet restore
dotnet watch run --launch-profile http
```

UserSecretsId đã có trong csproj. .env chỉ được Compose đọc; API local không tự đọc file đó. Trong IDE chọn project/profile http và đặt breakpoint ở HealthController.Get. Ctrl+C dừng watch. Không cần khởi động năm API khác để gọi trực tiếp service này.

Terminal khác kiểm tra:

```bash
curl -i http://localhost:5101/health/live
curl -i http://localhost:5101/health/ready
curl -i http://localhost:5101/api/auth/health
curl -i http://localhost:5101/swagger/v1/swagger.json
```

Mở http://localhost:5101/swagger/index.html. Khi đang Development và SQL khỏe, Try it out trả 200. GET /api/auth chưa có nghiệp vụ nên trả 404, không phải lỗi gateway.

## Chạy Docker hoặc cùng gateway

Tại **gốc solution** (từ thư mục project chạy `cd ../..`):

```bash
docker compose up -d --build authentication
docker compose logs --tail=100 authentication sql-init
```

Lệnh tự chạy SQL/sql-init cần thiết nhưng không mở frontend/gateway. Compose gốc không publish cổng API nên localhost:5101 không truy cập container này. Để xem qua gateway, chạy toàn hệ thống:

```bash
docker compose up -d --build
curl -i http://localhost:5081/api/auth/health
```

Swagger gateway: http://localhost:5081/docs/authentication/swagger/index.html. OpenAPI: http://localhost:5081/docs/authentication/swagger/v1/swagger.json. YARP bỏ /docs/authentication, Swagger đọc ./v1/swagger.json và server / để Execute gọi đúng gateway.

Nếu đang code API local nhưng gateway Docker vẫn gọi bản container, làm theo [dev một service cùng toàn hệ thống](../../README.md#hybrid). Không sửa destination container thành localhost:5101: localhost đó không phải máy host.

Sau khi sửa code container, khi dependency đã chạy: `docker compose up -d --build --no-deps authentication`. Chạy lại init không tạo entity/bảng nghiệp vụ.

## Build và test

Tại **thư mục API**:

```bash
dotnet build JoyleeBook.Authentication.Api.csproj -m:1
dotnet test ../../tests/JoyleeBook.Authentication.Tests/JoyleeBook.Authentication.Tests.csproj -m:1
```

Test hạ tầng dùng WebApplicationFactory, chủ động cấu hình SQL không kết nối được; không cần SQL thật. Xem README test để hiểu assertion và cách chạy lọc. Khi thêm nghiệp vụ, bổ sung test cho hành vi tương ứng; kiểm tra Swagger/route và database isolation vẫn giữ đúng.

## Chạy môi trường Production

Từ **thư mục API**, chỉ để kiểm tra cấu hình Production local (SQL dev vẫn phải đang chạy). Nhập toàn bộ connection string local qua stdin; user secrets không tự nạp ở Production:

```bash
printf 'Nhập connection string kiểm tra Production local: '
read -r -s joyleebook_connection
printf '\n'
ConnectionStrings__Database="$joyleebook_connection" DOTNET_ENVIRONMENT=Production ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_URLS=http://localhost:5101 dotnet run -c Release --no-launch-profile
unset joyleebook_connection
```

Dừng watch trước để giải phóng 5101. Kiểm tra health 200, /swagger/index.html và /swagger/v1/swagger.json trả 404. Release không tự bật Production; --no-launch-profile tránh profile http bật Development.

Để build image, tại **gốc solution**:

```bash
docker build -f services/JoyleeBook.Authentication.Api/Dockerfile -t joyleebook-authentication:release-001 .
```

Phát hành thật cần SQL production, bí mật runtime, mạng riêng và gateway; làm theo [quy trình production](../../README.md#production). Không dùng login sa, không mở cổng API trực tiếp ra Internet, không dùng SQL Developer cho production.

## Chẩn đoán nhanh

- Không startup vì thiếu Database: kiểm tra đúng user secrets project/môi trường hoặc biến ConnectionStrings__Database.
- Health 503: kiểm tra SQL, AuthenticationDb, login joyleebook_authentication, mật khẩu, host/port. Host local dùng localhost,14333; container dùng sqlserver,1433.
- Gateway 502 nhưng API local 200: sai chế độ chạy/destination; kiểm tra gateway đang local hay container.
- Swagger 404: kiểm tra URL và môi trường cả API lẫn gateway. Production phải 404.
- Không debug được request từ trang web: gateway có thể đang gọi container thay vì tiến trình local.
