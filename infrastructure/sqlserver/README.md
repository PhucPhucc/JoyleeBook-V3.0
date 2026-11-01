# Hai luồng Docker cho demo và phát triển local

Chạy lệnh từ gốc solution. Chuẩn bị `.env` một lần theo [.env.example](../../.env.example): hai mật khẩu SQL, và JWT signing key. Không commit file local hoặc in secret.

## 1. Chạy toàn bộ project

```bash
docker compose up
```

Compose tự build image chưa có, chuẩn bị database/schema/data rồi bật các API, gateway và Blazor. Frontend Public: http://localhost:5080; Admin: http://localhost:5082; gateway: http://localhost:5081. Để chạy nền và nhận code mới sau khi pull, dùng `docker compose up -d --build`.

Đây là demo/test tích hợp bằng Docker, dùng Development và SQL Developer. Production thật cần cấu hình TLS, secret, backup, SQL được cấp phép và deployment job riêng; không seed tài khoản demo.

## 2. Chỉ chuẩn bị database cho code local

```bash
docker compose up -d --build sqlserver
```

Một lệnh tạo tám database/login, áp dụng migrations đã commit và bật RabbitMQ cho Analytics; dữ liệu mẫu được thêm khi các API khởi động ở Development (Docker hoặc dotnet/IDE). Không bật API/gateway/Blazor mới; nếu các ứng dụng đã chạy từ trước, lệnh này không tự dừng chúng. Giữ `--build` để không dùng migration image cũ sau khi pull.

Chuỗi phụ thuộc: `sqlserver-db` healthy → `sql-init` → `authentication-migrations`, `series-migrations`, `chapters-migrations`, `notification-migrations`, `community-migrations`, `library-migrations`, `user-migrations` và `analytics-migrations` chạy độc lập. `sqlserver` chờ tất cả migration jobs thành công và `rabbitmq` healthy rồi thoát 0; các API container chỉ khởi động sau coordinator. Kiểm tra khi cần:

```bash
docker compose ps -a
docker compose logs --tail=80 sqlserver-db authentication-migrations series-migrations chapters-migrations notification-migrations community-migrations library-migrations user-migrations analytics-migrations rabbitmq sqlserver
```

`sqlserver` là service điều phối chạy một lần, không phải SQL engine; `Exited (0)` là thành công. Lỗi migration/seed chặn hoàn tất và chặn API startup. SQL thật là `sqlserver-db`, giữ cổng host `localhost,14333`; container dùng `sqlserver-db,1433`.

Nếu đang chạy toàn bộ stack, `up sqlserver` không tắt các API đã chạy. Chuyển sang local bằng `docker compose down` (không `-v`) rồi chạy lệnh database-only.

## Dữ liệu mẫu và quyền sở hữu

Danh sách tài khoản, Series, lịch sử đọc, đánh giá và thông báo mẫu: [Seed data](../../docs/Seed-Data.md).

- AuthenticationDb / joyleebook_authentication: bảng UserAccounts, RevokedAccessTokens, __EFMigrationsHistory; một tài khoản demo cho mỗi role (Reader/Author/Admin/Censor) và thêm `demo.author2`–`4`, dùng chung mật khẩu `DemoPassword123@`, lưu hash ASP.NET Core Identity.
- SeriesDb / joyleebook_series: bảng Series và __EFMigrationsHistory; 5 thể loại và 12 Series (mỗi author 2 xuất bản + 1 bản nháp).
- ChaptersDb / joyleebook_chapters: bảng Chapters và __EFMigrationsHistory; 25 chương cho hai Series đầu của demo.author, 5 chương cho các Series xuất bản khác, 3 chương nháp cho mỗi bản nháp.
- LibraryDb / joyleebook_library: tiến độ đọc và chương đã hoàn thành của reader/author demo; Library lấy chapter qua HTTP Chapters API lúc seed.
- NotificationDb / joyleebook_notification: bảng Notifications và __EFMigrationsHistory; mỗi tài khoản demo có ít nhất 2 thông báo. Project/Dockerfile nằm trong `services/JoyleeBook.Notifications.Api`; tên Compose service vẫn là `notification`.
- UserDb / joyleebook_user: bảng UserProfiles và __EFMigrationsHistory; không có demo seed; hồ sơ được tạo ở lần truy cập đầu tiên từ danh tính trong JWT.
- CommunityDb / joyleebook_community: đánh giá sao mẫu cho các Series đã xuất bản; không seed bình luận/báo cáo.

Seed dùng ID cố định; chỉ thêm bản ghi thiếu, không sửa bản ghi đã có, kể cả nội dung, mật khẩu, role, trạng thái hoặc soft delete (ngoại lệ: Series/Chapters mẫu của bản seed cũ có AuthorId giả `22222222-…` được chuyển sang demo.author). Username mẫu trùng tài khoản khác ID làm Authentication khởi động thất bại thay vì gán truyện nhầm chủ. Authentication, Series, Chapters và Library dùng chung ID mẫu, mỗi service chỉ truy cập database mình sở hữu.

Seed chỉ chạy khi `ASPNETCORE_ENVIRONMENT=Development`, không cần cờ bật/tắt. Tuỳ chọn ADMIN_PASSWORD/ADMIN_USERNAME (truyền vào service `authentication`) tạo thêm admin riêng ở mọi môi trường khi được cấu hình.

Seed chạy lúc API startup trong `if (app.Environment.IsDevelopment())` của từng service. Migration bundles áp dụng schema; không dùng EnsureCreated/EnsureDeleted hay tự sinh migrations khi clone.

## SQL startup, dữ liệu cũ và bảo mật

`start.sh` khởi động SQL, chờ tempdb và các database online rồi chạy `init.sql`. Deadline 180 giây; lỗi làm container thoát khác 0. Healthcheck chỉ báo healthy sau initialization thành công. Tín hiệu dừng được chuyển tới SQL; dấu hiệu sẵn sàng bị xóa mỗi startup.

Script tạo database/login/user còn thiếu và đồng bộ mật khẩu service; mỗi login có db_owner chỉ trong database của mình (Development). Hai mật khẩu SQL dài 16–128 ký tự, có chữ hoa/thường/số và chỉ dùng A-Z a-z 0-9 _ ! @ # % -. Mật khẩu sa truyền qua SQLCMDPASSWORD; SQL error output của init bị ẩn để tránh lộ nội dung CREATE/ALTER LOGIN. Không đổi mật khẩu sa của volume cũ.

Named volume `sql-data` giữ nguyên. `docker compose down` chỉ gỡ container/network; không dùng `down -v` vì sẽ xóa dữ liệu mà vẫn không rebuild image. `restart` không nạp lại .env. Sau khi đổi mật khẩu service, dùng lệnh up để recreate rồi cập nhật cấu hình API local tương ứng.

Nếu nâng cấp từ Compose cũ có SQL engine tên `sqlserver`, chạy `docker compose down` một lần trước khi dùng cấu hình mới để giải phóng cổng 14333. Giữ nguyên tên Compose project để tái sử dụng đúng volume.

Job một lần `sql-init` chạy lại `init.sql` ở mọi lần `docker compose up`, sau khi `sqlserver-db` healthy; mọi migration job chờ job này thoát 0. Có thể chạy riêng bằng `docker compose run --rm sql-init`.

## Kiểm chứng

Khi thêm service hoặc schema cho một API còn rỗng, làm theo [checklist thêm service](../../README.md#new-service): database/login trong init.sql, migrations trong API sở hữu, migration target/job và dependency của coordinator. Không tạo bảng nghiệp vụ trong init.sql.

Sửa init.sql trong bind mount khi SQL engine đang chạy không làm entrypoint chạy lại, nhưng `sql-init` áp dụng thay đổi ở lần `up` tiếp theo trước các migration job. Plain `docker compose up` cũng không tự rebuild image hiện có; các ngoại lệ bảo trì nằm trong [README](../../README.md#maintenance).

Xem [Verification.md](../../docs/Verification.md). Kiểm tra cú pháp bằng `bash -n infrastructure/sqlserver/start.sh infrastructure/sqlserver/init.sh` và cấu hình bằng `docker compose config --quiet`. Kiểm chứng SQL, migration, HTTP và browser được ghi riêng; không coi build thành công là bằng chứng runtime.
