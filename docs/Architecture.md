# Kiến trúc JoyleeBook

Tài liệu chuyển từ `outputs/Architecture.md` của bản thiết kế gốc. Các phần nghiệp vụ bên dưới là định hướng mở rộng, chưa được triển khai trong bộ khung .NET 8 này.


## 1. Kiến trúc tổng thể

- **Frontend:** ASP.NET Core Blazor Web App trên .NET 8, dùng Interactive Server Components và JavaScript.
- **Gateway:** ASP.NET Core + YARP, nhận request API từ frontend và chuyển tới service phù hợp.
- **Backend:** 6 project ASP.NET Core Web API độc lập: Authentication, Story, Chapters, Library, Community, Notification.
- **Database:** một SQL Server container chứa 6 database riêng, mỗi service sở hữu một database.
- **Docker Compose:** cấu hình và khởi động toàn bộ hệ thống.

```text
Trình duyệt --> Blazor Web App: render component và tải CSS, JavaScript
JavaScript --> YARP Gateway
                  ├── Authentication API --> AuthenticationDb
                  ├── Story API         --> StoryDb
                  ├── Chapters API       --> ChaptersDb
                  ├── Library API        --> LibraryDb
                  ├── Community API      --> CommunityDb
                  └── Notification API   --> NotificationDb

Các database nằm trong cùng SQL Server container.
```

Các service có thể build, chạy và triển khai độc lập. Mỗi service chỉ truy cập trực tiếp database của mình; khi cần dữ liệu service khác thì gọi API, không join bảng hoặc tạo foreign key xuyên database. Việc dùng chung SQL Server là lựa chọn hạ tầng cho đồ án, đồng nghĩa các database cùng phụ thuộc vào instance này.

Gateway không xử lý nghiệp vụ hoặc truy cập database. Các Blazor component gọi backend qua gateway; frontend không truy cập trực tiếp database.

## 2. Cấu trúc repository

```text
JoyleeBook/
├── JoyleeBook.sln
├── docker-compose.yml
├── .env.example
├── .gitignore
├── README.md
├── docs/
│   └── Architecture.md
│
├── frontend/
│   └── JoyleeBook.Web/
│
├── gateway/
│   └── JoyleeBook.Gateway/
│
├── services/
│   ├── JoyleeBook.Authentication.Api/
│   ├── JoyleeBook.Story.Api/
│   ├── JoyleeBook.Chapters.Api/
│   ├── JoyleeBook.Library.Api/
│   ├── JoyleeBook.Community.Api/
│   └── JoyleeBook.Notification.Api/
│
```

- **8 project ứng dụng:** 1 frontend, 1 gateway, 6 backend service.
- **9 container dự kiến:** 8 ứng dụng và SQL Server.
- Mỗi project ứng dụng có Dockerfile riêng; SQL Server dùng image có sẵn và volume lưu dữ liệu.
- Compose khai báo build, cổng, mạng, biến môi trường và volume. `.env.example` chỉ chứa cấu hình mẫu.

### Phạm vi của từng service

- **Authentication:** tài khoản, đăng nhập, hồ sơ và quản lý vai trò. Các API nghiệp vụ vẫn kiểm tra quyền thực hiện thao tác.
- **Story:** thông tin truyện, tác giả, thể loại, tìm kiếm và trạng thái truyện.
- **Chapters:** chương, nội dung, thứ tự và xuất bản chương; liên kết truyện qua `StoryId`.
- **Library:** tủ sách, theo dõi, lịch sử và tiến độ đọc.
- **Community:** bình luận, đánh giá và báo cáo nội dung vi phạm.
- **Notification:** thông báo cá nhân, số lượng chưa đọc và đánh dấu đã đọc.

## 3. Cấu trúc project Blazor Web App

Frontend hiện dùng theme MudBlazor chung và semantic CSS tokens. Layout đặt trong `Components/Layout`, control dùng lại trong `Components/Shared`, route/state trong `Components/Pages`. Series list/detail gọi `ISeriesService → IApiClient → gateway /api/series`; API Series local hiện ở port 5107. Xem [hướng dẫn frontend](../frontend/JoyleeBook.Web/FRONTEND_GUIDE.md) cho cấu trúc triển khai hiện tại; sơ đồ sáu service phía trên mô tả scaffold gốc.


```text
JoyleeBook.Web/
├── JoyleeBook.Web.csproj
├── Program.cs
├── appsettings.json
├── appsettings.Development.json
├── Dockerfile
│
├── Components/
│   ├── Pages/
│   │   ├── ReadingBook/
│   │   ├── Chapter/
│   │   ├── Category/
│   │   └── User/
│   ├── Layout/
│   └── Shared/
├── App.razor
├── _Imports.razor
│
├── wwwroot/
│   ├── css/
│   ├── images/
│   └── js/
│       ├── api-client.js
│       ├── story.js
│       ├── reader.js
│       └── notifications.js
│
└── Properties/
    └── launchSettings.json
```

- `.razor`: Blazor page và component, kết hợp markup với C#.
- `App.razor`: root component, router và HTML shell của ứng dụng.
- `Components/Layout` và `Components/Shared`: layout và component dùng chung.
- `wwwroot`: tài nguyên tĩnh; JavaScript hỗ trợ tương tác và gọi API qua gateway khi cần.
- `Program.cs`: đăng ký Razor Components, Interactive Server render mode và MudBlazor.
- `api-client.js`: tập trung địa chỉ gateway và cách gửi/nhận HTTP dùng chung.
- Frontend không chứa DbContext hoặc truy cập SQL Server.

## 4. Cấu trúc project Gateway

```text
JoyleeBook.Gateway/
├── JoyleeBook.Gateway.csproj
├── Program.cs
├── appsettings.json
├── appsettings.Development.json
├── Dockerfile
│
└── Properties/
    └── launchSettings.json
```

- `Program.cs`: đăng ký YARP và middleware cần thiết.
- `appsettings*.json`: routes, clusters và địa chỉ backend theo môi trường.
- Không có entity nghiệp vụ, DbContext hoặc công cụ quản lý schema.

Định hướng phân tuyến:

```text
/api/auth/...          --> Authentication API
/api/users/...         --> Authentication API
/api/story/...        --> Story API
/api/authors/...       --> Story API
/api/categories/...    --> Story API
/api/chapters/...      --> Chapters API
/api/library/...       --> Library API
/api/comments/...      --> Community API
/api/reviews/...       --> Community API
/api/reports/...       --> Community API
/api/notifications/... --> Notification API
```

Các tiền tố trên cần bao phủ cả đường dẫn gốc và đường dẫn con khi cấu hình YARP. Với cách phân tuyến này, lấy chương theo truyện có thể dùng `GET /api/chapters?storyId=...`; không đặt endpoint Chapters dưới `/api/story/...` nếu chưa cấu hình route cụ thể ưu tiên hơn.

## 5. Service mẫu — Story API

```text
JoyleeBook.Story.Api/
├── JoyleeBook.Story.Api.csproj
├── Program.cs
├── appsettings.json
├── appsettings.Development.json
├── Dockerfile
│
├── Controllers/
│   ├── StoryController.cs
│   ├── AuthorsController.cs
│   └── CategoriesController.cs
│
├── Services/
│   ├── Interfaces/
│   │   └── IStoryService.cs
│   └── StoryService.cs
│
├── DTOs/
│   └── Story/
│       ├── CreateStoryRequest.cs
│       ├── UpdateStoryRequest.cs
│       └── StoryResponse.cs
│
├── Entities/
│   ├── NovelStory.cs       # generated từ StoryDb
│   ├── Author.cs            # generated từ StoryDb
│   └── Category.cs          # generated từ StoryDb
│
├── Data/
│   └── StoryDbContext.cs   # generated từ StoryDb
│
└── Properties/
    └── launchSettings.json
```

- **Controllers:** tiếp nhận HTTP request, gọi lớp xử lý và trả response.
- **Services:** quy tắc nghiệp vụ của service.
- **DTOs:** hợp đồng dữ liệu đầu vào/đầu ra; không trả trực tiếp EF entity.
- **Entities:** mô hình dữ liệu nội bộ được scaffold từ database; có thể dùng partial class ở file riêng cho phần mở rộng không được ghi đè.
- **Data:** generated DbContext và mapping scaffold riêng từ `StoryDb`; không chứa EF Migrations.
- **Program.cs:** cấu hình dependency injection, database, xác thực và pipeline API.
- **Dockerfile:** build/publish và đóng gói service thành image độc lập.

Các service khác áp dụng cấu trúc tương tự, sở hữu database riêng và chỉ scaffold `DbContext`/entity từ database đó. Folder `Services/` bên trong project chứa lớp nghiệp vụ; **toàn bộ project `JoyleeBook.Story.Api` mới là một microservice**.

Tên gọi đã thống nhất: `Authentication` thay cho `Identity`, `Story` thay cho `Catalog`, `Chapters` thay cho `Content`. Các ví dụ mới dùng `StoryId` làm ID truyện; `Library`, `Community`, `Notification` giữ nguyên.

## 6. Bộ khung hiện tại

Kiến trúc mục tiêu và hướng dẫn triển khai RabbitMQ cho các luồng bất đồng bộ được trình bày riêng trong [RabbitMQ.md](RabbitMQ.md). RabbitMQ chưa được tích hợp vào bộ khung hiện tại.

Solution có 8 ứng dụng. Repository chưa chứa generated entity/DbSet của database nghiệp vụ hoàn chỉnh; chưa có CRUD hoặc đăng nhập. StoryController và các DTO trong ví dụ thiết kế ở trên chưa được tạo; mỗi API hiện chỉ có HealthController.

JoyleeBook dùng Database First. Schema SQL Server được quản lý là nguồn sự thật; thay đổi schema bằng SQL script có version hoặc quy trình database được kiểm soát, sau đó dùng `dotnet ef dbcontext scaffold` để đồng bộ code của đúng service. Không dùng EF Migrations hoặc `EnsureCreated` để tạo/cập nhật schema. Generated entity và DbContext không phải HTTP contract; controller vẫn nhận/trả DTO riêng.

Mỗi API đăng ký DbContext SQL Server riêng. /health/live độc lập database; /health/ready và /api/<prefix>/health trả 503 khi mất kết nối và không trả chi tiết lỗi. Authentication dùng prefix auth, Community dùng comments, Notification dùng notifications.

YARP giữ nguyên đường dẫn /api, gồm cả gốc lẫn con. Trong Development, /docs/<service>/swagger/... bỏ /docs/<service> trước khi proxy; UI dùng JSON tương đối và OpenAPI server / để Try it out qua gateway. Production không nạp route docs và không phục vụ Swagger tại API. CORS cho origin frontend chính xác.

Compose có 9 container thường xuyên và sql-init chạy một lần sau healthcheck SQL Server. Sáu login sở hữu riêng sáu database; không có quyền server hoặc quyền database của service khác. Quyền `db_owner` hiện chỉ phục vụ Development và thao tác schema Database First trong database sở hữu; production cần tách quyền quản trị schema khỏi tài khoản runtime. Script khởi tạo không thay thế schema nghiệp vụ hoàn chỉnh.

Frontend localhost:5080, gateway localhost:5081, SQL Server localhost:14333. API local lần lượt 5101–5106; trong Docker không publish API. Tất cả ứng dụng container nghe 8080. Named volume giữ dữ liệu; không dùng docker compose down -v nếu muốn giữ dữ liệu.

Swagger tham khảo [Microsoft Swashbuckle cho ASP.NET Core 8](https://learn.microsoft.com/en-us/aspnet/core/tutorials/getting-started-with-swashbuckle?view=aspnetcore-8.0). Xem README.md cho cách chạy và docs/Verification.md cho bằng chứng kiểm tra.
