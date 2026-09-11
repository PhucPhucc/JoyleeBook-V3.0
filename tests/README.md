# Kiểm thử JoyleeBook

[README tổng](../README.md#testing). Mọi lệnh ở trang này chạy tại **gốc solution**, không phải thư mục tests. Nếu đang trong tests, chạy `cd ..`.

## Test tự động không cần Docker

Sáu project JoyleeBook.<Service>.Tests tham chiếu API tương ứng, dùng xUnit/WebApplicationFactory. Hiện mỗi project có 4 case, tổng 24, kiểm tra health khi SQL lỗi và Swagger Development/Production. Không có test nghiệp vụ; không có project test riêng cho frontend/gateway.

```bash
dotnet restore JoyleeBook.sln
dotnet build JoyleeBook.sln --no-restore -m:1
dotnet test JoyleeBook.sln --no-build --no-restore -m:1
dotnet test tests/JoyleeBook.Series.Tests/JoyleeBook.Series.Tests.csproj --filter 'FullyQualifiedName~Production_disables_swagger' -m:1
```

Test runner cần SDK .NET 8, package NuGet và quyền socket local. Test tự ghi đè cấu hình SQL nên không lấy `.env` hoặc `appsettings.Local.json` làm database test. Dòng log Unhealthy là tình huống có chủ đích; kiểm tra exit code và số passed/failed.

CI có thể chạy:

```bash
dotnet test JoyleeBook.sln -c Release -m:1 --logger trx --results-directory TestResults
```

Giữ TRX làm artifact. Không dùng --no-build cho bản code vừa thay đổi hoặc configuration khác.

## Smoke HTTP với hệ thống thật

Cần full Docker Compose **Development** tại localhost:5080/5081, SQL đã khởi tạo và Node.js 20+. Chuẩn bị theo README tổng:

```bash
docker compose up -d --build
docker compose ps -a
node tests/smoke.mjs --gateway-only
```

Script xác minh HTML Razor/tài nguyên, health và Swagger sáu API, OpenAPI path/server, CORS origin đúng/sai, 404 cho các route chưa triển khai. Các probe API được gọi từ gateway container bằng bash TCP, do đó gateway container phải đang chạy.

Kiểm tra thêm API local và gateway Production:

```bash
dotnet build JoyleeBook.sln -m:1
node tests/smoke.mjs
```

Bản đầy đủ cần .env khớp SQL volume, build Debug, cổng 5101–5106 và 5181 trống. Script tự chạy lần lượt API local, gọi Swagger/SQL, dừng tiến trình; sau đó chạy gateway Production tạm ở 5181 để xác minh docs 404. Không có browser automation. .env dùng KEY=value không quote/comment cuối dòng vì bộ đọc trong script đơn giản.

Không dùng script này trên production, hệ thống đổi port hoặc hybrid. Không chạy cùng lúc với watch chiếm các cổng trên. Khi thêm endpoint nghiệp vụ, cập nhật mong đợi OpenAPI “một path” và các assertion 404 theo hợp đồng mới.

## SQL dừng nhưng API còn chạy

Chỉ thử trên môi trường dev của bạn vì thao tác làm tất cả API mất database. Bắt đầu khi full Compose đang khỏe. Bash trap bảo đảm start SQL khi script kết thúc, kể cả test thất bại:

```bash
(
  set -e
  trap 'docker compose start sqlserver' EXIT
  docker compose stop sqlserver
  node tests/smoke.mjs --expect-unhealthy
)
```

Mong đợi sáu /health/live 200, /health/ready và health API 503. Chờ SQL healthy trong `docker compose ps` rồi chạy lại:

```bash
node tests/smoke.mjs --gateway-only
```

Nếu health chưa phục hồi ngay, chờ SQL sẵn sàng và thử lại; không kết luận database bị mất từ một request ngay sau restart.

## Quyền database và dữ liệu qua restart

Hai file SQL dùng sa qua biến môi trường bên trong SQL container, không in mật khẩu. **Chỉ chạy với bộ khung dev chưa có bảng nghiệp vụ**: database-isolation.sql cố ý báo lỗi nếu SeriesDb đã có user table.

File đầu kiểm tra mỗi login có quyền database riêng, không có quyền năm database khác, rồi thêm extended property JoyleeBookPersistenceProbe ở SeriesDb. File sau xác minh marker còn nguyên và xóa đúng marker kiểm thử. Đây là kiểm tra persistence nhỏ, không phải chứng minh backup/restore đầy đủ.

Chạy tuần tự, dừng khi có lỗi:

```bash
(
set -e
docker compose exec -T sqlserver bash -c 'export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"; /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b' < tests/database-isolation.sql
docker compose restart sqlserver
docker compose run --rm sql-init
docker compose exec -T sqlserver bash -c 'export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"; /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b' < tests/persistence-verify.sql
node tests/smoke.mjs --gateway-only
)
```

sql-init đợi SQL healthy, chạy lại không xóa database/login. Nếu bước verify thất bại, giữ volume và điều tra; không chạy down -v. Nếu dừng quy trình sau bước tạo marker, chạy persistence-verify.sql khi SQL hoạt động lại để kiểm tra và dọn marker. Khi thêm bảng nghiệp vụ, cần thiết kế lại kiểm tra này thay vì chạy nguyên script.

## Kiểm tra bằng trình duyệt

1. Mở http://localhost:5080, chờ sáu dòng Healthy và bấm Kiểm tra lại.
2. Mở lần lượt sáu Swagger; GET health → Try it out → Execute phải trả 200 và đúng tên.
3. Xem Network: JSON tải dưới /docs/<service>/swagger/v1/swagger.json; Execute gọi /api/<prefix>/health trên gateway.
4. Trong lần kiểm tra SQL dừng có chủ đích, trang báo lỗi và nút refresh vẫn dùng được sau khi request kết thúc.
5. Ở môi trường Production đã chuẩn bị riêng, link Swagger ẩn, UI/JSON docs trả 404; không chạy smoke Development để đánh giá production.

## Báo cáo kết quả

Ghi lệnh, configuration, môi trường, thời điểm và lỗi còn lại. Tách rõ test tự động, HTTP/container và thao tác trình duyệt. [Verification.md](../docs/Verification.md) là nhật ký cũ. Thay README không tự chứng minh toàn bộ runtime hoặc production đã được kiểm tra.

- [Authentication Tests](JoyleeBook.Authentication.Tests/README.md)
- [Series Tests](JoyleeBook.Series.Tests/README.md)
- [Chapters Tests](JoyleeBook.Chapters.Tests/README.md)
- [Library Tests](JoyleeBook.Library.Tests/README.md)
- [Community Tests](JoyleeBook.Community.Tests/README.md)
- [Notification Tests](JoyleeBook.Notification.Tests/README.md)
