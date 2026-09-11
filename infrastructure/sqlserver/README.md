# SQL Server và sql-init

Hạ tầng local gồm SQL Server 2022 Developer và một container sql-init chạy một lần. [Hướng dẫn toàn hệ thống](../../README.md) · [Kiểm tra database](../../tests/README.md)

## Cơ chế khởi tạo

docker-compose.yml ở gốc solution mount named volume sql-data vào /var/opt/mssql. Healthcheck chạy SELECT 1 bằng sqlcmd. Khi SQL healthy, sql-init chạy /init/init.sh từ bind mount infrastructure/sqlserver.

init.sh kiểm tra `MSSQL_SA_PASSWORD` và `SERVICES_DB_PASSWORD` theo tập ký tự cho phép, truyền mật khẩu sa bằng `SQLCMDPASSWORD` rồi chạy init.sql với `-b` để lỗi SQL làm tiến trình thất bại. Không dùng mật khẩu làm tham số `-P`.

init.sql lần lượt kiểm tra/tạo database và login nếu thiếu; login đã tồn tại được đồng bộ về `SERVICES_DB_PASSWORD` khi mật khẩu khác. Script tạo user trong database và thêm `db_owner` chỉ trong database sở hữu. Nó không tạo bảng nghiệp vụ, không restore database hoàn chỉnh và không scaffold code C#. Sáu API đợi sql-init thoát 0.

- AuthenticationDb → joyleebook_authentication → SERVICES_DB_PASSWORD.
- SeriesDb → joyleebook_series → SERVICES_DB_PASSWORD.
- ChaptersDb → joyleebook_chapters → SERVICES_DB_PASSWORD.
- LibraryDb → joyleebook_library → SERVICES_DB_PASSWORD.
- CommunityDb → joyleebook_community → SERVICES_DB_PASSWORD.
- NotificationDb → joyleebook_notification → SERVICES_DB_PASSWORD.

MSSQL_SA_PASSWORD chỉ phục vụ quản trị/khởi tạo; không cấp sa cho API. `db_owner` là quyền Development để nhóm có thể triển khai script schema Database First trong đúng database sở hữu; production cần tách tài khoản triển khai schema khỏi tài khoản runtime và thu hẹp quyền.

## Vai trò trong quy trình Database First

Database/schema được quản lý là nguồn sự thật. `sql-init` chỉ chuẩn bị sáu database và login cho môi trường local; database mới từ named volume vẫn chưa có bảng nghiệp vụ. Trước khi scaffold hoặc chạy CRUD, restore database hoàn chỉnh của nhóm hoặc áp dụng đầy đủ bộ SQL script schema tương ứng.

Sau khi schema thay đổi, chạy `dotnet ef dbcontext scaffold` cho đúng API theo [hướng dẫn service](../../services/Guide.md#8-thứ-tự-triển-khai-một-chức-năng-mới). Không dùng EF Migrations hay `EnsureCreated` để cập nhật schema và không scaffold chéo database giữa các service.

## Chạy và kết nối local

Mọi lệnh ở trang này chạy tại **gốc solution**; từ thư mục infrastructure/sqlserver chạy `cd ../..`. Chuẩn bị .env theo [hướng dẫn](../../README.md#setup):

```bash
docker compose up -d sqlserver
docker compose run --rm sql-init
docker compose ps -a
docker compose logs --tail=100 sqlserver sql-init
```

Hai mật khẩu dài 16–128 ký tự, gồm chữ hoa/thường/số, chỉ dùng A-Z a-z 0-9 _ ! @ # % -. Dùng mật khẩu `sa` và mật khẩu service khác nhau. `.env` hiện có phải được giữ lại; không commit hoặc đưa vào image. Compose mount `:ro,z` để init chỉ đọc và chia sẻ nhãn SELinux trên host phù hợp.

Dùng SQL client với địa chỉ localhost,14333, SQL authentication, login database tương ứng. Container API dùng sqlserver,1433. Mẫu Series local:

```text
Server=localhost,14333;Database=SeriesDb;User Id=joyleebook_series;Password=<SERVICES_DB_PASSWORD>;Encrypt=True;TrustServerCertificate=True;Connect Timeout=3
```

TrustServerCertificate=True chỉ dành cho SQL local dùng chứng chỉ dev. Kiểm tra database đang có bằng quản trị, không xuất bí mật:

```bash
docker compose exec -T sqlserver bash -c 'export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"; /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -Q "SELECT name FROM sys.databases ORDER BY name"'
```

## Dừng, chạy lại và bảo toàn dữ liệu

```bash
docker compose stop sqlserver
docker compose start sqlserver
docker compose run --rm sql-init
```

Dừng SQL làm readiness các API lỗi; liveness vẫn chạy. Chờ SQL healthy trước khi kết luận health. docker compose down giữ named volume; down -v xóa volume và dữ liệu, không dùng để sửa lỗi cấu hình.

Chạy init lại an toàn với database/login đã tồn tại. Khi `SERVICES_DB_PASSWORD` thay đổi, init đồng bộ mật khẩu của sáu login rồi các API được recreate với connection string mới. `MSSQL_SA_PASSWORD` của volume cũ không được tự đổi; muốn xoay mật khẩu `sa` vẫn cần quy trình quản trị riêng. Backup/restore SQL phải có kế hoạch riêng; volume không thay thế backup.

## Kiểm tra

- `bash -n infrastructure/sqlserver/init.sh`: kiểm tra cú pháp shell, không chứng minh SQL chạy được.
- `docker compose config --quiet`: kiểm tra Compose mà không in cấu hình chứa mật khẩu.
- Kết nối thật: readiness và health API; xem README từng service.
- Quyền chéo và marker qua restart: [quy trình test SQL](../../tests/README.md). Có thay đổi metadata tạm, chỉ chạy trong dev và dọn đúng marker.

## Production

SQL Developer trong Compose không dùng production. Chuẩn bị SQL production được cấp phép phù hợp, chứng chỉ tin cậy, kết nối mạng riêng, backup/restore và sáu tài khoản runtime quyền tối thiểu. [Microsoft SQL Server FAQ](https://learn.microsoft.com/en-us/sql/linux/sql-server-linux-faq?view=sql-server-ver17).

Mẫu production trong [README tổng](../../README.md#production) dùng SQL quản trị bên ngoài, không chạy container sql-init này. init.sh hard-code sqlserver nên không dùng nguyên file để provision SQL từ xa. Quản trị viên có thể dựa trên init.sql để thiết kế quy trình tạo database/login riêng, kiểm soát secret và quyền. Schema Database First phải được triển khai bằng SQL script/DACPAC hoặc quy trình database được kiểm soát trước khi ứng dụng nhận traffic; không chạy reverse engineering trên server production.

## Lỗi thường gặp

- sql-init Exited (0): thành công, không cần giữ container chạy.
- sql-init exit khác 0: kiểm tra thiếu/mật khẩu không hợp lệ, SQL chưa truy cập được, quyền hoặc script lỗi.
- SQL unhealthy: xem log, quyền volume, tài nguyên và mật khẩu sa; image cần tài nguyên SQL cùng các ứng dụng.
- API 503 sau sửa .env: login SQL chưa đổi mật khẩu hoặc sai database/host. 
- Client host gọi sqlserver: tên này chỉ có trong mạng Compose, dùng localwhost,14333 trên host.
