# JoyleeBook — hướng dẫn sử dụng và phát triển

JoyleeBook là bộ khung .NET 8: Razor Pages + JavaScript → YARP → sáu microservice → SQL Server. Hiện có health check, Swagger và kiểm thử hạ tầng; chưa có đăng nhập, CRUD hoặc giao diện đọc truyện. Các chức năng nêu trong Architecture.md là định hướng mở rộng.

Thư mục chứa README này là **root của repository**, đồng thời là gốc solution, cạnh `JoyleeBook.sln`, `global.json` và `docker-compose.yml`. Mở terminal tại đây trước khi chạy lệnh; không cần đi vào thêm một thư mục `JoyleeBook/` nữa. Các lệnh bên dưới đều chạy từ root này, trừ nơi ghi khác. Ví dụ shell dùng Bash trên Linux/macOS hoặc WSL; không dán nguyên cú pháp gán biến vào PowerShell.

Đây là hướng dẫn tổng cho toàn bộ project: chạy hệ thống, phát triển từng thành phần, kiểm thử và phát hành production. Các README trong project bổ sung cách hoạt động, cấu hình và debug riêng. Xem [kiến trúc](docs/Architecture.md) và [hướng dẫn agent](AGENTS.md) để nắm quy ước dự án.

## Chọn quy trình

- [Chạy toàn bộ bằng Docker](#docker): xem demo và kiểm tra tích hợp nhanh.
- [Code toàn bộ bằng dotnet watch](#local): SQL chạy Docker, tám ứng dụng chạy local.
- [Dev một service độc lập](#one-service): chỉ cần SQL và API đang sửa.
- [Dev một service cùng toàn hệ thống](#hybrid): một API, gateway và frontend local; năm API còn lại Docker.
- [Chỉ sửa frontend](#frontend-dev): backend/gateway Docker, Razor local.
- [Chỉ sửa gateway](gateway/JoyleeBook.Gateway/README.md): các API Docker, gateway local để debug định tuyến.
- [Chạy test](#testing): xUnit, smoke HTTP và kiểm tra database.
- [Production](#production): chuẩn bị hạ tầng, build image, phát hành và rollback.
- [README từng project](#projects) và [xử lý lỗi](#troubleshooting).

<a id="setup"></a>
## Chuẩn bị lần đầu

Cần Docker Engine/Desktop với Compose, quyền truy cập daemon và khả năng chạy image SQL Server Linux x86-64. Khi code/test local cần SDK .NET 8 theo global.json. Node.js 20+ chỉ dùng cho smoke test; frontend không có npm/Vite hoặc bước npm install.

```bash
docker version
docker compose version
dotnet --list-sdks
# Chỉ cần cho smoke test:
node --version
```

Tạo cấu hình local nếu chưa có; mở .env bằng editor và điền bảy mật khẩu:

```bash
[ -f .env ] || cp .env.example .env
chmod 600 .env
```

Mỗi mật khẩu khác nhau, dài 16–128 ký tự, gồm chữ hoa, chữ thường, số; chỉ dùng A-Z, a-z, 0-9, _, !, @, #, %, -. Dùng dạng KEY=value không thêm dấu nháy hay comment cuối dòng để tương thích cả Compose và bộ đọc .env đơn giản của smoke.mjs. Không source .env vào shell. Không commit/in nội dung .env; file đã bị loại khỏi Git và Docker context.

.env được Compose đọc để thay biến, **dotnet run/watch không tự đọc file này**. API local cần user secrets hoặc ConnectionStrings__Database. Chưa có migration để chạy; sql-init chỉ tạo database/login.

<a id="docker"></a>
## Chạy toàn bộ bằng Docker

```bash
docker compose config --quiet
docker compose up -d --build
docker compose ps -a
```

Lần đầu tải image và khởi tạo SQL có thể mất vài phút. SQL healthy → sql-init Exited (0) → sáu API → gateway → frontend. Có 9 container chạy lâu dài; sql-init thoát 0 là thành công. Gateway/frontend có thể chạy trước khi API hoàn tất startup; chờ rồi bấm Kiểm tra lại.

Mở http://localhost:5080, sáu dòng cần hiện Healthy. Gateway ở http://localhost:5081. SQL dùng localhost,14333 từ host và sqlserver,1433 từ container. Tám ứng dụng container nghe 8080; Compose gốc không publish cổng API.

```bash
curl -i http://localhost:5081/api/series/health
curl -i http://localhost:5081/docs/series/swagger/v1/swagger.json
docker compose logs --tail=100 series gateway sql-init
```

Health thành công: HTTP 200 và `{"service":"Series","status":"Healthy"}`. Swagger: chọn GET health → Try it out → Execute. Endpoint nghiệp vụ chưa triển khai trả 404 là bình thường.

Sau khi sửa code, Compose không hot reload; rebuild đúng ứng dụng:

```bash
# Chỉ dùng --no-deps khi các dependency đã chạy:
docker compose up -d --build --no-deps series
```

Dừng tạm với `docker compose stop`, chạy lại với `docker compose start`. `docker compose down` bỏ container/network nhưng giữ volume. Không dùng down -v nếu muốn giữ dữ liệu.

<a id="local"></a>
## Code toàn bộ bằng dotnet watch

Đầu tiên giải phóng các cổng ứng dụng Docker, giữ SQL:

```bash
docker compose stop frontend gateway authentication series chapters library community notification
docker compose up -d sqlserver
docker compose run --rm sql-init
dotnet restore JoyleeBook.sln
```

Cấu hình user secrets **cho từng API** theo README của service. Ví dụ Series: chạy tại gốc solution, nhập mật khẩu SERIES_DB_PASSWORD đã đặt trong .env khi được yêu cầu:

```bash
printf 'Nhập mật khẩu Series (không hiển thị): '
read -r -s joyleebook_db_password
printf '\n'
dotnet user-secrets set 'ConnectionStrings:Database' "Server=localhost,14333;Database=SeriesDb;User Id=joyleebook_series;Password=$joyleebook_db_password;Encrypt=True;TrustServerCertificate=True;Connect Timeout=3" --project services/JoyleeBook.Series.Api
unset joyleebook_db_password
```

UserSecretsId đã có trong csproj, không cần user-secrets init. Làm tương tự năm API còn lại với database/login/mật khẩu riêng. User secrets chỉ là kho cấu hình local Development, không phải kho bí mật production.

Mỗi dòng sau chạy ở **terminal riêng**; cả tám terminal đều ở gốc solution:

```bash
dotnet watch --project services/JoyleeBook.Authentication.Api run --launch-profile http
dotnet watch --project services/JoyleeBook.Series.Api run --launch-profile http
dotnet watch --project services/JoyleeBook.Chapters.Api run --launch-profile http
dotnet watch --project services/JoyleeBook.Library.Api run --launch-profile http
dotnet watch --project services/JoyleeBook.Community.Api run --launch-profile http
dotnet watch --project services/JoyleeBook.Notification.Api run --launch-profile http
dotnet watch --project gateway/JoyleeBook.Gateway run --launch-profile http
dotnet watch --project frontend/JoyleeBook.Web run --launch-profile http
```

Profile http đặt Development và cổng API lần lượt 5101–5106 theo thứ tự trên, gateway 5081, frontend 5080. Không đặt DOTNET_ENVIRONMENT=Production trong terminal dev. Mở solution trong IDE, chọn profile http, đặt breakpoint rồi chạy project cũng dùng cùng cấu hình. Ctrl+C dừng watch; lỗi biên dịch xem trong terminal của project đó.

Swagger trực tiếp: http://localhost:5101/swagger/index.html đến http://localhost:5106/swagger/index.html. JSON tại /swagger/v1/swagger.json. Gateway mặc định gọi localhost:5101–5106; không cần sửa appsettings cho chế độ này.

<a id="one-service"></a>
## Dev một service độc lập

Ví dụ chỉ code Series: chuẩn bị .env, SQL và user secrets như trên, sau đó:

```bash
docker compose up -d sqlserver
docker compose run --rm sql-init
dotnet watch --project services/JoyleeBook.Series.Api run --launch-profile http
```

Ở terminal khác:

```bash
curl -i http://localhost:5102/health/live
curl -i http://localhost:5102/health/ready
curl -i http://localhost:5102/api/series/health
dotnet test tests/JoyleeBook.Series.Tests/JoyleeBook.Series.Tests.csproj -m:1
```

Không cần frontend/gateway hoặc năm API còn lại để debug API trực tiếp. sql-init vẫn tạo đủ sáu database vì đây là script dùng chung. Nếu toàn bộ Compose đang chạy, Series container dùng cổng nội bộ khác nên không xung đột 5102, nhưng gateway Docker vẫn gọi container Series; thay đổi local chưa xuất hiện trên trang web. Muốn kiểm tra qua trang web, dùng chế độ dưới đây.

<a id="hybrid"></a>
## Dev một service cùng toàn hệ thống

Ví dụ Series local để đặt breakpoint, năm API còn lại Docker. **Gateway và frontend cũng chạy local** để gateway gọi cả API local và các cổng Docker trên host. Cách này không cần host.docker.internal hoặc mở API local ra LAN.

Tại gốc solution, tự tạo file không chứa bí mật `compose.dev-series.yml` với nội dung sau (mẫu tài liệu, chưa có sẵn trong repo):

```yaml
services:
  authentication:
    ports: ["127.0.0.1:5101:8080"]
  chapters:
    ports: ["127.0.0.1:5103:8080"]
  library:
    ports: ["127.0.0.1:5104:8080"]
  community:
    ports: ["127.0.0.1:5105:8080"]
  notification:
    ports: ["127.0.0.1:5106:8080"]
```

Dừng các tiến trình watch cũ để tránh chiếm cổng. Sau đó:

```bash
docker compose stop frontend gateway series
docker compose -f docker-compose.yml -f compose.dev-series.yml config --quiet
docker compose -f docker-compose.yml -f compose.dev-series.yml up -d --build authentication chapters library community notification
```

Lệnh này tự chạy SQL và sql-init khi cần. Cấu hình user secrets Series, rồi mở ba terminal ở gốc solution:

```bash
dotnet watch --project services/JoyleeBook.Series.Api run --launch-profile http
dotnet watch --project gateway/JoyleeBook.Gateway run --launch-profile http
dotnet watch --project frontend/JoyleeBook.Web run --launch-profile http
```

Mở http://localhost:5080, gọi http://localhost:5081/api/series/health hoặc Swagger gateway. Breakpoint ở Series local phải được chạm. Các API khác đi qua cổng host được publish bởi override.

Với service khác: loại service đang code khỏi override, publish cổng đúng của năm service còn lại, thay tên trong lệnh stop/up/watch và dùng user secrets của service đó. Xem README service để biết cổng.

Khi quay lại full Docker, Ctrl+C ba watch, rồi chạy `docker compose -f docker-compose.yml up -d --build`. Compose gốc sẽ khôi phục cấu hình không publish API. Không dùng smoke.mjs trong chế độ hybrid: script cần gateway container đang chạy để probe mạng nội bộ. Dùng curl và trình duyệt; chạy smoke sau khi trở lại full Docker.

<a id="frontend-dev"></a>
## Chỉ sửa frontend

```bash
docker compose up -d --build gateway
docker compose stop frontend
dotnet watch --project frontend/JoyleeBook.Web run --launch-profile http
```

Gateway và các dependency chạy Docker; frontend local ở 5080 gọi 5081 nên CORS mặc định vẫn đúng. Sửa Razor/CSS/JavaScript và reload trang. Nếu đổi cổng frontend, phải đổi Frontend:Origin trên gateway. Chỉ sửa gateway thì xem [README Gateway](gateway/JoyleeBook.Gateway/README.md); không trỏ gateway local tới tên DNS chỉ có trong mạng Docker.

<a id="testing"></a>
## Chạy test và kiểm tra trước khi bàn giao

Test hạ tầng không cần SQL thật:

```bash
dotnet restore JoyleeBook.sln
dotnet build JoyleeBook.sln --no-restore -m:1
dotnet test JoyleeBook.sln --no-build --no-restore -m:1
```

Chỉ test một API:

```bash
dotnet test tests/JoyleeBook.Series.Tests/JoyleeBook.Series.Tests.csproj -m:1
```

Không dùng --no-build sau khi vừa sửa code mà chưa build lại. Sáu project hiện có 24 test case tổng cộng, chủ động giả lập database lỗi; log Unhealthy không đồng nghĩa test thất bại. Không có test nghiệp vụ.

Sau khi full Compose Development đã ổn định:

```bash
node tests/smoke.mjs --gateway-only
# Kiểm tra thêm API local; cần build Debug và cổng 5101–5106, 5181 trống:
node tests/smoke.mjs
```

Smoke đọc .env ở gốc solution, không chạy được từ thư mục tests. Bản đầy đủ tự chạy/dừng các tiến trình .NET local, dùng database thật; không chạy lên production hoặc với URL tùy ý vì script hard-code localhost và mong Swagger Development bật. Hướng dẫn kiểm tra SQL dừng, phân quyền và dữ liệu sau restart ở [tests/README.md](tests/README.md).

Kiểm tra trình duyệt riêng: sáu trạng thái Healthy, các Swagger mở được, Execute trả đúng service. Báo riêng kết quả code/test, HTTP và thao tác trình duyệt. [Verification.md](docs/Verification.md) là bằng chứng phiên cũ, không phải kết quả tự động của lần sửa mới.

<a id="production"></a>
## Chuẩn bị và triển khai production

**Repo chưa có cấu hình production hoàn chỉnh hoặc pipeline phát hành.** docker-compose.yml hiện là môi trường local Development. Đổi -c Release chỉ thay cách build, không đổi môi trường chạy. launchSettings.json là cấu hình chạy local; khi kiểm tra môi trường bằng dotnet run cần --no-launch-profile. [ASP.NET Core environments](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/environments?view=aspnetcore-8.0).

### Điều kiện trước khi đưa lên server

- Chuẩn bị SQL Server cho production với sáu database/login riêng. Developer edition trong Compose không có quyền sử dụng production; chọn edition/dịch vụ phù hợp. [Microsoft SQL Server FAQ](https://learn.microsoft.com/en-us/sql/linux/sql-server-linux-faq?view=sql-server-ver17).
- Chuẩn bị domain, chứng chỉ HTTPS và reverse proxy/load balancer. Ví dụ https://books.example.com chuyển tới frontend 127.0.0.1:5080, https://api.example.com chuyển tới gateway 127.0.0.1:5081; giữ nguyên path API. Proxy này chưa có trong repo.
- Tám ứng dụng dùng Production, sáu connection string thực lấy từ hệ thống quản lý bí mật; frontend dùng URL gateway công khai, gateway CORS khớp origin frontend. Không dùng localhost trong URL gửi về trình duyệt của người dùng từ xa.
- Kết nối SQL dùng chứng chỉ hợp lệ, Encrypt=True;TrustServerCertificate=False và CA được runtime tin cậy. Không sao chép thiết lập TrustServerCertificate=True local vào production.
- Giữ API/database trên mạng riêng; quản lý log, restart, tài nguyên và cảnh báo readiness. Liveness của gateway chỉ kiểm tra gateway, không chứng minh sáu database đang khỏe.
- Thiết lập backup và diễn tập restore SQL, quyền runtime tối thiểu, tách tài khoản migration/admin. Login db_owner của khung là lựa chọn dev, cần rà soát quyền cho nghiệp vụ thật.
- Chưa có xác thực, phân quyền, giới hạn request hoặc luồng nghiệp vụ; chỉ được xem đây là triển khai bộ khung, chưa phải website đọc truyện sẵn sàng phục vụ người dùng. Rà soát hỗ trợ SDK/runtime và cập nhật bản vá trước ngày phát hành.

### Build bản phát hành

Trên máy build/CI, chạy build/test Release, rồi đóng gói tám image. Ví dụ dùng tag phiên bản không đổi; thay registry.example.com/team bằng registry của nhóm đã được cấu hình đăng nhập:

```bash
dotnet build JoyleeBook.sln -c Release -m:1
dotnet test JoyleeBook.sln -c Release --no-build --no-restore -m:1
export JOYLEEBOOK_REGISTRY=registry.example.com/team
export JOYLEEBOOK_VERSION=release-001
docker build -f frontend/JoyleeBook.Web/Dockerfile -t "$JOYLEEBOOK_REGISTRY/joyleebook-frontend:$JOYLEEBOOK_VERSION" .
docker build -f gateway/JoyleeBook.Gateway/Dockerfile -t "$JOYLEEBOOK_REGISTRY/joyleebook-gateway:$JOYLEEBOOK_VERSION" .
docker build -f services/JoyleeBook.Authentication.Api/Dockerfile -t "$JOYLEEBOOK_REGISTRY/joyleebook-authentication:$JOYLEEBOOK_VERSION" .
docker build -f services/JoyleeBook.Series.Api/Dockerfile -t "$JOYLEEBOOK_REGISTRY/joyleebook-series:$JOYLEEBOOK_VERSION" .
docker build -f services/JoyleeBook.Chapters.Api/Dockerfile -t "$JOYLEEBOOK_REGISTRY/joyleebook-chapters:$JOYLEEBOOK_VERSION" .
docker build -f services/JoyleeBook.Library.Api/Dockerfile -t "$JOYLEEBOOK_REGISTRY/joyleebook-library:$JOYLEEBOOK_VERSION" .
docker build -f services/JoyleeBook.Community.Api/Dockerfile -t "$JOYLEEBOOK_REGISTRY/joyleebook-community:$JOYLEEBOOK_VERSION" .
docker build -f services/JoyleeBook.Notification.Api/Dockerfile -t "$JOYLEEBOOK_REGISTRY/joyleebook-notification:$JOYLEEBOOK_VERSION" .
for app in frontend gateway authentication series chapters library community notification; do
  docker push "$JOYLEEBOOK_REGISTRY/joyleebook-$app:$JOYLEEBOOK_VERSION"
done
```

Đây là lệnh phát hành để người vận hành chạy khi đã chuẩn bị registry, không phải lệnh cần chạy mỗi lần sửa README. Gốc build context luôn là thư mục chứa solution.

### Mẫu Compose production độc lập

Tạo `compose.production.yml` từ mẫu dưới ở thư mục triển khai trên server. File này **chưa tồn tại trong repo**. Dùng độc lập với -f, không ghép với docker-compose.yml local: SQL production đã được quản trị riêng, không có sql-init/SQL Developer và không kế thừa connection string dev. Chuẩn bị database/login bằng quy trình quản trị được kiểm soát; init.sh hiện hard-code SQL host sqlserver nên không dùng nguyên script để khởi tạo SQL từ xa.

Mẫu dùng image đã push, tám container, cổng loopback để reverse proxy trên host nhận traffic; không tự cung cấp HTTPS, backup hay bộ giám sát. Dùng môi trường staging riêng để kiểm tra trước. [Hướng dẫn Compose production](https://docs.docker.com/compose/how-tos/production/).

```yaml
name: joyleebook-production
x-app: &app
  restart: unless-stopped
x-env: &env
  ASPNETCORE_ENVIRONMENT: Production
  DOTNET_ENVIRONMENT: Production
services:
  authentication:
    <<: *app
    image: ${JOYLEEBOOK_REGISTRY:?Set registry}/joyleebook-authentication:${JOYLEEBOOK_VERSION:?Set version}
    environment:
      <<: *env
      ConnectionStrings__Database: ${AUTHENTICATION_CONNECTION_STRING:?Set SQL connection}
  series:
    <<: *app
    image: ${JOYLEEBOOK_REGISTRY:?Set registry}/joyleebook-series:${JOYLEEBOOK_VERSION:?Set version}
    environment:
      <<: *env
      ConnectionStrings__Database: ${SERIES_CONNECTION_STRING:?Set SQL connection}
  chapters:
    <<: *app
    image: ${JOYLEEBOOK_REGISTRY:?Set registry}/joyleebook-chapters:${JOYLEEBOOK_VERSION:?Set version}
    environment:
      <<: *env
      ConnectionStrings__Database: ${CHAPTERS_CONNECTION_STRING:?Set SQL connection}
  library:
    <<: *app
    image: ${JOYLEEBOOK_REGISTRY:?Set registry}/joyleebook-library:${JOYLEEBOOK_VERSION:?Set version}
    environment:
      <<: *env
      ConnectionStrings__Database: ${LIBRARY_CONNECTION_STRING:?Set SQL connection}
  community:
    <<: *app
    image: ${JOYLEEBOOK_REGISTRY:?Set registry}/joyleebook-community:${JOYLEEBOOK_VERSION:?Set version}
    environment:
      <<: *env
      ConnectionStrings__Database: ${COMMUNITY_CONNECTION_STRING:?Set SQL connection}
  notification:
    <<: *app
    image: ${JOYLEEBOOK_REGISTRY:?Set registry}/joyleebook-notification:${JOYLEEBOOK_VERSION:?Set version}
    environment:
      <<: *env
      ConnectionStrings__Database: ${NOTIFICATION_CONNECTION_STRING:?Set SQL connection}
  gateway:
    <<: *app
    image: ${JOYLEEBOOK_REGISTRY:?Set registry}/joyleebook-gateway:${JOYLEEBOOK_VERSION:?Set version}
    ports: ["127.0.0.1:5081:8080"]
    environment:
      <<: *env
      Frontend__Origin: ${FRONTEND_ORIGIN:?Set frontend HTTPS origin}
      ReverseProxy__Clusters__authentication__Destinations__primary__Address: http://authentication:8080/
      ReverseProxy__Clusters__series__Destinations__primary__Address: http://series:8080/
      ReverseProxy__Clusters__chapters__Destinations__primary__Address: http://chapters:8080/
      ReverseProxy__Clusters__library__Destinations__primary__Address: http://library:8080/
      ReverseProxy__Clusters__community__Destinations__primary__Address: http://community:8080/
      ReverseProxy__Clusters__notification__Destinations__primary__Address: http://notification:8080/
  frontend:
    <<: *app
    image: ${JOYLEEBOOK_REGISTRY:?Set registry}/joyleebook-frontend:${JOYLEEBOOK_VERSION:?Set version}
    ports: ["127.0.0.1:5080:8080"]
    environment:
      <<: *env
      Gateway__PublicUrl: ${GATEWAY_PUBLIC_URL:?Set gateway HTTPS URL}
```

Truyền biến qua nền tảng triển khai hoặc .env.production nằm ngoài Git, quyền 600. File cần JOYLEEBOOK_REGISTRY, JOYLEEBOOK_VERSION, FRONTEND_ORIGIN, GATEWAY_PUBLIC_URL và sáu biến <SERVICE>_CONNECTION_STRING xuất hiện trong YAML. Ví dụ cấu trúc connection string: `Server=tcp:sql.example.internal,1433;Database=SeriesDb;User Id=joyleebook_series;Password=<bí mật>;Encrypt=True;TrustServerCertificate=False;Connect Timeout=3`. Những domain này là ví dụ, phải thay bằng hạ tầng thật. Không dùng user secrets trên server.

### Phát hành, xác nhận và rollback

Trên server đã chuẩn bị mẫu/cấu hình/domain/SQL:

```bash
docker compose --env-file .env.production -f compose.production.yml config --quiet
docker compose --env-file .env.production -f compose.production.yml pull
docker compose --env-file .env.production -f compose.production.yml up -d
docker compose --env-file .env.production -f compose.production.yml ps
curl -i https://api.example.com/api/series/health
curl -i https://api.example.com/docs/series/swagger/index.html
```

Health cần 200 và đúng service; Swagger phải 404. Kiểm tra cả sáu health API theo danh sách project bên dưới, CORS bằng trình duyệt, kết nối SQL và log từng container. API không publish probe ra host; hệ thống giám sát cần gọi /health/ready từ mạng ứng dụng. Mẫu không đợi readiness tự động, vì vậy không coi up -d thành công là đủ để nhận traffic.

Nếu phát hành lỗi: giữ nguyên database, chuyển JOYLEEBOOK_VERSION về tag trước đó trong cấu hình triển khai, chạy lại pull và up -d, kiểm tra health trước khi mở traffic. Với thay đổi schema sau này, cần kế hoạch tương thích/rollback migration riêng; quay lại image không tự quay lại schema. Hiện chưa có migration.

<a id="projects"></a>
## README từng project

- [Frontend — Razor Pages](frontend/JoyleeBook.Web/README.md)
- [Gateway — YARP](gateway/JoyleeBook.Gateway/README.md)
- [Authentication API](services/JoyleeBook.Authentication.Api/README.md)
- [Series API](services/JoyleeBook.Series.Api/README.md)
- [Chapters API](services/JoyleeBook.Chapters.Api/README.md)
- [Library API](services/JoyleeBook.Library.Api/README.md)
- [Community API](services/JoyleeBook.Community.Api/README.md)
- [Notification API](services/JoyleeBook.Notification.Api/README.md)
- [Authentication Tests](tests/JoyleeBook.Authentication.Tests/README.md)
- [Series Tests](tests/JoyleeBook.Series.Tests/README.md)
- [Chapters Tests](tests/JoyleeBook.Chapters.Tests/README.md)
- [Library Tests](tests/JoyleeBook.Library.Tests/README.md)
- [Community Tests](tests/JoyleeBook.Community.Tests/README.md)
- [Notification Tests](tests/JoyleeBook.Notification.Tests/README.md)
- [Kiểm thử tích hợp và database](tests/README.md)
- [SQL Server và sql-init](infrastructure/sqlserver/README.md)
- [Kiến trúc](docs/Architecture.md) · [Hướng dẫn agent](AGENTS.md)

Các cổng local/health API:

- Authentication: 5101, /api/auth/health; Swagger gateway: http://localhost:5081/docs/authentication/swagger/index.html
- Series: 5102, /api/series/health; Swagger gateway: http://localhost:5081/docs/series/swagger/index.html
- Chapters: 5103, /api/chapters/health; Swagger gateway: http://localhost:5081/docs/chapters/swagger/index.html
- Library: 5104, /api/library/health; Swagger gateway: http://localhost:5081/docs/library/swagger/index.html
- Community: 5105, /api/comments/health; Swagger gateway: http://localhost:5081/docs/community/swagger/index.html
- Notification: 5106, /api/notifications/health; Swagger gateway: http://localhost:5081/docs/notification/swagger/index.html

<a id="troubleshooting"></a>
## Xử lý lỗi thường gặp

- **Không thấy solution/global.json:** chạy pwd và chuyển về thư mục chứa JoyleeBook.sln.
- **Missing ConnectionStrings:Database:** cấu hình user secrets đúng project hoặc ConnectionStrings__Database; .env Compose không tự truyền cho dotnet watch.
- **HTTP 503:** API đã trả lời nhưng không kết nối được database. Kiểm tra SQL healthy, sql-init thoát 0, database/login, mật khẩu và địa chỉ SQL. Không in toàn bộ config chứa bí mật khi gửi log.
- **HTTP 502/connection refused qua gateway:** API đích chưa chạy hoặc destination sai. localhost trong container là container đó; localhost trên gateway local là máy host.
- **Swagger 404:** kiểm tra Development trên API lẫn gateway. API trực tiếp dùng /swagger/index.html, gateway dùng /docs/<service>/swagger/index.html. Production 404 là đúng.
- **Lỗi CORS/mixed content:** frontend origin phải khớp Frontend:Origin; trang HTTPS phải gọi gateway HTTPS. CORS không phải cơ chế xác thực.
- **Address already in use:** dừng watch/container đang giữ cổng. Tránh chạy gateway/frontend local cùng port đã publish từ Docker.
- **Đổi .env rồi login SQL lỗi:** init không đổi mật khẩu login tồn tại; quản trị SQL phải xoay mật khẩu tương ứng rồi cập nhật API. Không xóa volume để chữa lỗi mật khẩu.
- **Sửa code nhưng Docker vẫn bản cũ:** rebuild/recreate đúng service; restart không build code.
- **Test runner báo socket permission denied:** chạy trong môi trường cho phép socket local hoặc cấp quyền theo công cụ đang dùng; không sửa assertion để bỏ qua test.
- **Smoke không chạy ở hybrid/production:** quay về full Compose Development, đúng port và thư mục; xem điều kiện ở tests/README.md.

Nếu gặp lỗi, gửi tên chế độ chạy, lệnh, HTTP status và log đã che bí mật. Không dùng kết quả test lịch sử để kết luận bản hiện tại đã đạt.
