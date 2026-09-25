# Hướng dẫn cấu trúc và phát triển một service trong JoyleeBook

Tài liệu này áp dụng chung cho sáu API:

- `JoyleeBook.Authentication.Api`
- `JoyleeBook.Story.Api`
- `JoyleeBook.Chapters.Api`
- `JoyleeBook.Library.Api`
- `JoyleeBook.Community.Api`
- `JoyleeBook.Notification.Api`

Ví dụ chính sử dụng `JoyleeBook.Story.Api`, service sở hữu thông tin truyện, tác giả và thể loại. Các service còn lại tuân theo cùng cấu trúc, nhưng quản lý nghiệp vụ và database riêng.

## 1. Một service là gì?

Một service là một ứng dụng ASP.NET Core độc lập. Toàn bộ project `JoyleeBook.Story.Api` là một microservice; folder `Services` bên trong chỉ chứa lớp xử lý nghiệp vụ.

Mỗi service có trách nhiệm:

- Sở hữu một nhóm nghiệp vụ rõ ràng.
- Sở hữu database riêng; `DbContext`, entity, Fluent API configuration và EF Core Migrations thuộc về service đó.
- Cung cấp API HTTP cho frontend hoặc service khác.
- Có thể build, chạy, kiểm thử và triển khai độc lập.
- Không tham chiếu project, entity hoặc `DbContext` của service khác.

## 2. Cấu trúc tổng thể

```text
JoyleeBook.Story.Api/
├── Controllers/
│   ├── HealthController.cs
│   ├── StoryController.cs
│   ├── AuthorsController.cs
│   └── CategoriesController.cs
│
├── Services/
│   ├── Interfaces/
│   │   └── IStoryService.cs
│   └── StoryService.cs
│
├── Repositories/
│   ├── Interfaces/
│   │   └── ISeriesRepository.cs
│   └── SeriesRepository.cs
│
├── DTOs/
│   └── Story/
│       ├── CreateStoryRequest.cs
│       ├── UpdateStoryRequest.cs
│       └── StoryResponse.cs
│
├── Entities/
│   ├── NovelStory.cs
│   ├── Author.cs
│   └── Category.cs
│
├── Data/
│   └── StoryDbContext.cs
│
├── HealthChecks/
│   └── DatabaseHealthCheck.cs
│
├── Properties/
│   └── launchSettings.json
│
├── Program.cs
├── appsettings.json
├── appsettings.Development.json
├── Dockerfile
├── JoyleeBook.Story.Api.csproj
└── README.md
```

## 3. Luồng hoạt động hoàn chỉnh

Ví dụ người dùng tạo một truyện:

```mermaid
flowchart LR
    A["JavaScript trên frontend"] -->|"POST /api/story"| B["YARP Gateway"]
    B --> C["StoryController"]
    C --> D["IStoryService"]
    D --> E["StoryService"]
    E --> F["StoryDbContext"]
    F --> G[("StoryDb")]
    G --> F["StoryResponse DTO"]
    F --> C
    C -->|"HTTP 201 Created"| B
    B --> A
```

Luồng xử lý:

1. JavaScript gửi `POST /api/story` đến gateway.
2. YARP nhận diện prefix `/api/story` và chuyển request đến Story API.
3. ASP.NET Core chuyển JSON thành `CreateStoryRequest`.
4. `StoryController` kiểm tra request ở mức HTTP rồi gọi `IStoryService`.
5. `StoryService` kiểm tra quy tắc nghiệp vụ.
6. Service tạo entity `NovelStory`.
7. `StoryDbContext` dùng EF Core ghi entity vào `StoryDb`.
8. Service chuyển kết quả thành `StoryResponse`.
9. Controller trả `201 Created`.
10. Gateway chuyển response về frontend.

Gateway không hiểu nghiệp vụ và không truy cập database. Controller không chứa toàn bộ nghiệp vụ. Entity không được trả trực tiếp ra ngoài API.

## 4. Ví dụ đầy đủ: `POST /api/story`

Request từ frontend:

```http
POST /api/story
Content-Type: application/json

{
  "title": "Đấu Phá Thương Khung",
  "description": "Một truyện huyền huyễn."
}
```

Quá trình xử lý:

1. Gateway chuyển request đến Story API.
2. `[ApiController]` bind JSON thành `CreateStoryRequest`.
3. Data Annotation kiểm tra `title` và độ dài.
4. Controller gọi `CreateAsync`.
5. Service trim tiêu đề và tạo slug.
6. Service kiểm tra quy tắc trùng slug.
7. Service tạo `NovelStory`.
8. EF Core phát lệnh `INSERT` vào `StoryDb`.
9. Service chuyển entity thành `StoryResponse`.
10. Controller trả `201 Created` cùng URL của resource mới.

Response ví dụ:

```http
HTTP/1.1 201 Created
Location: /api/story/40c890ad-0000-0000-0000-000000000000

{
  "id": "40c890ad-0000-0000-0000-000000000000",
  "title": "Đấu Phá Thương Khung",
  "slug": "dau-pha-thuong-khung",
  "description": "Một truyện huyền huyễn.",
  "status": "ongoing"
}
```

Các status code thường dùng:

- `200 OK`: đọc hoặc cập nhật thành công.
- `201 Created`: tạo thành công.
- `204 No Content`: xóa thành công, không cần response body.
- `400 Bad Request`: request sai định dạng hoặc validation thất bại.
- `404 Not Found`: không tìm thấy resource.
- `409 Conflict`: dữ liệu unique bị trùng hoặc xung đột trạng thái.
- `500 Internal Server Error`: lỗi không dự kiến; không trả chi tiết nội bộ.

## 5. Giao tiếp giữa các service

Giả sử Chapters API nhận request:

```json
{
  "storyId": "40c890ad-0000-0000-0000-000000000000",
  "title": "Chương 1",
  "content": "..."
}
```

Chapters API được lưu `StoryId`, nhưng không được:

- Tham chiếu project `JoyleeBook.Story.Api`.
- Sử dụng `StoryDbContext`.
- Join bảng trong `StoryDb`.
- Tạo foreign key từ `ChaptersDb` sang `StoryDb`.
- Truy cập trực tiếp database của Story service.

Nếu cần xác nhận truyện tồn tại, Chapters API gọi Story API qua HTTP. Chapters chỉ lưu ID cần thiết trong database của mình.

Phạm vi sở hữu dữ liệu:

- Authentication sở hữu tài khoản, hồ sơ và vai trò.
- Story sở hữu truyện, tác giả và thể loại.
- Chapters sở hữu chương và nội dung chương.
- Library sở hữu tủ sách, lịch sử và tiến độ đọc.
- Community sở hữu bình luận, đánh giá và báo cáo.
- Notification sở hữu thông báo của người dùng.

## 6. Quy tắc code

### Controller

- Giữ controller ngắn và tập trung vào HTTP.
- Không truy cập `DbContext` trực tiếp.
- Không trả EF entity.
- Truyền `CancellationToken` xuống service.
- Dùng route thuộc domain của service.
- Trả status code đúng ý nghĩa.

### Service nghiệp vụ

- Chứa quy tắc nghiệp vụ và điều phối thao tác dữ liệu.
- Dùng async cho mọi thao tác I/O.
- Chỉ truy cập dữ liệu qua repository; không inject hoặc gọi `DbContext`/`DbSet` trực tiếp.
- Truyền `CancellationToken` đến repository và HTTP client.
- Không trả `IActionResult`.
- Không phụ thuộc vào controller.
- Dùng transaction khi nhiều thay đổi trong cùng database phải thành công cùng nhau.

### Repository

- Interface nằm trong `Repositories/Interfaces`; implementation nằm trong `Repositories`.
- Chỉ repository nghiệp vụ được inject `DbContext` trực tiếp.
- Thiết kế method theo aggregate/use case, ví dụ `FindBySlugAsync` hoặc `AddAsync`; không tạo generic CRUD repository chỉ để bọc `DbSet`.
- Không chứa quy tắc nghiệp vụ, không trả `IActionResult` và không dùng DTO HTTP làm model lưu trữ.
- Dùng async và truyền `CancellationToken` đến EF Core.

### DTO

- Request chỉ chứa field client được phép gửi.
- Response chỉ chứa field API cam kết công khai.
- Không dùng response DTO làm entity.
- Dùng tên thể hiện rõ mục đích: `Create...Request`, `Update...Request`, `...Response`.

### Entity và database

- Entity chỉ thuộc một service.
- Dùng UTC cho thời gian lưu trữ.
- Thêm unique index và constraint cho invariant quan trọng.
- Không tạo quan hệ database xuyên service.
- Khi tham chiếu dữ liệu service khác, chỉ lưu ID cần thiết như `StoryId`.

### Chiều phụ thuộc

```text
Controller
    ↓
Service interface
    ↓
Service implementation
    ↓
Repository interface
    ↓
Repository implementation
    ↓
DbContext và Entity
    ↓
Database riêng của service
```

Không tạo phụ thuộc ngược từ repository về service/controller, từ `DbContext` về repository/service hoặc từ entity về controller. Controller và service nghiệp vụ không được truy cập `DbContext` trực tiếp.

## 7. Validation và xử lý lỗi

Nên chia validation thành ba tầng:

1. DTO kiểm tra hình dạng request: required, độ dài, range và format.
2. Service kiểm tra quy tắc nghiệp vụ: trạng thái hợp lệ, dữ liệu liên quan tồn tại, người dùng có quyền thực hiện.
3. Database bảo vệ invariant cuối cùng bằng unique index, foreign key nội bộ service và constraint.

Không bắt mọi exception trong controller rồi trả `400`. Lỗi request, không tìm thấy, xung đột và lỗi hệ thống có ý nghĩa khác nhau. Khi số use case tăng, nên bổ sung cơ chế xử lý exception tập trung và trả `ProblemDetails` nhất quán.

## 8. Lần đầu triển khai một service 

Ví dụ một thành viên nhận `JoyleeBook.Story.Api` và triển khai chức năng tạo truyện.

### 8.1. Người nhận một service bắt đầu từ đâu?

Trước khi code, người nhận Story phải xác nhận đủ bốn điều:

1. Nghiệp vụ và dữ liệu thực sự thuộc Story service.
2. Cấu trúc Entity và configuration trong `Data/` đã thiết kế chuẩn Code First.
3. `ConnectionStrings:Database` trỏ đúng `StoryDb` bằng login `joyleebook_story`.
4. Endpoint, request, response, status code và các trường hợp lỗi đã được thống nhất.

Chuẩn bị tool và database:

```bash
dotnet tool restore
dotnet restore JoyleeBook.sln
docker compose up -d sqlserver
docker compose run --rm sql-init
```

Tạo `services/JoyleeBook.Story.Api/appsettings.Local.json` từ file mẫu và điền connection string local. File này bị Git bỏ qua; không commit hoặc đưa mật khẩu vào log.

Tạo và cập nhật migration ban đầu (chạy tại gốc solution):

```bash
# 1. Tạo migration ban đầu từ Entity và DbContext
dotnet ef migrations add InitialCreate \
  --project services/JoyleeBook.Story.Api \
  --startup-project services/JoyleeBook.Story.Api \
  --output-dir Data/Migrations

# 2. Cập nhật database local
dotnet ef database update \
  --project services/JoyleeBook.Story.Api \
  --startup-project services/JoyleeBook.Story.Api
```

Sau khi tạo migration, xem diff và kiểm tra:

- Thư mục `Data/Migrations` sinh ra các file `.cs` và file snapshot chứa thiết kế bảng.
- Connection string không bị hard-code vào code C#.
- Không dùng `EnsureCreated` hoặc `EnsureDeleted`.
- Kiểu dữ liệu, nullable, primary key, index, relationship và constraint chính xác.

Thay `JoyleeBook.Story.Api` bằng path service tương ứng khi một thành viên nhận Authentication, Chapters, Library, Community hoặc Notification.

### 8.2. Viết code từ Entities/DbContext ra HTTP API

Sau khi thiết kế Entity và DbContext, viết từ lớp trong ra lớp ngoài theo thứ tự sau.

**Bước 1 — DTO:** tạo `DTOs/Story/CreateStoryRequest.cs` và `StoryResponse.cs`. DTO là hợp đồng HTTP, không dùng generated entity làm request/response.

```csharp
using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Story.Api.DTOs.Story;

public sealed record CreateStoryRequest(
    [property: Required, StringLength(200)] string Title,
    string? Description);

public sealed record StoryResponse(
    Guid Id,
    string Title,
    string Slug,
    string? Description,
    string Status);
```

**Bước 2 — interface nghiệp vụ:** tạo `Services/Interfaces/IStoryService.cs`. Interface không trả `IActionResult` và mọi I/O nhận `CancellationToken`.

```csharp
using JoyleeBook.Story.Api.DTOs.Story;

namespace JoyleeBook.Story.Api.Services.Interfaces;

public interface IStoryService
{
    Task<StoryResponse> CreateAsync(
        CreateStoryRequest request,
        CancellationToken cancellationToken);
}
```

**Bước 3 — service implementation:** tạo `Services/StoryService.cs`, dùng `StoryDbContext` và entity. Đây là nơi xử lý quy tắc nghiệp vụ, kiểm tra trùng và mapping entity sang DTO.

```csharp
using Microsoft.EntityFrameworkCore;
using JoyleeBook.Story.Api.Data;
using JoyleeBook.Story.Api.DTOs.Story;
using JoyleeBook.Story.Api.Entities;
using JoyleeBook.Story.Api.Services.Interfaces;

namespace JoyleeBook.Story.Api.Services;

public sealed class StoryService(StoryDbContext dbContext) : IStoryService
{
    public async Task<StoryResponse> CreateAsync(
        CreateStoryRequest request,
        CancellationToken cancellationToken)
    {
        var title = request.Title.Trim();
        var slug = CreateSlug(title);

        if (await dbContext.Set<NovelStory>()
            .AnyAsync(item => item.Slug == slug, cancellationToken))
        {
            throw new InvalidOperationException("Story slug already exists.");
        }

        var entity = new NovelStory
        {
            Id = Guid.NewGuid(),
            Title = title,
            Slug = slug,
            Description = request.Description?.Trim(),
            Status = "ongoing",
            CreatedAtUtc = DateTime.UtcNow
        };

        dbContext.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new StoryResponse(
            entity.Id,
            entity.Title,
            entity.Slug,
            entity.Description,
            entity.Status);
    }

    private static string CreateSlug(string title)
    {
        return title.Trim().ToLowerInvariant().Replace(' ', '-');
    }
}
```

**Bước 4 — đăng ký dependency:** thêm vào `Program.cs`:

```csharp
builder.Services.AddScoped<IStoryService, StoryService>();
```

**Bước 5 — controller:** tạo `Controllers/StoryController.cs`. Controller chỉ phụ trách HTTP và chuyển xử lý xuống service.

```csharp
using Microsoft.AspNetCore.Mvc;
using JoyleeBook.Story.Api.DTOs.Story;
using JoyleeBook.Story.Api.Services.Interfaces;

namespace JoyleeBook.Story.Api.Controllers;

[ApiController]
[Route("api/story")]
public sealed class StoryController(IStoryService storyService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<StoryResponse>> Create(
        CreateStoryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await storyService.CreateAsync(request, cancellationToken);
        return Created($"/api/story/{result.Id}", result);
    }
}
```

Ví dụ trên mô tả đúng vị trí và chiều phụ thuộc của code. Tên property theo đúng Entity và configuration được định nghĩa trong service.

### 8.3. Kiểm tra trước khi bàn giao

Thực hiện kiểm tra phù hợp với service vừa code:

```bash
dotnet build JoyleeBook.sln --no-restore -m:1
dotnet watch --project services/JoyleeBook.Story.Api run --launch-profile http
```

Sau đó kiểm tra riêng và báo riêng từng lớp bằng chứng:

1. Test cho happy path, validation, not found và conflict.
2. `/health/live`, `/health/ready` và endpoint trực tiếp của service.
3. Swagger trực tiếp trong Development.
4. Request đi qua gateway với đúng prefix `/api/story`.
5. Nếu kiểm tra bằng trình duyệt, xác nhận frontend chỉ gọi gateway; không nói đã bấm Swagger **Try it out** nếu mới chỉ dùng `curl`.

### 8.4. Khi schema thay đổi sau lần đầu

Sau khi nhiều người đã có dữ liệu hoặc môi trường dùng chung, quy trình thay đổi schema như sau:

1. Chỉnh sửa class Entity hoặc Fluent API configuration trong `DbContext`.
2. Tạo một migration bổ sung có tên rõ nghĩa:
   ```bash
   dotnet ef migrations add <MigrationName> \
     --project services/JoyleeBook.<Service>.Api \
     --startup-project services/JoyleeBook.<Service>.Api \
     --output-dir Data/Migrations
   ```
3. Kiểm tra code trong file migration mới được sinh ra và model snapshot.
4. Áp dụng migration vào database local:
   ```bash
   dotnet ef database update \
     --project services/JoyleeBook.<Service>.Api \
     --startup-project services/JoyleeBook.<Service>.Api
   ```
5. Cập nhật các DTO và service logic tương ứng.
6. Build, test và kiểm tra lại HTTP endpoints.

## 9. Câu hỏi tự kiểm tra trước khi hoàn thành

- Chức năng này có nằm đúng service sở hữu nghiệp vụ không?
- Service có truy cập database của service khác không?
- Controller có đang chứa nghiệp vụ hoặc truy vấn EF Core không?
- Request và response có dùng DTO riêng không?
- Entity có bị trả trực tiếp qua API không?
- Tất cả I/O có dùng async và truyền `CancellationToken` không?
- Invariant quan trọng đã được bảo vệ ở database chưa?
- Schema database và các EF Core Migration đã được tạo và apply thành công chưa?
- Exception nội bộ có bị lộ ra response không?
- Swagger có chỉ bật trong Development không?
- Đã có test cho happy path, validation, not found và conflict chưa?
- Request có đi qua gateway với đúng prefix không?

## 10. Tài liệu liên quan

- [Kiến trúc toàn hệ thống](../docs/Architecture.md)
- [Hướng dẫn chạy và kiểm thử](../README.md)
