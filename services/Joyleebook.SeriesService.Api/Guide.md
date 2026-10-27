# Series API — hiện trạng và hướng dẫn phát triển

Project đã có trong solution: `services/Joyleebook.SeriesService.Api/JoyleeBook.SeriesService.Api.csproj`. Giữ đúng đường dẫn trên Linux; không chạy dotnet new để tạo thêm bản Series khác. Xem [hướng dẫn chung](../Guide.md) và [hai luồng chạy](../../README.md).

## 1. Chạy service hiện tại

Tại solution root:

```bash
docker compose up -d --build sqlserver
[ -f services/Joyleebook.SeriesService.Api/appsettings.Local.json ] || cp services/Joyleebook.SeriesService.Api/appsettings.Local.example.json services/Joyleebook.SeriesService.Api/appsettings.Local.json
```

Điền mật khẩu service đúng trong file local; connection string phải trỏ SeriesDb, login joyleebook_series, host localhost/127.0.0.1 và port 14333. Điền `GatewayTrust:Key` cùng giá trị với Gateway; thiếu khóa hoặc khóa ngắn hơn 32 UTF-8 byte thì API không khởi động. Sau đó:

```bash
dotnet watch --project services/Joyleebook.SeriesService.Api run --launch-profile http
```

API local ở 5107. Muốn gọi từ FE, chạy Authentication, Gateway và FE theo README. Demo/test toàn bộ dùng `docker compose up`.

## 2. Schema và migration

SeriesDb có bảng Series: Id, AuthorId, Title, Description, CoverImageUrl, Status, IsPublish, IsDeleted, CreatedAt, UpdatedAt. Entity/configuration trong project là nguồn sự thật, không dùng ví dụ tài liệu để ghi đè model hiện có.

Migrations nằm trong `Migrations`; `InitialSeriesSchema` đã có. Nhận code mới thì chạy database-only để apply bundle đã commit. Khi thay đổi schema, tạo migration mới:

```bash
dotnet ef migrations add <MigrationName> \
  --project services/Joyleebook.SeriesService.Api \
  --startup-project services/Joyleebook.SeriesService.Api \
  --output-dir Migrations
```

Restore tool trước nếu cần; kiểm tra migration/snapshot rồi chạy lại database-only với --build. Không sửa migration đã apply, không tạo FK sang AuthenticationDb hoặc truy vấn database service khác.

Dockerfile có target migrations dùng EF bundle. `SeriesDataSeeder` chạy lúc API startup ở Development: thêm 5 thể loại và hai Series mẫu của demo.author (`d0000000-0000-4000-8000-000000000002`, cùng ID với Authentication), chỉ thêm bản ghi thiếu, giữ nội dung đã sửa, chỉ truy cập SeriesDb. API startup không tự migrate.

## 3. Code và quyền truy cập

Controller → ISeriesService/SeriesService → ISeriesRepository/SeriesRepository → SeriesDbContext. DTOs ở Requests/Responses, AutoMapper ở Profiles, Result/Error ở Common.

- GET /api/series: public list chỉ có truyện xuất bản; Admin có thể đọc rộng hơn khi request mang danh tính hợp lệ.
- GET /api/series/{id}: public chỉ thấy truyện xuất bản; owner/Admin có thể xem bản nháp.
- GET /api/series/author/{authorId} và /api/series/{id}/author/{authorId}: Author/Admin và kiểm tra quyền tương ứng.
- POST /api/series: Author/Admin; controller lấy AuthorId từ danh tính, không tin AuthorId client.
- PUT/DELETE /api/series/{id}: Author/Admin; service kiểm tra owner hoặc Admin. Delete là soft delete.

Gateway xác thực JWT, xóa `X-User-*`/`X-Gateway-Key` do caller gửi, rồi gắn `X-Gateway-Key` (cluster `series` có metadata `ForwardGatewayTrust`) cùng `X-User-Id`, `X-User-Role`, `X-User-Name`. Series so khóa với `GatewayTrust:Key` (constant-time) trước khi tạo claims, rồi dùng role policy và ownership. Request trực tiếp chỉ có `X-User-*` bị 401; endpoint public vẫn đọc được khi ẩn danh. `GatewayTrust:Key` cùng giá trị `GATEWAY_TRUST_KEY` của Gateway, ít nhất 32 UTF-8 byte; local đặt trong `appsettings.Local.json` (xem file mẫu).

Swagger dùng scheme `Bearer`: mở `/docs/series/swagger/index.html` qua Gateway, bấm Authorize và chỉ nhập accessToken (không thêm tiền tố `Bearer`). Swagger trực tiếp ở cổng 5107 không xác thực được request cần đăng nhập.

Alias /api/authors/{authorId}/series còn trong controller nhưng Gateway đang đưa /api/authors sang cluster Story cũ. FE dùng các route /api/series chuẩn.

## 4. Result, DTO và CancellationToken

BaseApiController chuyển Result thành HTTP; lỗi NotFound/Validation/Conflict/Forbidden lần lượt thành 404/400/409/403 và ProblemDetails có errorCode. Controller không trả EF entity; DTO SeriesResponse là contract hiện tại.

Truyền CancellationToken từ controller qua service/repository tới EF async. Repository đọc/ghi database; service kiểm tra visibility/quyền và mapping. Khi thêm field, xem đồng thời entity/configuration, migration, request/response, mapping và model FE, không sửa riêng một tầng.

Frontend gọi `ISeriesClient → IApiClient → /api/series` qua Gateway; dữ liệu author dùng GetAuthorizedAsync. Không hardcode URL API 5107 trong FE.

## 5. Redis và phần chưa triển khai

ICacheService, RedisCacheService và package Redis còn trong project nhưng Program.cs chưa đăng ký cache và SeriesService không dùng cache. Không có Redis container trong hai luồng Compose, không cần cài Redis để chạy. Việc giữ hoặc xóa nhóm này nằm trong danh sách để team quyết định.

Không coi PagedResult/SeriesFilterRequest hoặc các ví dụ thiết kế cũ là endpoint phân trang/cache đang hoạt động. Kiểm tra controller/DTO/runtime trước khi thêm yêu cầu UI.

## 6. Kiểm chứng

```bash
curl -i http://localhost:5107/health/live
curl -i http://localhost:5107/health/ready
curl -i http://localhost:5081/api/series/health
curl -i http://localhost:5081/docs/series/swagger/v1/swagger.json
```

Swagger trực tiếp chỉ dùng Development; FE phải đi Gateway. Kiểm tra public/draft visibility, token thiếu/sai/thu hồi, Author đúng/sai owner, Admin, soft delete và dữ liệu seed sau khi chạy lại. Ghi riêng build, SQL, HTTP và browser; xem [Verification](../../docs/Verification.md).
