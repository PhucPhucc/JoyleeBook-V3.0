# JoyleeBook — hướng dẫn chạy và phát triển

JoyleeBook dùng .NET 8: Blazor Web App (Interactive Server) → YARP Gateway → các API → SQL Server. Tám API có database là Authentication, Series, Chapters, Library, Community, Notification, User (xem/sửa hồ sơ cá nhân) và Analytics (ghi nhận lượt đọc/lượt click bất đồng bộ qua RabbitMQ); Media (upload ảnh) và Export (xuất PDF/EPUB) không có database. Series là tên chính thức; thư mục thực tế là `services/Joyleebook.SeriesService.Api` (chú ý chữ hoa/thường).

JWT của request từ FE được xác thực tập trung tại Gateway để giảm xử lý và cấu hình lặp ở các service nghiệp vụ. Service nhận danh tính từ Gateway và kiểm tra quyền nghiệp vụ/ownership; không cần thêm bộ xác thực JWT vào từng service. Đường truyền danh tính nội bộ vẫn cần bảo đảm caller không thể giả làm Gateway; xem giới hạn hiện tại trong review.

Các lệnh trong tài liệu chạy tại thư mục chứa `JoyleeBook.sln` và `docker-compose.yml`. Team dùng hai luồng:

- [Demo/test toàn bộ](#docker): `docker compose up`.
- [Phát triển bằng dotnet/IDE](#local): `docker compose up -d --build sqlserver`, sau đó chạy các project cần thiết trên máy.

Xem [kiến trúc](docs/Architecture.md), [review và danh sách cân nhắc xóa](docs/Project-Review.md), [kết quả kiểm chứng](docs/Verification.md), [CI/CD và quy trình nhánh](docs/CI-CD.md).

<a id="setup"></a>
## 1. Chuẩn bị lần đầu

Cần Docker Engine/Desktop với Compose, quyền truy cập Docker daemon và khả năng chạy SQL Server Linux x86-64. Khi phát triển local, cài SDK .NET 8 theo `global.json`. Frontend không cần npm/Vite.

```bash
docker version
docker compose version
dotnet --list-sdks
[ -f .env ] || cp .env.example .env
chmod 600 .env
```

Mở `.env` và điền:

- `MSSQL_SA_PASSWORD`: mật khẩu quản trị SQL, chỉ dùng cho initialization.
- `SERVICES_DB_PASSWORD`: mật khẩu chung Development của tám login riêng, mỗi login chỉ có quyền trên database mình sở hữu.
- Hai mật khẩu SQL dài 16–128 ký tự, có chữ hoa, chữ thường, số; chỉ dùng `A-Z a-z 0-9 _ ! @ # % -`.
- `JWT_SIGNING_KEY`: ít nhất 32 UTF-8 byte; Authentication và Gateway dùng cùng giá trị.
- `GATEWAY_TRUST_KEY`: khóa chung ít nhất 32 UTF-8 byte cho Gateway, Community, Notification, Media, User, Series, Export và Analytics; chỉ cần khi chạy HTTP runtime, database-only không cần. Khóa này phải khác `JWT_SIGNING_KEY`. Xem [Community report](services/JoyleeBook.Community.Api/README.md).
- `RABBITMQ_PASSWORD` (bắt buộc) và `RABBITMQ_USER` (mặc định `joyleebook`): tài khoản RabbitMQ cho hàng đợi tương tác của Analytics. Chỉ được áp dụng khi volume `rabbitmq-data` được tạo lần đầu; đổi sau đó xem [Analytics](services/JoyleeBook.Analytics.Api/README.md#cấu-hình). Có thể sinh bằng `tr -dc 'A-Za-z0-9' </dev/urandom | head -c 32`.
- `CLOUDINARY_CLOUD_NAME`, `CLOUDINARY_API_KEY`, `CLOUDINARY_API_SECRET`: thông tin Cloudinary cho Media API (upload ảnh bìa/avatar). Bỏ trống thì stack vẫn chạy nhưng upload trả HTTP 503. Khi chạy Media bằng dotnet, điền section `Cloudinary` trong `appsettings.Local.json`.
- `ADMIN_USERNAME`/`ADMIN_PASSWORD`: tùy chọn tạo thêm admin riêng; để mật khẩu trống nếu không dùng.

Không commit, chia sẻ hoặc in nội dung `.env`/connection string. Không ghi đè file local đã có.

<a id="docker"></a>
## 2. Demo hoặc test toàn bộ bằng Docker

```bash
docker compose up
```

Lần đầu Compose build image còn thiếu. SQL engine `sqlserver-db` tạo database/login trước khi healthy; job Authentication chạy migrations và seed, tiếp đến Series. Chapters, Notification, Community, Library và User có migration jobs riêng. Coordinator `sqlserver` chờ tất cả migration jobs hoàn tất rồi các API, Gateway và FE được khởi động.

`authentication-migrations`, `series-migrations`, `chapters-migrations`, `notification-migrations`, `community-migrations`, `library-migrations`, `user-migrations`, `analytics-migrations` và `sqlserver` có trạng thái `Exited (0)` là thành công. `rabbitmq` là broker chạy lâu dài; coordinator chờ nó healthy. `sqlserver` là job điều phối, không phải SQL engine. API được khởi động sau migrations; Gateway chờ API started, chưa có bảo đảm API ready ngay lập tức.

- FE Public: http://localhost:5080 — danh sách truyện (cũng ở `/series`).
- FE Admin: http://localhost:5082 — quản lý người dùng, thể loại, báo cáo vi phạm (Admin, Censor).
- Gateway: http://localhost:5081.
- SQL từ host: `localhost,14333`; từ container: `sqlserver-db,1433`.
- API không publish cổng ra host trong Compose gốc.

Các API Authentication, Series, Chapters, Library, Community và Notification tự seed dữ liệu mẫu khi khởi động với `ASPNETCORE_ENVIRONMENT=Development` (Compose và `launchSettings.json` đều đặt sẵn), nên chỉ cần `docker compose up`; môi trường khác (mặc định Production khi không đặt biến) không seed. Dữ liệu gồm một tài khoản cho mỗi role và thêm 3 author (mật khẩu chung `DemoPassword123@`), mỗi author 3 Series kèm chương mẫu, lịch sử đọc, đánh giá và thông báo; xem đầy đủ ở [Seed data](docs/Seed-Data.md). Mở `/studio/series` sau khi đăng nhập author. Seed chỉ thêm bản ghi thiếu, giữ nguyên mật khẩu, quyền, trạng thái và nội dung đã sửa; đổi mật khẩu seed không reset tài khoản đã tồn tại.

Lệnh chạy foreground; Ctrl+C dừng các container. Khi chạy lại, dữ liệu trong named volume vẫn còn. Sau khi code/image thay đổi, xem [bảo trì](#maintenance): lệnh `up` không tự rebuild image đã tồn tại.

<a id="local"></a>
## 3. Phát triển bằng dotnet hoặc IDE

### Bước 1 — chuẩn bị SQL, database và bảng

```bash
docker compose up -d --build sqlserver
```

Chờ coordinator `sqlserver` thoát 0. Trong lần chạy riêng này chỉ SQL engine chạy lâu dài, không khởi động API/Gateway/FE.

```bash
docker compose ps -a
docker compose logs --tail=80 sqlserver-db authentication-migrations series-migrations chapters-migrations notification-migrations community-migrations library-migrations user-migrations analytics-migrations rabbitmq sqlserver
```

Lệnh tạo tám database/login, áp dụng migrations đã commit và bật RabbitMQ (`localhost:5672`, Management UI http://localhost:15672) cho Analytics. AnalyticsDb có `InteractionEvents`. UserDb có `UserProfiles` (hồ sơ được tạo lần đầu khi người dùng mở hồ sơ, từ Id/Username trong JWT; không chuyển dữ liệu hồ sơ cũ từ AuthenticationDb). AuthenticationDb có `UserAccounts`, `RevokedAccessTokens`, `RefreshTokens`; SeriesDb có `Series`; ChaptersDb có `Chapters`; NotificationDb có `Notifications`. Cả bốn database có `__EFMigrationsHistory`. CommunityDb có `Ratings`, `Comments`, `CommentReports`, `ContentReports` và migration history; LibraryDb chưa có bảng nghiệp vụ. Docker không tự tạo bảng chỉ vì có class entity.

Nếu trước đó đã chạy toàn bộ stack, chuyển chế độ theo [bảo trì](#maintenance); chọn `sqlserver` không tự dừng container khác.

### Bước 2 — cấu hình các project local

`dotnet run/watch` không tự đọc `.env`. Cấu hình database/JWT trong `appsettings.Local.json` của từng project; Git và Docker bỏ qua file này. Chỉ dùng file local cho Development.

Các project sau có sẵn mẫu; sao chép nếu file local chưa tồn tại:

```bash
[ -f services/JoyleeBook.Authentication.Api/appsettings.Local.json ] || cp services/JoyleeBook.Authentication.Api/appsettings.Local.example.json services/JoyleeBook.Authentication.Api/appsettings.Local.json
[ -f services/Joyleebook.SeriesService.Api/appsettings.Local.json ] || cp services/Joyleebook.SeriesService.Api/appsettings.Local.example.json services/Joyleebook.SeriesService.Api/appsettings.Local.json
[ -f gateway/JoyleeBook.Gateway/appsettings.Local.json ] || cp gateway/JoyleeBook.Gateway/appsettings.Local.example.json gateway/JoyleeBook.Gateway/appsettings.Local.json
[ -f services/JoyleeBook.Notifications.Api/appsettings.Local.json ] || cp services/JoyleeBook.Notifications.Api/appsettings.Local.example.json services/JoyleeBook.Notifications.Api/appsettings.Local.json
[ -f services/JoyleeBook.UserService.Api/appsettings.Local.json ] || cp services/JoyleeBook.UserService.Api/appsettings.Local.example.json services/JoyleeBook.UserService.Api/appsettings.Local.json
[ -f services/JoyleeBook.Analytics.Api/appsettings.Local.json ] || cp services/JoyleeBook.Analytics.Api/appsettings.Local.example.json services/JoyleeBook.Analytics.Api/appsettings.Local.json
```

Thay placeholder mật khẩu SQL bằng `SERVICES_DB_PASSWORD`; điền cùng `JWT_SIGNING_KEY` vào `Jwt:Key` của Authentication và Gateway. Điền cùng `GATEWAY_TRUST_KEY` vào `GatewayTrust:Key` của Gateway, Community, Notification, Media, User, Series, Export và Analytics (trong file local ignored hoặc biến môi trường `GatewayTrust__Key` của từng process). Series hiện không tự xác thực JWT, không cần JWT key trong cấu hình local.

Chapters và Library chưa có file mẫu. Community có mẫu khóa trust/URL HTTP tại `services/JoyleeBook.Community.Api/appsettings.Local.example.json`; bổ sung connection string theo cấu hình dưới đây. Tạo `appsettings.Local.json` trong project tương ứng, dùng mẫu sau và thay ba placeholder trước khi chạy:

```json
{
  "ConnectionStrings": {
    "Database": "Server=localhost,14333;Database=<DatabaseName>;User Id=<ServiceLogin>;Password=<SERVICES_DB_PASSWORD>;Encrypt=True;TrustServerCertificate=True;Connect Timeout=3"
  }
}
```

Database/login tương ứng:

- Authentication: `AuthenticationDb` / `joyleebook_authentication`.
- Series: `SeriesDb` / `joyleebook_series`.
- Chapters: `ChaptersDb` / `joyleebook_chapters`.
- Library: `LibraryDb` / `joyleebook_library`.
- Community: `CommunityDb` / `joyleebook_community`.
- Notification: `NotificationDb` / `joyleebook_notification`.
- User: `UserDb` / `joyleebook_user`.
- Analytics: `AnalyticsDb` / `joyleebook_analytics` (đã có mẫu, kèm `RabbitMq:Password` = `RABBITMQ_PASSWORD`).

Authentication, Chapters và Library chỉ nạp file local trong Development khi chưa có connection string. Community, Notification và User nạp local trong Development và ưu tiên biến môi trường. Gateway ưu tiên biến môi trường sau file local; Gateway/Series hiện vẫn nạp file local kể cả ngoài Development, và Series có thể ghi đè biến môi trường; xem [review](docs/Project-Review.md). Không sao chép file local sang môi trường triển khai.

FE không cần SQL/JWT secret: `Gateway:BaseUrl` là URL Blazor server gọi; trình duyệt không gọi Gateway. Local dùng `http://localhost:5081`; Compose dùng `http://gateway:8080`. `Frontend:Origin` của Gateway phải đúng `http://localhost:5080`.

### Bước 3 — chạy từng project

Mỗi dòng chạy trong một terminal riêng tại root, hoặc chọn project/profile `http` trong IDE:

```bash
dotnet watch --project services/JoyleeBook.Authentication.Api run --launch-profile http
dotnet watch --project services/Joyleebook.SeriesService.Api run --launch-profile http
dotnet watch --project services/JoyleeBook.Chapters.Api run --launch-profile http
dotnet watch --project services/JoyleeBook.Library.Api run --launch-profile http
dotnet watch --project services/JoyleeBook.Community.Api run --launch-profile http
dotnet watch --project services/JoyleeBook.Notifications.Api run --launch-profile http
dotnet watch --project services/JoyleeBook.UserService.Api run --launch-profile http
dotnet watch --project services/JoyleeBook.Analytics.Api run --launch-profile http
dotnet watch --project gateway/JoyleeBook.Gateway run --launch-profile http
dotnet watch --project frontend/JoyleeBook.Public run --launch-profile http
dotnet watch --project frontend/JoyleeBook.Admin run --launch-profile http
```

Có thể dùng `dotnet run --project <project> --launch-profile http` nếu không cần watch. Các profile đặt Development. Cổng: Authentication 5101, Series 5107, Chapters 5103, Library 5104, Community 5105, Notification 5106, Media 5108, User 5109, Export 5110, Analytics 5111, Gateway 5081, FE Public 5080, FE Admin 5082. Cổng 5102 thuộc cấu hình Story cũ, không có API hiện hành.

Chỉ chạy project cần phát triển và dependency cần thiết. Kiểm tra Author Studio cần Authentication, Series, Gateway và FE; muốn mọi dòng health đều Healthy thì chạy đủ các API. Trang hồ sơ cần Authentication, User, Gateway và FE. Ghi nhận tương tác và trang Admin `/interactions` cần RabbitMQ (đã bật bởi lệnh ở bước 1), Analytics, Gateway và FE; thiếu Analytics thì frontend vẫn chạy, chỉ bỏ qua việc ghi nhận. Frontend nghiệp vụ dùng Gateway.

### Bước 4 — kiểm tra luồng

```bash
curl -i http://localhost:5081/health/live
curl -i http://localhost:5081/api/series/health
curl -i http://localhost:5081/docs/series/swagger/v1/swagger.json
curl -i http://localhost:5081/api/series
```

Health API khác dùng `auth`, `chapters`, `library`, `comments`, `notifications`, `profiles`, `export`, `analytics`. Swagger Gateway dùng `/docs/<service>/swagger/index.html`, với service là authentication, series, chapters, library, community, notification, user, export, analytics; chỉ có trong Development.

Xuất bộ truyện ra PDF/EPUB: `POST /api/export/series/{seriesId}` (cần đăng nhập) với body `{ "format": "pdf" | "epub", "chapterIds": [...] | null }`; `chapterIds` rỗng nghĩa là mọi chương đã xuất bản, tối đa 300 chương mỗi lần. Xem [Export API](services/JoyleeBook.Export.Api/README.md).

Để test tạo chapter bằng Swagger khi chạy local:

1. Chạy Authentication, Chapters và Gateway; đăng nhập qua `POST http://localhost:5081/api/auth/sign-in` để lấy `accessToken`.
2. Mở `http://localhost:5081/docs/chapters/swagger/index.html`, chọn **Authorize** và chỉ dán `accessToken` (không thêm `Bearer`).
3. Gọi `POST /api/chapters` với `seriesId` của truyện cần thêm chương. Request URL phải là `http://localhost:5081/api/chapters`.

Swagger tự gửi `Authorization: Bearer <accessToken>`; Gateway xác thực rồi chuyển danh tính sang Chapters. Swagger trực tiếp tại cổng `5103` không xác thực Bearer token, nên POST có token vẫn trả 401. Không nhập token vào `X-User-Id` hoặc tự gửi header danh tính. Hiện `CreateAsync` gán `AuthorId` từ người gọi nhưng chưa kiểm tra Series tồn tại hoặc thuộc người gọi; kiểm tra này cần được bổ sung qua HTTP tới Series.

Khách xem truyện đã xuất bản; Author xem/sửa truyện của mình; Admin có quyền quản trị. Gateway kiểm tra JWT và trạng thái tài khoản/token với Authentication, loại bỏ header danh tính do client tự gửi. Series kiểm tra role/ownership nhưng hiện tin header từ caller trực tiếp: đây là lỗi cần sửa riêng, không phải ranh giới xác thực đã an toàn.

<a id="code-first"></a>
## 4. Thay đổi schema theo Code First

Entity, cấu hình DbContext và migrations đã commit là nguồn sự thật. Khi nhận code có migrations mới, chạy lại lệnh database-only có `--build`. Không tạo migration mới chỉ để chạy project.

Khi chính bạn thay đổi entity/configuration:

```bash
dotnet tool restore
dotnet restore JoyleeBook.sln
dotnet ef migrations add <MigrationName> \
  --project services/Joyleebook.SeriesService.Api \
  --startup-project services/Joyleebook.SeriesService.Api \
  --output-dir Migrations
```

Thay `<MigrationName>` bằng tên thay đổi; kiểm tra migration và snapshot trước khi commit. Với Series, giữ thư mục `Migrations`; Authentication, Chapters, Notification và User dùng `Data/Migrations`. Project Notification có tên số nhiều: `services/JoyleeBook.Notifications.Api`. Không sửa migration đã áp dụng, không dùng EnsureCreated/EnsureDeleted. Sau đó chạy lại `docker compose up -d --build sqlserver` để build/apply bundle mới, hoặc dùng `dotnet ef database update` có target project rõ ràng để debug riêng. Xem [hướng dẫn service](services/Guide.md).

Notification đã có migration `InitialNotifications` và `AddNotificationUrl`: bảng `Notifications` chứa `Id`, `UserId`, `Type`, `Title`, `Message`, `Url` (nullable, tối đa 500), `ReadAt`, `CreatedAt`, `UpdatedAt` và index `(UserId, CreatedAt)`. `ReadAt = null` nghĩa là chưa đọc; `Type` lưu số nguyên (`System = 0`, `SubmissionStatus = 1`, `Moderation = 2`). API cấp `Id` và thời gian UTC, hỗ trợ danh sách phân trang theo người nhận, Admin gửi và người nhận đánh dấu đã xem. Xem [Notification API](services/JoyleeBook.Notifications.Api/README.md); dữ liệu mẫu ở [Seed data](docs/Seed-Data.md).

<a id="new-service"></a>
## 5. Khi thêm service hoặc thêm schema cho service còn rỗng

Hiện hệ thống có tám API có database cùng Media và Export không có database. Checklist này áp dụng khi triển khai schema cho Library, hoặc khi team thống nhất mở rộng số service; không cần tạo lại các service đã có migrations. Service không có database (Media, Export) bỏ qua bước 2, 3 và phần migration job của bước 5.

1. **Project:** API .NET 8 thuộc `services`, thêm vào solution, cổng local riêng, health live/ready, Swagger Development, DTO/service/repository và DbContext riêng. Không tham chiếu project/database của API khác.
2. **Schema:** thiết kế entity/Fluent API; tạo migration có tên rõ ràng, kiểm tra diff và snapshot rồi commit. Không thêm SQL tạo bảng nghiệp vụ vào script initialization dùng chung.
3. **Database/login:** bổ sung `infrastructure/sqlserver/init.sql` theo mẫu idempotent đang có: tạo database/login/user còn thiếu, đồng bộ mật khẩu service, cấp quyền riêng database sở hữu. Dùng biến SQLCMD hiện có, không ghi mật khẩu literal. Với các database hiện có, không tạo lại.
4. **Dockerfile:** context là solution root; runtime image chạy API; target `migrations` chứa EF migration bundle, chạy một lần rồi thoát khác 0 khi lỗi. Tham khảo Dockerfile Chapters.
5. **Compose:** thêm API với connection string đúng database/login, SQL host `sqlserver-db,1433`. Thêm `<service>-migrations` dùng target migrations, chờ `sql-init: service_completed_successfully`, `restart: "no"`. Thêm job vào `sqlserver.depends_on` với `service_completed_successfully`; API chờ `sqlserver` theo cùng điều kiện. Migration job không được chờ coordinator, tránh vòng phụ thuộc.
6. **Seed:** nếu cần, tạo seeder trong `Data` và gọi lúc API startup trong `if (app.Environment.IsDevelopment())`; dùng ID cố định khớp fixture các service khác, chỉ thêm bản ghi thiếu, không ghi đè dữ liệu đã sửa, không truy vấn xuyên database.
7. **Gateway/FE:** thêm route gốc/con, cluster local và destination Docker, dependency Gateway, Swagger route Development. Chọn rõ endpoint public và policy cho endpoint bảo vệ; API kiểm tra ownership và danh tính đáng tin cậy. FE gọi qua `IApiClient`, không gọi API trực tiếp.
8. **Kiểm chứng:** kiểm tra config, chạy database-only trên volume mới rồi volume có dữ liệu; xác nhận bảng và `__EFMigrationsHistory`, job thoát 0, dữ liệu giữ nguyên. Chạy full stack, health, đăng nhập/quyền và thao tác FE qua Gateway. Ghi riêng kết quả build, SQL, HTTP và browser.

Job một lần `sql-init` chạy lại `init.sql` (idempotent) ở mọi lần `docker compose up`, sau khi `sqlserver-db` healthy và trước mọi migration job. Database/login mới trong `init.sql` vì vậy được tạo trên volume đang có mà không cần recreate `sqlserver-db`; team tiếp tục dùng hai lệnh chính.

<a id="maintenance"></a>
## 6. Bảo trì và xử lý lỗi

Các lệnh dưới đây phục vụ cập nhật/chuyển chế độ, không phải luồng chạy thứ ba.

- **Pull code mới nhưng Docker vẫn bản cũ:** `docker compose up --build` để rebuild full stack. `up` thông thường chỉ build image còn thiếu.
- **Chuyển Docker đầy đủ sang local:** `docker compose down` rồi `docker compose up -d --build sqlserver`. Giữ nguyên tên project và volume; không thêm `-v`.
- **Chuyển local sang Docker:** dừng các tiến trình dotnet đang giữ 5080/5081/5082, rồi `docker compose up`.
- **Dừng tạm:** `docker compose stop`; chạy lại với luồng đã chọn. Không xóa database hoặc volume để chữa lỗi.
- **Khởi tạo từ cấu hình cũ tên engine `sqlserver`:** down không `-v` một lần rồi up cấu hình mới; giữ tên project để giữ volume.
- **Thiếu connection string/JWT:** kiểm tra file local đúng project, thay hết placeholder; .env không tự truyền sang dotnet.
- **Thiếu bảng:** kiểm tra service đã có migration và migration job đã được coordinator chờ chưa; SQL healthy không chứng minh schema đầy đủ.
- **Seed lỗi:** xem log API (`docker compose logs <service>`); kiểm tra username mẫu bị trùng với tài khoản khác ID.
- **Đổi SERVICES_DB_PASSWORD:** `sql-init` đồng bộ service login ở lần `up` tiếp theo (hoặc chạy riêng `docker compose run --rm sql-init`); cập nhật cấu hình local và recreate API theo cấu hình mới. Không thay sa của volume đã có chỉ bằng sửa .env.
- **502:** API đích chưa ready/chưa chạy hoặc destination sai. Trong container, localhost là chính container.
- **503:** API có thể không kết nối được database; xem readiness, database/login và trạng thái migration.
- **401/403:** lần lượt kiểm tra token, trạng thái tài khoản, role và ownership; không tự thêm X-User-* để bỏ qua xác thực.
- **404 Swagger:** kiểm tra Development, đúng service và route. Không dùng route Story cũ.
- **CORS:** Frontend:Origin phải khớp scheme/host/port; CORS không phải cơ chế xác thực.
- **Cổng bận:** dừng container/process đang giữ cổng trước khi chuyển chế độ.

<a id="verification"></a>
## 7. Kiểm chứng và tài liệu

```bash
dotnet restore JoyleeBook.sln
dotnet tool restore
dotnet build JoyleeBook.sln --no-restore -m:1
docker compose config --quiet
```

Build thành công không chứng minh migrations đã apply hoặc HTTP/browser đã hoạt động. [Verification.md](docs/Verification.md) ghi từng lần kiểm chứng, không thay cho kiểm tra thay đổi mới.

- [Kiến trúc hiện tại](docs/Architecture.md) · [Review/phần có thể bỏ](docs/Project-Review.md).
- [Frontend Public](frontend/JoyleeBook.Public/README.md) · [Frontend Admin](frontend/JoyleeBook.Admin/README.md) · [Kiến trúc frontend](docs/Frontend-Architecture.md) · [Design System](frontend/JoyleeBook.Web.Shared/Design-System.md).
- [Gateway](gateway/JoyleeBook.Gateway/README.md) · [SQL initialization và seed](infrastructure/sqlserver/README.md) · [Seed data](docs/Seed-Data.md).
- [Phát triển service](services/Guide.md) · [Series](services/Joyleebook.SeriesService.Api/Guide.md).
- [Quy ước repository](AGENTS.md).

<a id="production"></a>
## Giới hạn môi trường

Hai luồng trên phục vụ Development/demo/test; Compose dùng SQL Developer và có seed demo. Production cần TLS, secret management, backup, mạng riêng và migration job được kiểm soát trước khi nhận traffic; tắt demo seed. Các vấn đề xác thực trong review chưa được sửa trong lần cập nhật tài liệu này.
