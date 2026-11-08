# Kiểm chứng JoyleeBook

## 2026-11-04 — Report Resolved ẩn nội dung và dọn pending report khi xóa

### Phạm vi

- Community gọi endpoint nội bộ của Series/Chapters để ẩn nội dung khi Admin/Censor chọn `Resolved`; `Dismissed` không đổi nội dung. Lỗi ẩn nội dung trả 503 và report vẫn `Pending`.
- Chapters/Series gọi Community để xóa report `Pending` trong transaction trước khi commit xóa nội dung; lỗi dọn report trả 503 và nội dung chưa bị xóa.
- Endpoint nội bộ mới dùng `X-Gateway-Key`, không qua Gateway. Compose thêm `Community__BaseUrl` cho Chapters; không thêm `depends_on` để tránh vòng phụ thuộc.
- Cập nhật mô tả dialog Resolved VI/EN và tài liệu kiến trúc/Community.
- Xóa file `GatewayHeaderAuthentiactionHandler.cs` (tên typo) trùng lớp với handler chuẩn; trước đó lớp global che lớp có namespace nên thiếu hằng số khóa.

### Build và cấu hình

- `dotnet build JoyleeBook.sln --no-restore -m:1`: thành công, 0 warning/0 error.
- `docker compose config --quiet`: thành công.
- Không có migration mới; không thay đổi schema.

### Chưa kiểm chứng runtime

- Chưa chạy Compose/API để xác minh ẩn Series/Chapter, transaction rollback khi Community lỗi, xóa report `Pending`, và giữ report `Resolved`/`Dismissed`.
- Chưa kiểm tra UI dialog Resolved và thông báo thành công trên browser.

## 2026-10-31 — Ghi nhận tương tác bất đồng bộ qua RabbitMQ (service Analytics mới)

### Phạm vi

- Service mới `services/JoyleeBook.Analytics.Api` (AnalyticsDb, port local 5111): `POST /api/analytics/events` chỉ publish `interaction.recorded.v1` lên RabbitMQ rồi trả 202; `InteractionConsumerWorker` ghi `InteractionEvents` theo lô; `GET /api/analytics/summary` cho Admin. Migration `InitialInteractionEvents`.
- Compose thêm `rabbitmq` (volume `rabbitmq-data`), `analytics`, `analytics-migrations`; coordinator `sqlserver` chờ thêm hai service này. `init.sql` thêm AnalyticsDb/login. `.env.example` thêm `RABBITMQ_USER`/`RABBITMQ_PASSWORD`; CI thêm placeholder cho `docker compose config`.
- Gateway: route `analytics-health`, `analytics-events` (public, rate limit chung 1200/phút), `analytics` (policy `admin`), cluster có `ForwardGatewayTrust`, Swagger `/docs/analytics`.
- Frontend: `IApiClient.PostInBackgroundAsync`, `IAnalyticsClient`, `ISeriesClient.LookupPublishedAsync`, `IInteractionTracker` + `InteractionTracking` + `interactions.js`; thuộc tính `data-jl-track` trên thẻ Series, nút đọc/đọc tiếp/lưu ở trang Series, mục lục chương, Xuất file, điều hướng/mục lục/lưu trong trình đọc; trình đọc ghi lượt đọc. Admin thêm trang `/interactions` và bản dịch `Admin/Interactions.json`.

### Build

- `dotnet build JoyleeBook.sln -c Release -m:1` (SDK 8 trong container `mcr.microsoft.com/dotnet/sdk:8.0`, máy không cài SDK): thành công, 0 warning/0 error. `dotnet ef migrations has-pending-model-changes` cho Analytics: không có thay đổi chưa migration.
- `docker compose config --quiet`: hợp lệ (với `RABBITMQ_PASSWORD` đặt qua biến môi trường).

### Database / container (Compose project riêng `jlanalyticstest`, volume mới, không dùng volume/`.env` dữ liệu thật; `RABBITMQ_PASSWORD` truyền qua biến môi trường shell)

- `docker compose -p jlanalyticstest up -d --build`: tám migration job, `sql-init` và `sqlserver` thoát 0; `rabbitmq` và `sqlserver-db` healthy. AnalyticsDb có `InteractionEvents` và `__EFMigrationsHistory` chứa `20261031082010_InitialInteractionEvents`. Log Analytics: consumer đã nhận từ `joyleebook.analytics.interactions`.
- Chưa chạy lại trên volume dữ liệu thật đã có (cần thêm `RABBITMQ_PASSWORD` vào `.env` trước).

### HTTP (qua Gateway `http://localhost:5081`)

- `GET /api/analytics/health` → 200 Healthy. Khách gửi 2 click → 202 `{"accepted":2}`; `demo.reader` gửi Read + Click → 202 trong 6–9 ms. Target sai → 400 `Analytics.InvalidTarget`; Read thiếu `chapterId` → 400 `Analytics.ChapterRequired`; `type` lạ → 400. Summary không token → 401, `demo.reader` → 403, `demo.admin` → 200 với số liệu khớp DB (`uniqueUsers` 1, `anonymousEvents`, `topSeries`, queue `consumers: 1`). Gọi thẳng `analytics:8080` trong mạng Compose không có `X-Gateway-Key` (kèm `X-User-*` giả) → 401.
- `RecordedAtUtc − OccurredAtUtc` ≈ 1 giây (cửa sổ gom lô của consumer).
- Dừng `sqlserver-db`: ingest ẩn danh vẫn 202 trong ~3 ms, health Analytics 503, message nằm trong queue (unacked, consumer retry). Request có token mất ~3 giây do Gateway gọi Authentication kiểm tra thu hồi token (Authentication cần SQL) — hành vi có sẵn, không thuộc Analytics. Bật lại SQL: 8/8 sự kiện được ghi, queue về 0, không trùng.
- Message sai hợp đồng publish qua Management API → consumer nack, vào `joyleebook.analytics.interactions.dead` (1 message).
- Dừng `rabbitmq`: ingest 503 `Analytics.QueueUnavailable` trong ~3 ms, health 503. Bật lại: ingest 202 và consumer tự đăng ký lại queue.
- Dừng SQL, gửi 3 sự kiện, restart `rabbitmq`, bật SQL: queue vẫn giữ 3 message (persistent) và cả 3 được ghi.

### Browser (Chrome, project `jlanalyticstest`)

- Public `/series` (khách): click thẻ Series → "Đọc từ chương đầu" → "Chương sau". DB nhận đúng 5 sự kiện: `series-card`, `series-read-first`, Read chương 1, `reader-next`, Read chương 2 (độ trễ tới DB ~4 giây = 3 giây gom ở frontend + 1 giây ở consumer); điều hướng không bị chặn.
- Admin `/interactions` (`demo.admin`): thẻ tổng quan, bảng theo ngày, top target có nhãn đã dịch, top Series hiển thị tên tra từ Series API, trạng thái queue. Đã sửa sau khi xem: ngày có giá trị 0 không vẽ vạch, chuỗi tiếng Anh của gợi ý queue.
- Chưa kiểm tra giao diện tiếng Việt và màn hình hẹp trên trình duyệt.

## 2026-10-28 — Xuất Series ra PDF/EPUB (service Export mới)

### Phạm vi

- Service mới `services/JoyleeBook.Export.Api` (không database, port local 5110): `POST /api/export/series/{seriesId}` với `format` (`pdf`/`epub`) và `chapterIds` (null = tất cả chương đã xuất bản, tối đa 300). PDF bằng QuestPDF (font Noto Serif nhúng), EPUB 3 bằng `ZipArchive` + `XmlWriter`.
- Chapters thêm endpoint nội bộ `POST /internal/chapters/export-content` (chỉ chương Published, không đi qua Gateway).
- Gateway: route `export`/`export-health`, cluster `export` có `ForwardGatewayTrust`; Compose thêm service `export`; Docker image cài `libfontconfig1`.
- Frontend: `IApiClient.PostForFileAsync`, `IExportClient`, `download.js`, nút "Xuất file" và dialog chọn định dạng/chương trên `/series/{id}` (Public), bản dịch `Reader/Export.json`.

### Build

- `dotnet build JoyleeBook.sln --no-restore -m:1`: thành công, 0 warning/0 error (chạy lại sau lần sửa cuối, xem bên dưới).
- `docker compose config --quiet`: hợp lệ. `docker compose build export`: thành công; container chạy `/health/live` 200.

### HTTP (service chạy local bằng dotnet: Authentication, Series, Chapters, Gateway, Export; SQL từ `docker compose up -d --build sqlserver`, volume có sẵn dữ liệu seed)

Qua Gateway `http://localhost:5081`, tài khoản seed `demo.reader`, series `33333333-…` (Hồi Ức Người Lữ Khách, 25 chương):

- `GET /api/export/health` → 200 `{"service":"Export","status":"Healthy"}`.
- `POST /api/export/series/{id}` `{"format":"pdf"}` → 200 `application/pdf`, `Content-Disposition: attachment; filename=hoi-uc-nguoi-lu-khach.pdf`, 77 trang; `pdfinfo` Title đúng, `pdftotext` đủ dấu tiếng Việt, mục lục có số trang, header/footer.
- `{"format":"epub","chapterIds":[2 id]}` → 200 `application/epub+zip`; `{"format":"epub"}` → 200 (34 entry, có ảnh bìa). Kiểm tra bằng Python `zipfile`: `mimetype` là entry đầu, stored, không extra field; mọi file XML/XHTML/OPF/NCX well-formed. Calibre `ebook-meta`/`ebook-convert` đọc được (Author hiển thị "Không xác định" do hạn chế đã nêu). Chưa chạy `epubcheck` (không có sẵn).
- Thiếu token → 401; `format: "docx"` → 400 `Export.InvalidFormat`; `chapterIds` lạ → 422 `Export.ChaptersNotInSeries`; `chapterIds: [Guid.Empty]` → 400 `Export.EmptySelection`; series nháp `e…01` → 404 `Export.SeriesNotFound`; gọi thẳng `localhost:5110` không `X-Gateway-Key` → 401; `POST /internal/chapters/export-content` qua Gateway → 404 (không có route).
- Chưa tái hiện 503 (tắt Chapters) và 400 `Export.TooManyChapters` với dữ liệu thật (seed tối đa 25 chương); hai nhánh này được kiểm tra bằng stub Series/Chapters (Python) khi chạy image Docker `joyleebook-export`: PDF/EPUB sinh đúng trong container, các mã 400/401/404/422 đúng.
- Lỗi đã phát hiện và sửa trong lúc kiểm chứng: EPUB có ảnh bìa trả 500 (`ZipArchive` chưa đóng entry ảnh trước khi tạo entry kế), tiêu đề seed "Chương 01: …" bị lặp tiền tố "Chương 1:", khoảng trắng thừa do `XmlWriter` thụt lề.
- Lần tải ảnh bìa đầu tiên bị timeout 5 giây (kết nối lạnh tới Cloudinary) nên file EPUB 2 chương không có bìa; lần sau 343 ms có bìa. Export vẫn trả 200 đúng thiết kế (bỏ bìa, ghi log Warning).

### Container

- `docker run joyleebook-export` với stub Series/Chapters: `/health/live` 200, PDF 200 (QuestPDF/SkiaSharp chạy được với `libfontconfig1`), EPUB 200.
- Chưa chạy full stack `docker compose up` sau thay đổi này.

### Browser

- Frontend Public chạy local (`dotnet run`), `GET /series/{id}` trả 200 và nạp `_content/JoyleeBook.Web.Shared/js/download.js`. **Chưa thao tác thực tế trên trình duyệt** (môi trường kiểm chứng không có trình duyệt tự động): cần kiểm tra thủ công nút "Xuất file" → dialog → chọn chương → tải PDF/EPUB; đăng xuất → bấm nút chuyển `/login?returnUrl=`.

### Hạn chế ghi nhận

- Endpoint nội bộ của Chapters không xác minh `X-Gateway-Key` (giống phần còn lại của Chapters); chỉ an toàn trong mạng Compose.
- File xuất không có tên tác giả (Series chỉ có `AuthorId`).
- Chưa có rate limit riêng cho export; mỗi request giữ toàn bộ file trong bộ nhớ ở Export và Blazor Server.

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


## 2026-10-04 — Report Series/Chapter trong Community

Phạm vi: `ContentReports`, POST report Series/Chapter, danh sách Admin/Censor, Gateway ingress trust cho Community, Chapter detail bổ sung AuthorId, dialog gửi report và trang `/admin/reports`. Giao diện giữ report comment qua API hiện có.

### Build và test

- `dotnet build JoyleeBook.sln --no-restore -m:1`: thành công, 0 warnings/errors.
- Trước khi gỡ test project, `tests/JoyleeBook.Community.Api.Tests` đã chạy 28/28 test thành công với `COMMUNITY_TEST_CONNECTION`; gồm validation, tự báo cáo, phân trang/overflow, lỗi HTTP target, caller cancellation, auth/role và SQL unique conflict. Project và reference trong solution đã được gỡ theo lựa chọn của người dùng; đây là kết quả lịch sử, bộ test này không còn trong checkout hiện tại.
- `docker compose config --quiet`: thành công. Chưa build lại Docker images hoặc chạy full stack Compose.
- `git -c core.whitespace=cr-at-eol diff --check`: qua; giữ line ending CRLF của solution.
- EF `has-pending-model-changes --no-build` xác nhận model Community khớp snapshot.

### Database và migrations

- Khởi động SQL container Development đang dừng, giữ nguyên named volume. CommunityDb trước lần kiểm chứng chưa có bảng nghiệp vụ hoặc migration history.
- Đã kiểm tra project/startup Community, target CommunityDb, login riêng `joyleebook_community` và migration diff trước khi áp dụng. Áp dụng đầy đủ chuỗi migrations bằng EF, không dùng EnsureCreated/EnsureDeleted.
- `AddContentReports` chỉ thêm bảng ContentReports và các index, không FK xuyên service. Khi kiểm chứng, `RepairCommentSeriesReference` chạy kiểm tra có điều kiện; chuỗi cũ đã có AddSeriesIdToComments nên không thay đổi bảng Comments. Sau đó Up/Down được làm rỗng trong checkout; ID migration đã áp dụng vẫn được giữ. Chưa chạy lại migration trên database với bản Up/Down rỗng.
- SQL test dùng hai DbContext ghi đồng thời cùng target/reporter: một insert thành công, một conflict được xử lý. DbContext mới đọc lại được snapshot; fixture được dọn theo đúng ReporterUserId do test tạo.
- Đây là kiểm chứng khởi tạo CommunityDb trống trên volume đang có các database khác; chưa kiểm chứng nâng cấp trên CommunityDb chứa dữ liệu nghiệp vụ cũ.

### HTTP thực tế qua Gateway

- Chạy dotnet runtime tạm: Authentication 15101, Series 15107, Chapters 15103, Community 15105, Gateway 15081, frontend 15080. JWT và Gateway keys chỉ nằm trong biến môi trường của các process QA, không ghi đè `.env` hoặc local config.
- Mật khẩu demo trong cấu hình không khớp account đã có. Không đổi tài khoản demo; tạo Admin/Reader/Author/Censor fixture riêng cho QA, đăng nhập qua Authentication thật và dùng JWT qua Gateway.
- POST Series/Chapter report trả 201; hai POST cùng target/reporter đồng thời trả 201/409. ReporterUserId lấy từ JWT dù body gửi ID khác. Chapter detail trả đúng AuthorId, report lưu đúng StoryId.
- Chặn tự báo cáo (400), Series/Chapter nháp và target không tồn tại (404); list thiếu JWT trả 401, Reader trả 403, Censor đọc được. Header X-User-Id/Role/X-Gateway-Key giả qua Gateway không nâng quyền; gọi trực tiếp Community giả danh Admin thiếu trust key trả 401.
- Danh sách ContentReports phân trang với pageSize=1, totalCount đúng; offset overflow trả 400. Swagger qua Gateway có Bearer và endpoints report mới.
- Tạo comment, report comment và đọc danh sách comment reports qua Gateway thành công, giữ contract HTTP 200 của các thao tác comment này.
- Restart riêng Community rồi đọc lại report: dữ liệu còn và CreatedAt có hậu tố UTC Z. Xóa mềm Series fixture: snapshot vẫn hiện trong danh sách, report mới vào Series đó bị 404.
- Dừng Series: gửi report trả 503, không tăng số bản ghi; danh sách report đã lưu vẫn đọc được.
- Đã dọn đúng account/content/report fixtures của lần test và dừng các process QA. SQL container được đưa về trạng thái dừng như ban đầu; giữ volume và schema đã migrate.

### Frontend và giới hạn

- Frontend build thành công; HTTP GET `/admin/reports` trả 200 cho trang SSR. Điều này chưa chứng minh UI Interactive Server đã hoạt động trong browser.
- Browser QA desktop/mobile, dialog, chuyển tab, focus/keyboard và giao diện Censor chưa chạy: công cụ trả `Browser is not available: iab`, inventory không có browser.
- Chưa có xử lý Resolved/Dismissed, tự ẩn nội dung hoặc notification. Report comment vẫn dùng bảng/luồng riêng như trước.


## 2026-10-04 — Một khóa trust chung cho Community và Notification

Theo yêu cầu cấu hình, Gateway chỉ đọc `GatewayTrust:Key`; Compose lấy cùng `GATEWAY_TRUST_KEY` cho Gateway, Community và Notification. Gateway chỉ gắn X-Gateway-Key cho hai cluster này. Các service khác chưa được bổ sung kiểm tra trust.

- Đồng bộ một khóa trust mới vào `.env` và ba file `appsettings.Local.json` ignored, giữ nguyên JWT/database settings và cấu hình khác. Khóa trust được tách khỏi JWT signing key; không ghi giá trị khóa vào tracked files hoặc log. Các file chứa khóa local có mode 0600.
- Build toàn solution: thành công, 0 warnings/errors. `docker compose config --quiet` và kiểm tra diff: qua. Kiểm tra cấu hình Compose đã resolve xác nhận chỉ community, gateway, notification nhận GatewayTrust__Key, và giá trị khớp cấu hình local.
- Smoke test dùng runtime Gateway 15281, Community 15205, Notification 15206 với khóa từ local settings thật. Hai API trả 401 khi thiếu/sai khóa; cùng khóa hợp lệ đi qua authentication tới validation request (400).
- Qua Gateway, JWT Admin ký bằng khóa QA với claim format của Authentication đi qua được cả hai API dù caller gửi trust key giả; Gateway thay header. JWT Reader không nâng quyền bằng X-User-Role giả (Notification trả 403).
- Một backend kiểm thử ở cluster Series xác nhận không nhận X-Gateway-Key hoặc danh tính giả từ caller.
- Kiểm tra trạng thái token và backend Series trong smoke test là loopback stubs. Lần này không truy cập SQL, không thay schema/dữ liệu và không chạy lại full stack Docker hoặc browser. Các process QA đã dừng.

## 2026-10-04 — Kiểm tra trước khi commit

- Giữ việc xóa test project theo lựa chọn của người dùng, gỡ reference và solution folder `tests` không còn sử dụng khỏi `JoyleeBook.sln`.
- Chạy lại `dotnet build JoyleeBook.sln --no-restore -m:1`: thành công, 0 warnings/errors. `docker compose config --quiet` và kiểm tra whitespace của diff đều qua.
- `.env` và các file `appsettings.Local.json` chứa khóa thật vẫn ignored, không đưa vào commit.
- Không chạy lại SQL/migrations, HTTP hoặc browser trong bước chuẩn bị commit; các kết quả phía trên thuộc lần kiểm chứng trước.
