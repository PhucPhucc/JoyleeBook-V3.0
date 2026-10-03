# Kiểm chứng JoyleeBook

## 2026-10-02 — Đăng nhập thành công nhưng Studio/Admin chuyển về login

### Nguyên nhân và bản sửa

- Token đăng nhập thực tế có chữ ký khớp khóa local của Authentication nhưng không khớp Gateway. Authentication kiểm tra trạng thái tài khoản/token trả 204 và API users trực tiếp trả 200; qua Gateway trả 401 với lỗi chữ ký. Đã đồng bộ riêng `Jwt:Key` trong file local ignored của Gateway với Authentication, giữ nguyên cấu hình khác.
- Sau khi sửa khóa, route tác giả của Series trả 500: `AuthorizationPolicy named: 'series-authoring' was not found`. Đã đăng ký policy yêu cầu danh tính đã xác thực và role Author/Admin tại Series; không bổ sung xác thực JWT người dùng vào service.

### Build và HTTP

- Build riêng Series bằng `dotnet build ... --no-restore -m:1`, output QA tách biệt trong `/tmp`: thành công, 0 warnings/errors.
- Gateway QA cổng 15081 dùng khóa đã sửa, trỏ Series QA cổng 15107; Authentication và SQL dùng các ứng dụng/dữ liệu hiện có. Series QA chạy Production để bỏ qua Development seed. Không áp dụng migration hoặc thay đổi dữ liệu nghiệp vụ.
- Đăng nhập bằng admin cấu hình sẵn qua Gateway QA: 200. GET `/api/users`, `/api/series` và `/api/series/author/{id}` với token Admin: 200. Hai route bảo vệ trả 401 khi thiếu token; users trả 401 với token sai.
- Kiểm tra riêng policy/ownership Series QA bằng contract identity header hiện có: không identity trả 401, Reader trả 403, Author đọc danh sách của mình trả 200, Author đọc danh sách người khác trả 403. Đây là kiểm thử authorization trong service, không chứng minh nguồn identity header đáng tin cậy; giới hạn ingress Series trong Architecture vẫn còn.

### Giới hạn và áp dụng vào phiên đang chạy

- Không build/chạy lại toàn bộ Compose; SQL container hiện có tiếp tục hoạt động. Chưa kiểm thử giao diện bằng browser hoặc luồng đăng nhập thật của tài khoản Author.
- Đã dừng cả hai runtime QA. Gateway gốc cổng 5081 vẫn trả 401 vì giữ khóa cũ trong bộ nhớ. Cần khởi động lại Gateway và Series API từ terminal/IDE, sau đó đăng nhập lại để kiểm tra giao diện.

## 2026-09-30 — Notification schema và Docker migrations

Phạm vi: project `services/JoyleeBook.Notifications.Api`, migration `20260930104741_InitialNotifications`, job `notification-migrations` và dependency của coordinator `sqlserver`. Kiểm chứng trên named volume Development đang có dữ liệu; không tạo volume mới hoặc xóa database. Chưa viết API nghiệp vụ Notification.

### Build và cấu hình

- `dotnet tool restore`: thành công, dotnet-ef 8.0.20.
- `dotnet restore JoyleeBook.sln`: thành công; cần chạy ngoài sandbox sau khi lần chạy trong sandbox thất bại.
- `dotnet build JoyleeBook.sln --no-restore -m:1`: thành công, 0 warnings, 0 errors, đủ tám ứng dụng; SDK host 8.0.131.
- `dotnet ef migrations has-pending-model-changes --project services/JoyleeBook.Notifications.Api --startup-project services/JoyleeBook.Notifications.Api --context NotificationDbContext --no-build`: model khớp migration.
- `docker compose config --quiet`: thành công.
- `docker compose build notification`: thành công, runtime image dùng `JoyleeBook.Notifications.Api.dll` và user `app`.
- Khi tạo bundle trong image không có connection string runtime, EF báo không lấy được application service provider, sau đó dùng design-time factory và tạo bundle thành công. Connection string thật chỉ được truyền cho job lúc chạy.

### Migration và database thực tế

- Trước khi áp dụng, kết nối bằng `joyleebook_notification` xác nhận database đích là `NotificationDb` và chưa có bảng.
- Đã xem migration và snapshot: chỉ tạo bảng `Notifications`, khóa chính `Id`, index `IX_Notifications_UserId_CreatedAt`; không tạo foreign key hoặc truy cập database khác.
- Chạy `docker compose up -d --build sqlserver`: thành công. Authentication, Series, Chapters, Notification migration jobs và coordinator đều `Exited (0)`; `sqlserver-db` healthy.
- Truy vấn SQL sau khi chạy xác nhận `Id`, `UserId` là `uniqueidentifier`; `Type` là `int`; `Title`/`Message` là `nvarchar(200)`/`nvarchar(1000)`; `ReadAt` là `datetime2` nullable; `CreatedAt`/`UpdatedAt` là `datetime2` không nullable. Các cột khác không nullable.
- Index có đúng thứ tự `UserId`, `CreatedAt`; không có foreign key. `__EFMigrationsHistory` có đúng một dòng `20260930104741_InitialNotifications`, EF 8.0.20. Bảng `Notifications` rỗng, không seed.
- Chạy lại cùng lệnh: tất cả jobs tiếp tục thoát 0; Notification báo `No migrations were applied. The database is already up to date.` Lịch sử vẫn một dòng.
- Đối chiếu `COUNT_BIG(*)` và `CHECKSUM_AGG(BINARY_CHECKSUM(*))` từng bảng trong AuthenticationDb, SeriesDb, ChaptersDb trước/sau lần chạy đầu: không thay đổi. Sau lần chạy thứ hai, thống kê của cả bốn database không thay đổi. Dữ liệu nền có một UserAccount; Series, Chapters và RevokedAccessTokens đang rỗng. Đây là kiểm tra thống kê/checksum, không phải so sánh byte-by-byte hay bằng chứng bảo toàn dữ liệu trên mọi tình huống.

### HTTP, container và browser

- Luồng database-only không khởi động API/Gateway/frontend; chỉ SQL engine chạy lâu dài, các jobs đã thoát 0.
- Đã build runtime image Notification; chưa khởi động HTTP service, chưa kiểm thử endpoint hoặc browser trong lần này.
- Không thay đổi `.env`, SQL initialization, volume, Gateway routes hoặc cấu hình xác thực. Các thay đổi rename project có sẵn của người dùng được giữ nguyên.

Các kết quả trên chỉ phản ánh lần kiểm chứng này; không thay thế kiểm tra cho những thay đổi sau.

## 2026-09-30 — Ba API Notification, Gateway trust và ownership

Phạm vi: GET `/api/notifications/user/{userId}`, POST `/api/notifications`, PATCH `/api/notifications/{notificationId}/seen`, Gateway routes/policies và khóa `GatewayTrust:Key`. Schema và migration hiện có không thay đổi. Test project riêng được thêm vào solution; số ứng dụng/API giữ nguyên.

### Build, xUnit và cấu hình

- Restore solution thành công ngoài sandbox. Build solution gồm tám ứng dụng và test project thành công, 0 warnings, 0 errors.
- xUnit: 29 passed, 0 failed/skipped. Bao phủ role gửi, validation DTO/service, ownership, phân trang sai/overflow, timestamp UTC, markSeen lặp, kết quả của concurrent winner, TestServer authentication/controller và request giả header thiếu/sai Gateway key. Repository TestServer là fake; không dùng các test này để chứng minh SQL atomic update.
- Test runner trong sandbox bị chặn socket; chạy lại ngoài sandbox thành công.
- `docker compose config --quiet` thành công, kể cả khi `NOTIFICATION_GATEWAY_KEY` rỗng; database-only không bị buộc có khóa HTTP runtime.
- Build Docker images `notification`, `notification-migrations`, `gateway` thành công.
- EF `has-pending-model-changes --no-build` xác nhận model khớp migration. Bundle mới chạy bằng `docker compose run --rm --no-deps notification-migrations` thoát 0, báo database đã cập nhật, không áp dụng migration mới. Job không được truyền Gateway key.
- Tạo khóa riêng trong `.env` ignored bằng cách thêm biến còn thiếu, giữ các giá trị cũ. Cấu hình cùng khóa trong file local ignored của Gateway/Notification; giữ cấu hình khác. Các file secret được xác nhận Git ignored, không in secret hoặc đưa vào build context/image.

### HTTP qua Gateway với SQL thật

Chạy Authentication, Notification và Gateway từ các assembly Debug trên cổng QA tạm 15101, 15106, 15081; không dùng các cổng ứng dụng chuẩn của người dùng. SQL dùng named volume hiện có, không migrate trong HTTP startup.

- Admin đăng nhập qua Authentication/Gateway; tạo hai Reader fixture qua sign-up. Mọi thao tác nghiệp vụ qua Gateway dùng JWT thật, với kiểm tra trạng thái tài khoản từ Authentication.
- POST root: Admin gửi thành công 201; Reader giả role Admin trong header vẫn 403. Guid.Empty, enum 99, title/message trắng hoặc vượt giới hạn trả 400. Notification mới có ID server, ReadAt null, CreatedAt=UpdatedAt và timestamps UTC có hậu tố Z.
- GET: thiếu/sai JWT hoặc chỉ giả X-User-* trả 401. Người nhận lấy đúng ba notification qua các trang 2/1/0 items, totalCount=3 và thứ tự mới nhất trước; tham số sai và offset overflow trả 400. Reader khác và Admin đọc thông báo của người nhận đều 403.
- Caller có JWT hợp lệ nhưng gửi X-User-Id hoặc X-Gateway-Key giả vẫn nhận đúng danh tính/quyền sau Gateway stripping/forwarding. Request trực tiếp Notification chỉ giả X-User-* với khóa thiếu/sai trả 401.
- PATCH: Reader khác và Admin không phải người nhận trả 403; ID không tồn tại trả 404. Hai request đồng thời của người nhận đều 200, ReadAt/UpdatedAt bằng nhau. Request lặp giữ cả hai thời điểm, CreatedAt không đổi. SQL xác nhận ReadAt không null và bằng UpdatedAt.
- Dừng rồi khởi động lại riêng Notification: danh sách vẫn trả cùng nội dung và thời điểm đã xem, chứng minh persistence trên SQL trong tình huống đã kiểm thử.
- Service health qua Gateway, live/ready trực tiếp đều 200 khi SQL khả dụng. Swagger Development qua Gateway có đủ health và ba endpoint, OpenAPI server `/`.
- Vô hiệu hóa một Reader fixture qua Authentication API: JWT đã cấp cho account đó bị Gateway trả 401 ở request tiếp theo.
- Dọn đúng notification/account fixture vừa tạo; đối chiếu số bản ghi và checksum NotificationDb (kể cả migration history) và AuthenticationDb trước/sau không đổi. Đây là thống kê/checksum, không phải so sánh byte-by-byte hoặc chứng minh mọi tình huống concurrent khác.

### Trường hợp lỗi và giới hạn

- Runtime Notification Production tạm trên 15116 với SQL endpoint không truy cập được: `/health/live` 200; readiness và service health 503; API danh sách trả 500 ProblemDetails chung, không có detail, exception hoặc connection string trong response.
- Runtime thiếu GatewayTrust key thoát khác 0, không nhận request nghiệp vụ.
- Các tiến trình QA đã dừng. SQL ban đầu đang dừng, được khởi động để kiểm thử và dừng lại sau khi hoàn tất; named volume được giữ nguyên.
- Chưa chạy toàn bộ stack Docker hoặc browser/UI; HTTP đã kiểm chứng bằng runtime dotnet với SQL container thật và các image Docker đã build thành công.
- Phiên bản này chỉ lưu notification, chưa kiểm tra người nhận tồn tại và chưa tích hợp các kênh delivery.
