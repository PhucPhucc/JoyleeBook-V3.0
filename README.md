# JoyleeBook — hướng dẫn sử dụng và phát triển

JoyleeBook là bộ khung .NET 8: Razor Pages + JavaScript → YARP → sáu microservice → SQL Server. Authentication API đã có backend đăng nhập bằng username/password, phát access JWT và sign out bằng cách thu hồi token hiện tại theo `jti`; chưa có frontend đăng nhập, đăng ký, refresh token, CRUD truyện hoặc giao diện đọc truyện. Các chức năng khác nêu trong Architecture.md là định hướng mở rộng.

Thư mục chứa README này là **root của repository**, đồng thời là gốc solution, cạnh `JoyleeBook.sln`, `global.json` và `docker-compose.yml`. Mở terminal tại đây trước khi chạy lệnh; không cần đi vào thêm một thư mục `JoyleeBook/` nữa. Các lệnh bên dưới đều chạy từ root này, trừ nơi ghi khác. Ví dụ shell dùng Bash trên Linux/macOS hoặc WSL; không dán nguyên cú pháp gán biến vào PowerShell.

Đây là hướng dẫn tổng cho toàn bộ project: chạy hệ thống, phát triển từng thành phần, kiểm thử và phát hành production. Các README trong project bổ sung cách hoạt động, cấu hình và debug riêng. Xem [kiến trúc](docs/Architecture.md) và [hướng dẫn agent](AGENTS.md) để nắm quy ước dự án.

## Chọn quy trình

- [Chạy toàn bộ bằng Docker](#docker): xem demo và kiểm tra tích hợp nhanh.
- [Code toàn bộ bằng dotnet watch](#local): SQL chạy Docker, tám ứng dụng chạy local.
- [Dev một service độc lập](#one-service): chỉ cần SQL và API đang sửa.
- [Dev một service cùng toàn hệ thống](#hybrid): frontend, gateway và một API local; năm API còn lại chạy bằng Docker.
- [Quản lý schema](#database-first): Authentication dùng Code First; năm service còn lại tạm thời dùng Database First.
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

Tạo cấu hình Docker local nếu chưa có; mở `.env` bằng editor và điền hai mật khẩu cùng một JWT signing key ngẫu nhiên dài ít nhất 32 byte: một mật khẩu cho tài khoản quản trị `sa`, một dùng chung cho sáu login service và `JWT_SIGNING_KEY` cho Authentication:

```bash
[ -f .env ] || cp .env.example .env
chmod 600 .env
```



`.env` được Compose đọc để thay biến. Khi chạy API trực tiếp bằng `dotnet run/watch`, tạo `appsettings.Local.json` từ file mẫu của API và điền cùng `SERVICES_DB_PASSWORD`; file local này bị loại khỏi Git và Docker image. Biến môi trường `ConnectionStrings__Database` vẫn được ưu tiên nếu có. `sql-init` chỉ tạo database/login và đồng bộ mật khẩu sáu login service; nó không tạo schema nghiệp vụ từ database hoàn chỉnh của nhóm.

<a id="database-first"></a>
## Quản lý schema trong giai đoạn chuyển tiếp

`JoyleeBook.Authentication.Api` dùng EF Core Code First và migration trong `Data/Migrations`. Năm service Series, Chapters, Library, Community và Notification vẫn dùng Database First trong giai đoạn chuyển tiếp: schema SQL Server là nguồn sự thật, còn `DbContext`, entity và mapping được scaffold bằng EF Core reverse engineering. Không dùng `EnsureCreated` ở bất kỳ service nào và không tạo migration cho năm service chưa được chuyển đổi.

Áp dụng schema Authentication sau khi cấu hình `ConnectionStrings:Database` và `Jwt:Key`:

```bash
dotnet ef database update \
  --project services/JoyleeBook.Authentication.Api \
  --startup-project services/JoyleeBook.Authentication.Api
```

Trên máy mới, khôi phục local tool và package trước:

```bash
dotnet tool restore
dotnet restore JoyleeBook.sln
```

Trước khi scaffold, database đích phải chứa schema nghiệp vụ hoàn chỉnh và API tương ứng phải có `ConnectionStrings:Database` đúng. Không scaffold nhiều database vào cùng một API: Series chỉ đọc `SeriesDb`, Chapters chỉ đọc `ChaptersDb`, và tương tự cho bốn service còn lại.

Lệnh scaffold đầy đủ, cách bảo vệ generated code và quy trình cập nhật schema nằm trong [hướng dẫn phát triển service](services/Guide.md#8-thứ-tự-triển-khai-một-chức-năng-mới).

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

Cấu hình connection string local **cho từng API** theo README của service. Ví dụ Series: sao chép file mẫu rồi mở `appsettings.Local.json` và thay `YOUR_SHARED_SERVICE_PASSWORD` bằng `SERVICES_DB_PASSWORD` trong `.env`:

```bash
cp services/JoyleeBook.Series.Api/appsettings.Local.example.json \
  services/JoyleeBook.Series.Api/appsettings.Local.json
```

Làm tương tự cho năm API còn lại. Sáu file dùng cùng mật khẩu development nhưng giữ database và login riêng. `appsettings.Local.json` chỉ được đọc trong Development khi chưa có connection string từ nguồn khác; không commit hoặc gửi file này. Production không đọc file local.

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

Ví dụ chỉ code Series: chuẩn bị `.env`, SQL và `appsettings.Local.json` như trên, sau đó:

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

Chế độ hybrid phù hợp khi cần sửa đồng thời frontend và một API, nhưng frontend vẫn phải gọi được năm API còn lại mà không cần chạy hoặc sửa source code của chúng. Ví dụ dưới đây dùng Series làm API đang phát triển:

```text
Trình duyệt
  -> Frontend local :5080
  -> Gateway local :5081
       |-> Authentication Docker :5101
       |-> Series local           :5102  (đang sửa)
       |-> Chapters Docker        :5103
       |-> Library Docker         :5104
       |-> Community Docker       :5105
       `-> Notification Docker    :5106
```

Frontend và API đang sửa chạy bằng `dotnet watch` để nhận thay đổi ngay. Gateway cũng chạy local để có thể gọi cả API local lẫn các API Docker qua `localhost:5101`–`5106`. Compose gốc không publish cổng API, vì vậy cần một file override chỉ dùng khi phát triển hybrid.

### 1. Tạo Compose override một lần

Tạo `docker-compose.hybrid.yml` tại gốc solution, cạnh `docker-compose.yml`:

```yaml
services:
  authentication:
    ports:
      - "127.0.0.1:5101:8080"

  series:
    ports:
      - "127.0.0.1:5102:8080"

  chapters:
    ports:
      - "127.0.0.1:5103:8080"

  library:
    ports:
      - "127.0.0.1:5104:8080"

  community:
    ports:
      - "127.0.0.1:5105:8080"

  notification:
    ports:
      - "127.0.0.1:5106:8080"
```

File này chỉ bổ sung ánh xạ cổng trên máy dev; không thay đổi Dockerfile, source code hoặc database của service. Kiểm tra hai file Compose ghép được với nhau:

```bash
docker compose -f docker-compose.yml -f docker-compose.hybrid.yml config --quiet
```

### 2. Chuẩn bị Series chạy local

Tạo `services/JoyleeBook.Series.Api/appsettings.Local.json` theo phần [Code toàn bộ bằng dotnet watch](#local). Dùng đúng mật khẩu service trong `.env`; không commit hoặc đưa nội dung file này vào log.

Nếu toàn bộ hệ thống Docker đang chạy, dừng ba container sẽ được thay bằng tiến trình local:

```bash
docker compose stop frontend gateway series
```

Lệnh `stop` không xóa container, network hoặc named volume SQL.

### 3. Chạy SQL và năm API không sửa bằng Docker

```bash
docker compose -f docker-compose.yml -f docker-compose.hybrid.yml \
  up -d authentication chapters library community notification
```

Compose sẽ khởi động SQL Server, chạy `sql-init` và chạy năm API cần dùng. Không thêm `series` vào lệnh này vì Series sẽ chạy local trên cùng cổng `5102`.

Có thể xác nhận các container cần thiết đã sẵn sàng:

```bash
docker compose -f docker-compose.yml -f docker-compose.hybrid.yml ps -a
curl -i http://localhost:5101/health/ready
curl -i http://localhost:5103/health/ready
```

### 4. Chạy ba tiến trình local

Mở ba terminal tại gốc solution.

Terminal 1 — API đang sửa:

```bash
dotnet watch --project services/JoyleeBook.Series.Api run --launch-profile http
```

Terminal 2 — Gateway:

```bash
dotnet watch --project gateway/JoyleeBook.Gateway run --launch-profile http
```

Terminal 3 — Frontend:

```bash
dotnet watch --project frontend/JoyleeBook.Web run --launch-profile http
```

Mở http://localhost:5080. JavaScript của frontend vẫn gọi duy nhất Gateway tại `http://localhost:5081`; Gateway chuyển request Series tới code local và chuyển request của năm service còn lại tới các cổng Docker đã publish.

Kiểm tra nhanh đường đi qua Gateway:

```bash
curl -i http://localhost:5081/api/series/health
curl -i http://localhost:5081/api/chapters/health
curl -i http://localhost:5081/api/notifications/health
```

### 5. Đổi API đang phát triển

Ví dụ chuyển từ Series sang Chapters:

1. Nhấn Ctrl+C để dừng Series local.
2. Chạy lại Series bằng Docker.
3. Dừng Chapters container để giải phóng cổng `5103`.
4. Chuẩn bị `appsettings.Local.json` và chạy Chapters local.

```bash
docker compose -f docker-compose.yml -f docker-compose.hybrid.yml up -d series
docker compose -f docker-compose.yml -f docker-compose.hybrid.yml stop chapters
dotnet watch --project services/JoyleeBook.Chapters.Api run --launch-profile http
```

Frontend và Gateway local có thể giữ nguyên. Áp dụng tương tự với Authentication `5101`, Library `5104`, Community `5105` hoặc Notification `5106`.

### 6. Quay lại chế độ Docker đầy đủ

Nhấn Ctrl+C trong ba terminal local, sau đó chỉ dùng file Compose gốc:

```bash
docker compose up -d --build
```

Compose sẽ chạy lại Frontend, Gateway và cả sáu API trong Docker, đồng thời bỏ các ánh xạ cổng chỉ có trong file override. Named volume SQL vẫn được giữ nguyên.

### Giới hạn và lỗi thường gặp

- Không chạy đồng thời container và tiến trình local của cùng một API; cả hai sẽ tranh cùng cổng host.
- Không chạy Gateway trong Docker theo hướng dẫn này. `localhost:5102` bên trong Gateway container là chính container Gateway, không phải Series trên máy host.
- Không cho frontend gọi trực tiếp các cổng `5101`–`5106`; mọi request frontend vẫn đi qua Gateway và `wwwroot/js/api-client.js`.
- Docker chỉ cung cấp những endpoint đã có trong service. Nếu API nghiệp vụ của service khác chưa được triển khai, cần thống nhất HTTP contract rồi dùng mock server hoặc chờ service thật; health check thành công không có nghĩa CRUD đã tồn tại.
- Khi kết thúc, nhấn Ctrl+C cho ba tiến trình local. Có thể dùng `docker compose stop` để dừng container mà vẫn giữ dữ liệu SQL.

<a id="frontend-dev"></a>
## Chỉ sửa frontend

```bash
docker compose up -d # chạy các services và gateway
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
- **Missing ConnectionStrings:Database:** tạo đúng `appsettings.Local.json` trong project API hoặc truyền `ConnectionStrings__Database`; `.env` của Compose không tự truyền cho `dotnet watch`.
- **HTTP 503:** API đã trả lời nhưng không kết nối được database. Kiểm tra SQL healthy, sql-init thoát 0, database/login, mật khẩu và địa chỉ SQL. Không in toàn bộ config chứa bí mật khi gửi log.
- **HTTP 502/connection refused qua gateway:** API đích chưa chạy hoặc destination sai. localhost trong container là container đó; localhost trên gateway local là máy host.
- **Swagger 404:** kiểm tra Development trên API lẫn gateway. API trực tiếp dùng /swagger/index.html, gateway dùng /docs/<service>/swagger/index.html. Production 404 là đúng.
- **Lỗi CORS/mixed content:** frontend origin phải khớp Frontend:Origin; trang HTTPS phải gọi gateway HTTPS. CORS không phải cơ chế xác thực.
- **Address already in use:** dừng watch/container đang giữ cổng. Tránh chạy gateway/frontend local cùng port đã publish từ Docker.
- **Đổi SERVICES_DB_PASSWORD rồi login SQL lỗi:** chạy lại `docker compose run --rm sql-init` để đồng bộ sáu login, sau đó recreate API container hoặc khởi động lại tiến trình local. Không xóa volume để chữa lỗi mật khẩu.
- **Sửa code nhưng Docker vẫn bản cũ:** rebuild/recreate đúng service; restart không build code.
- **Test runner báo socket permission denied:** chạy trong môi trường cho phép socket local hoặc cấp quyền theo công cụ đang dùng; không sửa assertion để bỏ qua test.
- **Smoke không chạy ở hybrid/production:** quay về full Compose Development, đúng port và thư mục; xem điều kiện ở tests/README.md.

Nếu gặp lỗi, gửi tên chế độ chạy, lệnh, HTTP status và log đã che bí mật. Không dùng kết quả test lịch sử để kết luận bản hiện tại đã đạt.
