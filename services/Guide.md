# Phát triển API trong JoyleeBook

## 1. Bắt đầu từ service đang có

Các API có database là Authentication, Series, Chapters, Library, Community, Notification và User (xem/sửa hồ sơ cá nhân). Series nằm tại `services/Joyleebook.SeriesService.Api`, assembly/project là `JoyleeBook.SeriesService.Api`; không tạo lại project khác chỉ vì khác chữ hoa/thường.

Đọc [README](../README.md#local), chuẩn bị SQL bằng `docker compose up -d --build sqlserver`, cấu hình file local rồi chạy project bằng dotnet/IDE. Chạy lại lệnh này sau khi nhận migrations mới; không sinh InitialCreate nếu service đã có migration.

Trước khi code, thống nhất nghiệp vụ thuộc service nào, endpoint/DTO/status, quyền truy cập và database/login đích. Mỗi API sở hữu entity, DbContext, migrations và database riêng.

## 2. Vị trí code và chiều phụ thuộc

- `Controllers`: bind/validate HTTP, lấy danh tính, gọi service và trả DTO/status.
- `DTOs`: request/response contract; không trả EF entity.
- `Services/Interfaces`, `Services`: interface và nghiệp vụ.
- `Repositories/Interfaces`, `Repositories`: truy vấn/lưu theo aggregate hoặc use case.
- `Entities`, `Data`: entity, DbContext và Fluent API.
- Migrations ở `Data/Migrations`, hoặc thư mục `Migrations` hiện có của Series.
- `HealthChecks`, `Properties/launchSettings.json`, `Program.cs`, Dockerfile phục vụ runtime.

Luồng: Controller → Service → Repository → DbContext → database của API. Service không trả IActionResult; controller không truy vấn DbContext. Repository không chứa nghiệp vụ/HTTP contract và không cần generic CRUD wrapper chỉ để bọc DbSet.

Dùng nullable reference types, async I/O và truyền CancellationToken xuyên các lớp. Thời gian lưu UTC; unique/index/constraint bảo vệ invariant ở database. Transaction chỉ thuộc database của service đó.

Nếu cần dữ liệu service khác, gọi HTTP; không ProjectReference tới application khác, không join hoặc foreign key xuyên database. Chỉ lưu ID theo contract đã thống nhất, ví dụ StoryId; tên Series không yêu cầu tự đổi các field hợp đồng.

## 3. Phát triển tính năng theo thứ tự

1. Xác định request/response, quyền và quy tắc nghiệp vụ, không suy quyền từ dữ liệu client gửi.
2. Thiết kế entity/DbContext và constraint; tạo migration nếu schema thay đổi.
3. Tạo DTO, repository và service; mapping entity sang DTO bằng code hoặc AutoMapper theo cách đang dùng.
4. Đăng ký DI; controller delegate nghiệp vụ và truyền CancellationToken.
5. Cấu hình Gateway/public-policy nếu thêm endpoint; FE gọi đường dẫn tương đối qua IApiClient.
6. Build, kiểm tra database và HTTP qua Gateway; kiểm thử browser khi có thay đổi giao diện.

Series có ví dụ thực tế tại [hướng dẫn Series](Joyleebook.SeriesService.Api/Guide.md). Không sao chép lại các ví dụ controller cũ thiếu Authorize hoặc kiểm tra ownership.

Validation có ba tầng: DTO kiểm tra hình dạng; service kiểm tra nghiệp vụ/quyền; database giữ invariant. Không bắt mọi exception rồi trả 400. Dùng 401 cho thiếu/sai danh tính, 403 cho thiếu quyền, 404 cho không tìm thấy, 409 cho xung đột; không đưa exception nội bộ ra response.

## 4. Tạo và áp dụng migration

Entity/configuration và migrations đã commit là nguồn sự thật Code First. Ví dụ sửa schema Series:

```bash
dotnet tool restore
dotnet restore JoyleeBook.sln
dotnet ef migrations add <MigrationName> \
  --project services/Joyleebook.SeriesService.Api \
  --startup-project services/Joyleebook.SeriesService.Api \
  --output-dir Migrations
```

Thay placeholder bằng tên mô tả thay đổi. Đọc migration, Designer và snapshot: đúng bảng/cột/index/nullable/constraint; xem kỹ drop/rename có thể mất dữ liệu. Không sửa hoặc xóa migration đã áp dụng; tạo corrective migration. Không dùng EnsureCreated/EnsureDeleted hoặc ghi connection string vào code/migration.

Sau khi kiểm tra, chạy `docker compose up -d --build sqlserver` để build bundle mới và áp dụng vào database. Nếu debug EF riêng, cấu hình Development/connection string đích bằng file local hoặc biến môi trường trước khi chạy:

```bash
DOTNET_ENVIRONMENT=Development ASPNETCORE_ENVIRONMENT=Development dotnet ef database update \
  --project services/Joyleebook.SeriesService.Api \
  --startup-project services/Joyleebook.SeriesService.Api
```

Xác nhận project, startup project, database và migration diff trước khi áp dụng. Lệnh mẫu shell dùng Bash/zsh/WSL; PowerShell cần cú pháp biến môi trường riêng. Với service khác, dùng project và thư mục migration của chính service đó. Staging/production dùng deployment job riêng trước khi nhận traffic, không migrate ở normal API startup.

## 5. Bổ sung service/schema để hai lệnh Compose tiếp tục hoạt động

Thực hiện đầy đủ [checklist README](../README.md#new-service). Với Chapters/Library/Community/Notification đã có database, chỉ thêm entity/migrations và migration job; không tạo lại database hoặc scaffold API.

Một service mới cần đủ ba phần: SQL initialization tạo database/login → migration job tạo/cập nhật bảng → API chờ coordinator. Thêm API vào Compose nhưng quên migration job sẽ tạo database rỗng mà không có bảng.

Dockerfile lấy solution root làm build context, restore local EF tool, publish API và build EF bundle trong SDK stage; target migrations copy bundle vào runtime image. Kế thừa cấu trúc Authentication/Series nhưng thay đúng project, assembly và DbContext. Bundle lỗi phải trả exit khác 0; không dùng cách nuốt lỗi rồi chạy seed.

Trong Compose, nối các dependency sau vào cấu hình hiện có:

- Migration job → sql-init với service_completed_successfully (sql-init chờ sqlserver-db healthy).
- Coordinator sqlserver → migration job với service_completed_successfully.
- API → coordinator sqlserver với service_completed_successfully.
- Gateway → API, đồng thời cấu hình destination Docker và route/policy.

Không để migration job chờ sqlserver coordinator vì sẽ tạo vòng phụ thuộc. Seed Development chạy lúc API startup (`if (app.Environment.IsDevelopment())`), giữ dữ liệu đã sửa và chỉ truy cập database sở hữu. `sql-init` chạy lại init.sql ở mọi lần `up`, nên database/login mới đến được volume đang có trước khi migration chạy.

Health live độc lập SQL; ready/service health trả 503 khi mất database. Swagger chỉ Development, API không publish port ra host trong full Docker. Khai báo local profile/cổng không trùng và file cấu hình mẫu không có secrets.

## 6. Kiểm chứng trước bàn giao

- Build/test phù hợp với phần sửa; không coi build là bằng chứng migration/HTTP.
- Volume mới: đúng database/login, bảng và __EFMigrationsHistory, jobs thoát 0.
- Volume cũ: chạy lại không mất dữ liệu, không seed trùng, migration không apply lại.
- HTTP qua Gateway: public, token thiếu/sai/thu hồi, role/ownership, thành công và lỗi nghiệp vụ.
- Xác thực direct ingress: hiện Series tin header caller; ghi rõ hạn chế, không coi request qua Gateway thành công là chứng minh API an toàn.
- Browser: thao tác thực tế nếu có UI; ghi rõ nếu chưa thực hiện.

Ghi kết quả theo từng lớp trong [Verification](../docs/Verification.md), không sử dụng kết quả cũ để chứng minh thay đổi mới.
