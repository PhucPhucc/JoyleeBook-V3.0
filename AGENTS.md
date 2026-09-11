# Hướng dẫn làm việc với JoyleeBook

## Thư mục và tài liệu

- Gốc solution là thư mục chứa file này và `JoyleeBook.sln`; chạy lệnh tại đây, không ở thư mục cha chứa `PLAN.md`.
- Đọc `README.md` để chạy dự án, `docs/Architecture.md` để hiểu kiến trúc và `docs/Verification.md` để biết phạm vi kiểm tra trước đây. Không coi kết quả cũ là bằng chứng cho thay đổi mới.
- Trao đổi và viết tài liệu bằng tiếng Việt; giữ nguyên tên project, API, field và thuật ngữ kỹ thuật cần thiết.

## Kiến trúc và phạm vi

- Dùng .NET 8 theo `global.json`: Razor Pages + JavaScript → YARP → 6 API → SQL Server.
- `frontend/JoyleeBook.Web`: Razor Pages và tài nguyên trong `wwwroot`; HTTP dùng chung ở `wwwroot/js/api-client.js`. Frontend gọi backend qua gateway, không truy cập database.
- `gateway/JoyleeBook.Gateway`: định tuyến và CORS; không chứa DbContext hoặc nghiệp vụ.
- `services/JoyleeBook.<Tên>.Api`: giữ đúng sáu tên Authentication, Series, Chapters, Library, Community, Notification. Các ứng dụng không tham chiếu project của nhau; giao tiếp qua HTTP.
- Mỗi API sở hữu DbContext, database và login riêng; không join bảng, tạo foreign key hoặc truy cập trực tiếp database của service khác. Dùng `SeriesId` khi liên kết truyện qua ranh giới service.
- Đặt controller trong `Controllers`, xử lý nghiệp vụ trong `Services`, interface trong `Services/Interfaces`, hợp đồng HTTP trong `DTOs`, entity trong `Entities`, cấu hình/migration trong `Data` của service tương ứng.
- Hiện tại là bộ khung hạ tầng, chưa có đăng nhập, CRUD, entity, DbSet hoặc migration. Chỉ bổ sung nghiệp vụ theo yêu cầu; giữ `.gitkeep` cho folder còn trống.
- Theo phong cách C# hiện có: nullable, implicit usings, namespace theo project, async và CancellationToken cho thao tác I/O.

## Hợp đồng hạ tầng

- `/health/live` không phụ thuộc SQL; `/health/ready` và health API trả 503 khi database lỗi, không lộ connection string hay lỗi nội bộ.
- YARP giữ nguyên path API, bao phủ cả gốc và đường dẫn con. Prefix chính: auth, series, chapters, library, comments, notifications; xem appsettings để biết các nhóm route phụ.
- Swagger và route `/docs/<service>/swagger/...` chỉ bật trong Development. Bỏ tiền tố `/docs/<service>` khi proxy; giữ JSON tương đối `./v1/swagger.json` và OpenAPI server `/`.
- `Gateway:PublicUrl` phải truy cập được từ trình duyệt; `Frontend:Origin` phải khớp origin frontend. Không dùng DNS container làm URL JavaScript trên host.

## Lệnh kiểm tra

```sh
dotnet restore JoyleeBook.sln
dotnet build JoyleeBook.sln --no-restore -m:1
dotnet test JoyleeBook.sln --no-build --no-restore -m:1
docker compose config --quiet
docker compose up -d --build
node tests/smoke.mjs --gateway-only
```

- Chọn kiểm tra phù hợp thay đổi. Sáu project xUnit kiểm tra hạ tầng qua WebApplicationFactory, không cần SQL thật; mỗi project chỉ tham chiếu API tương ứng.
- Smoke test cần Node.js 20+, Compose đang chạy và quyền Docker. `node tests/smoke.mjs` còn cần build Debug, `.env` khớp database, cổng 5101–5106 và 5181 trống để chạy ứng dụng local tạm thời.
- Báo riêng kết quả build/test, HTTP/container và kiểm tra bằng trình duyệt; không khẳng định đã bấm Try it out khi chỉ kiểm tra HTTP.

## Docker và dữ liệu

- Frontend localhost:5080, gateway localhost:5081, SQL host localhost,14333. API local 5101–5106 theo thứ tự sáu service ở trên; trong Docker nghe 8080 và không publish API.
- Build context của 8 Dockerfile là gốc solution. Compose chạy SQL healthy → sql-init thành công → API; sql-init Exited (0) là bình thường.
- Docker dùng `.env`; API chạy local dùng `appsettings.Local.json` bị Git/Docker bỏ qua hoặc biến môi trường. Không in mật khẩu, commit file local, ghi bí mật vào appsettings được theo dõi hoặc đưa chúng vào image. Không chép đè `.env` đã tồn tại.
- Giữ named volume SQL và tính chạy lại an toàn của script init. Không dùng `docker compose down -v` hoặc xóa dữ liệu nếu người dùng chưa yêu cầu.
- `MSSQL_SA_PASSWORD` dùng riêng cho quản trị; sáu login service dùng chung `SERVICES_DB_PASSWORD` trong Development. `sql-init` đồng bộ mật khẩu sáu login đã tồn tại nhưng không đổi mật khẩu `sa` của volume cũ.
- `tests/database-isolation.sql` tạo metadata kiểm thử trong SeriesDb; `tests/persistence-verify.sql` xác minh và dọn metadata đó sau restart. Chỉ chạy trong quy trình kiểm tra database có chủ đích.
