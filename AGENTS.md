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
- Đặt controller trong `Controllers`, xử lý nghiệp vụ trong `Services`, interface trong `Services/Interfaces`, hợp đồng HTTP trong `DTOs`; `DbContext`, entity và mapping scaffold từ database nằm trong `Data` và `Entities` của service tương ứng.
- Dùng Database First: schema SQL Server được quản lý là nguồn sự thật. Không dùng EF Migrations hoặc `EnsureCreated` để tạo/cập nhật schema; thay đổi database bằng SQL script có version rồi scaffold lại đúng service.
- Không sửa trực tiếp file được scaffold nếu thay đổi cần tồn tại lâu dài; đặt code tùy chỉnh trong partial class/file riêng và luôn kiểm tra diff sau khi dùng `--force`.
- Bộ khung repository chưa chứa generated entity/DbSet của database nghiệp vụ hoàn chỉnh. Chỉ scaffold khi đã xác nhận đúng database, connection string và phạm vi bảng; không ghi đè code chưa hoàn thành.
- Theo phong cách C# hiện có: nullable, implicit usings, namespace theo project, async và CancellationToken cho thao tác I/O.

## Hợp đồng hạ tầng

- `/health/live` không phụ thuộc SQL; `/health/ready` và health API trả 503 khi database lỗi, không lộ connection string hay lỗi nội bộ.
- YARP giữ nguyên path API, bao phủ cả gốc và đường dẫn con. Prefix chính: auth, series, chapters, library, comments, notifications; xem appsettings để biết các nhóm route phụ.
- Swagger và route `/docs/<service>/swagger/...` chỉ bật trong Development. Bỏ tiền tố `/docs/<service>` khi proxy; giữ JSON tương đối `./v1/swagger.json` và OpenAPI server `/`.
- `Gateway:PublicUrl` phải truy cập được từ trình duyệt; `Frontend:Origin` phải khớp origin frontend. Không dùng DNS container làm URL JavaScript trên host.

## Lệnh kiểm tra thủ công

```sh
dotnet restore JoyleeBook.sln
dotnet tool restore
dotnet build JoyleeBook.sln --no-restore -m:1
docker compose config --quiet
docker compose up -d --build
```

- Chọn kiểm tra phù hợp thay đổi. Báo riêng kết quả build, HTTP/container và kiểm tra bằng trình duyệt.

## Docker và dữ liệu

- Frontend localhost:5080, gateway localhost:5081, SQL host localhost,14333. API local 5101–5106 theo thứ tự sáu service ở trên; trong Docker nghe 8080 và không publish API.
- Build context của 8 Dockerfile là gốc solution. Compose chạy SQL healthy → sql-init thành công → API; sql-init Exited (0) là bình thường.
- Docker dùng `.env`; API chạy local dùng `appsettings.Local.json` bị Git/Docker bỏ qua hoặc biến môi trường. Không in mật khẩu, commit file local, ghi bí mật vào appsettings được theo dõi hoặc đưa chúng vào image. Không chép đè `.env` đã tồn tại.
- Giữ named volume SQL và tính chạy lại an toàn của script init. Không dùng `docker compose down -v` hoặc xóa dữ liệu nếu người dùng chưa yêu cầu.
- `MSSQL_SA_PASSWORD` dùng riêng cho quản trị; sáu login service dùng chung `SERVICES_DB_PASSWORD` trong Development. `sql-init` đồng bộ mật khẩu sáu login đã tồn tại nhưng không đổi mật khẩu `sa` của volume cũ.
