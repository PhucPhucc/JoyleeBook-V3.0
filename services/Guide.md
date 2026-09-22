# Hướng dẫn cấu trúc và phát triển một service trong JoyleeBook

Tài liệu này áp dụng chung cho sáu API:

- `JoyleeBook.Authentication.Api`
- `JoyleeBook.Series.Api`
- `JoyleeBook.Chapters.Api`
- `JoyleeBook.Library.Api`
- `JoyleeBook.Community.Api`
- `JoyleeBook.Notification.Api`

Ví dụ chính sử dụng `JoyleeBook.Series.Api`, service sở hữu thông tin truyện, tác giả và thể loại. Các service còn lại tuân theo cùng cấu trúc, nhưng quản lý nghiệp vụ và database riêng.

## 1. Một service là gì?

Một service là một ứng dụng ASP.NET Core độc lập. Toàn bộ project `JoyleeBook.Series.Api` là một microservice; folder `Services` bên trong chỉ chứa lớp xử lý nghiệp vụ.

Mỗi service có trách nhiệm:

- Sở hữu một nhóm nghiệp vụ rõ ràng.
- Sở hữu database riêng; phương thức quản lý schema theo trạng thái chuyển tiếp của service, còn truy cập dữ liệu nghiệp vụ luôn đi qua repository của chính service.
- Cung cấp API HTTP cho frontend hoặc service khác.
- Có thể build, chạy, kiểm thử và triển khai độc lập.
- Không tham chiếu project, entity hoặc `DbContext` của service khác.

## 2. Cấu trúc tổng thể

```text
JoyleeBook.Series.Api/
├── Controllers/
│   ├── HealthController.cs
│   ├── SeriesController.cs
│   ├── AuthorsController.cs
│   └── CategoriesController.cs
│
├── Services/
│   ├── Interfaces/
│   │   └── ISeriesService.cs
│   └── SeriesService.cs
│
├── Repositories/
│   ├── Interfaces/
│   │   └── ISeriesRepository.cs
│   └── SeriesRepository.cs
│
├── DTOs/
│   └── Series/
│       ├── CreateSeriesRequest.cs
│       ├── UpdateSeriesRequest.cs
│       └── SeriesResponse.cs
│
├── Entities/
│   ├── NovelSeries.cs
│   ├── Author.cs
│   └── Category.cs
│
├── Data/
│   └── SeriesDbContext.cs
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
├── JoyleeBook.Series.Api.csproj
└── README.md
```

## 3. Luồng hoạt động hoàn chỉnh

Ví dụ người dùng tạo một truyện:

```mermaid
flowchart LR
    A["JavaScript trên frontend"] -->|"POST /api/series"| B["YARP Gateway"]
    B --> C["SeriesController"]
    C --> D["ISeriesService"]
    D --> E["SeriesService"]
    E --> F["ISeriesRepository"]
    F --> G["SeriesRepository"]
    G --> H["SeriesDbContext"]
    H --> I[("SeriesDb")]
    I --> H
    H --> G
    G --> E
    E --> C["SeriesResponse DTO"]
    C -->|"HTTP 201 Created"| B
    B --> A
```

Luồng xử lý:

1. JavaScript gửi `POST /api/series` đến gateway.
2. YARP nhận diện prefix `/api/series` và chuyển request đến Series API.
3. ASP.NET Core chuyển JSON thành `CreateSeriesRequest`.
4. `SeriesController` kiểm tra request ở mức HTTP rồi gọi `ISeriesService`.
5. `SeriesService` kiểm tra quy tắc nghiệp vụ.
6. Service tạo entity `NovelSeries` và gọi `ISeriesRepository`.
7. `SeriesRepository` dùng `SeriesDbContext` để ghi entity vào `SeriesDb`.
8. Repository trả dữ liệu cho service; service chuyển kết quả thành `SeriesResponse`.
9. Controller trả `201 Created`.
10. Gateway chuyển response về frontend.

Gateway không hiểu nghiệp vụ và không truy cập database. Controller không chứa toàn bộ nghiệp vụ. Entity không được trả trực tiếp ra ngoài API.

## 4. Ví dụ đầy đủ: `POST /api/series`

Request từ frontend:

```http
POST /api/series
Content-Type: application/json

{
  "title": "Đấu Phá Thương Khung",
  "description": "Một truyện huyền huyễn."
}
```

Quá trình xử lý:

1. Gateway chuyển request đến Series API.
2. `[ApiController]` bind JSON thành `CreateSeriesRequest`.
3. Data Annotation kiểm tra `title` và độ dài.
4. Controller gọi `CreateAsync`.
5. Service trim tiêu đề và tạo slug.
6. Service kiểm tra quy tắc trùng slug.
7. Service tạo `NovelSeries`.
8. EF Core phát lệnh `INSERT` vào `SeriesDb`.
9. Service chuyển entity thành `SeriesResponse`.
10. Controller trả `201 Created` cùng URL của resource mới.

Response ví dụ:

```http
HTTP/1.1 201 Created
Location: /api/series/40c890ad-0000-0000-0000-000000000000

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
  "seriesId": "40c890ad-0000-0000-0000-000000000000",
  "title": "Chương 1",
  "content": "..."
}
```

Chapters API được lưu `SeriesId`, nhưng không được:

- Tham chiếu project `JoyleeBook.Series.Api`.
- Sử dụng `SeriesDbContext`.
- Join bảng trong `SeriesDb`.
- Tạo foreign key từ `ChaptersDb` sang `SeriesDb`.
- Truy cập trực tiếp database của Series service.

Nếu cần xác nhận truyện tồn tại, Chapters API gọi Series API qua HTTP. Chapters chỉ lưu ID cần thiết trong database của mình.

Phạm vi sở hữu dữ liệu:

- Authentication sở hữu tài khoản, hồ sơ và vai trò.
- Series sở hữu truyện, tác giả và thể loại.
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
- Khi tham chiếu dữ liệu service khác, chỉ lưu ID cần thiết như `SeriesId`.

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

Ví dụ một thành viên nhận `JoyleeBook.Series.Api` và triển khai chức năng tạo truyện.

### 8.1. Người nhận một service bắt đầu từ đâu?

> Trạng thái chuyển tiếp: Authentication dùng EF Core Code First và migration trong `Data/Migrations`. Hướng dẫn scaffold dưới đây áp dụng cho Series, Chapters, Library, Community và Notification cho đến khi story chuyển đổi Code First riêng hoàn tất; không dùng nó để ghi đè model Authentication.

Trước khi code, người nhận Series phải xác nhận đủ bốn điều:

1. Nghiệp vụ và dữ liệu thực sự thuộc Series service.
2. `SeriesDb` đã có đầy đủ bảng cần dùng và không chứa bảng của service khác.
3. `ConnectionStrings:Database` trỏ đúng `SeriesDb` bằng login `joyleebook_series`.
4. Endpoint, request, response, status code và các trường hợp lỗi đã được thống nhất.

Chuẩn bị tool và database:

```bash
dotnet tool restore
dotnet restore JoyleeBook.sln
docker compose up -d sqlserver
docker compose run --rm sql-init
```

Tạo `services/JoyleeBook.Series.Api/appsettings.Local.json` từ file mẫu và điền connection string local. File này bị Git bỏ qua; không commit hoặc đưa mật khẩu vào log. Lệnh dưới đặt `DOTNET_ENVIRONMENT=Development` để startup project đọc file local; cũng có thể dùng biến môi trường `ConnectionStrings__Database` thay cho file. Chạy tại gốc solution:

```bash
DOTNET_ENVIRONMENT=Development \
dotnet ef dbcontext scaffold \
  Name=ConnectionStrings:Database \
  Microsoft.EntityFrameworkCore.SqlServer \
  --project services/JoyleeBook.Series.Api \
  --startup-project services/JoyleeBook.Series.Api \
  --context SeriesDbContext \
  --context-dir Data \
  --output-dir Entities \
  --namespace JoyleeBook.Series.Api.Entities \
  --context-namespace JoyleeBook.Series.Api.Data \
  --no-onconfiguring \
  --force
```

`--force` chỉ phù hợp ở lần scaffold đầu khi `Data/SeriesDbContext.cs` vẫn là placeholder, hoặc khi đã kiểm tra chắc chắn generated file có thể ghi đè. Sau lệnh này phải xem diff và xác nhận:

- Chỉ có entity/DbSet thuộc `SeriesDb`.
- Connection string không bị ghi vào source code.
- Không sinh folder `Migrations` và không gọi `EnsureCreated`.
- Kiểu dữ liệu, nullable, key, index, relationship và constraint khớp SQL.
- Code tùy chỉnh không nằm trong generated file; dùng partial class/file riêng nếu cần giữ qua lần scaffold sau.

Thay `Series`, `SeriesDbContext`, namespace và đường dẫn project bằng service tương ứng khi một thành viên nhận Authentication, Chapters, Library, Community hoặc Notification. Mỗi lần chỉ scaffold database mà service đó sở hữu.

### 8.2. Viết code từ database ra HTTP API

Sau khi scaffold thành công, viết từ lớp trong ra lớp ngoài theo thứ tự sau.

**Bước 1 — DTO:** tạo `DTOs/Series/CreateSeriesRequest.cs` và `SeriesResponse.cs`. DTO là hợp đồng HTTP, không dùng generated entity làm request/response.

```csharp
using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Series.Api.DTOs.Series;

public sealed record CreateSeriesRequest(
    [property: Required, StringLength(200)] string Title,
    string? Description);

public sealed record SeriesResponse(
    Guid Id,
    string Title,
    string Slug,
    string? Description,
    string Status);
```

**Bước 2 — interface nghiệp vụ:** tạo `Services/Interfaces/ISeriesService.cs`. Interface không trả `IActionResult` và mọi I/O nhận `CancellationToken`.

```csharp
using JoyleeBook.Series.Api.DTOs.Series;

namespace JoyleeBook.Series.Api.Services.Interfaces;

public interface ISeriesService
{
    Task<SeriesResponse> CreateAsync(
        CreateSeriesRequest request,
        CancellationToken cancellationToken);
}
```

**Bước 3 — repository:** tạo `Repositories/Interfaces/ISeriesRepository.cs` và `Repositories/SeriesRepository.cs`. Repository giữ toàn bộ EF Core query/write; service không biết `SeriesDbContext`.

```csharp
using Microsoft.EntityFrameworkCore;
using JoyleeBook.Series.Api.Data;
using JoyleeBook.Series.Api.Entities;
using JoyleeBook.Series.Api.Repositories.Interfaces;

namespace JoyleeBook.Series.Api.Repositories.Interfaces
{
    public interface ISeriesRepository
    {
        Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken);
        Task AddAsync(NovelSeries entity, CancellationToken cancellationToken);
    }
}

namespace JoyleeBook.Series.Api.Repositories
{
    public sealed class SeriesRepository(SeriesDbContext dbContext) : ISeriesRepository
    {
        public Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken) =>
            dbContext.Set<NovelSeries>().AnyAsync(item => item.Slug == slug, cancellationToken);

        public async Task AddAsync(NovelSeries entity, CancellationToken cancellationToken)
        {
            dbContext.Add(entity);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
```

**Bước 4 — service implementation:** tạo `Services/SeriesService.cs`. Service xử lý quy tắc nghiệp vụ và mapping DTO/entity, nhưng chỉ gọi `ISeriesRepository` để đọc/ghi dữ liệu.

```csharp
using JoyleeBook.Series.Api.DTOs.Series;
using JoyleeBook.Series.Api.Entities;
using JoyleeBook.Series.Api.Repositories.Interfaces;
using JoyleeBook.Series.Api.Services.Interfaces;

namespace JoyleeBook.Series.Api.Services;

public sealed class SeriesService(ISeriesRepository repository) : ISeriesService
{
    public async Task<SeriesResponse> CreateAsync(
        CreateSeriesRequest request,
        CancellationToken cancellationToken)
    {
        var title = request.Title.Trim();
        var slug = CreateSlug(title);

        if (await repository.SlugExistsAsync(slug, cancellationToken))
            throw new InvalidOperationException("Series slug already exists.");

        var entity = new NovelSeries { Id = Guid.NewGuid(), Title = title, Slug = slug };
        await repository.AddAsync(entity, cancellationToken);

        return new SeriesResponse(
            entity.Id,
            entity.Title,
            entity.Slug,
            entity.Description,
            entity.Status);
    }

    private static string CreateSlug(string title)
    {
        // Ví dụ tối giản; production cần quy tắc slug thống nhất và test riêng.
        return title.Trim().ToLowerInvariant().Replace(' ', '-');
    }
}
```

Exception trong ví dụ chỉ minh họa nơi phát hiện conflict. Trước khi hoàn thiện API, ánh xạ conflict sang `409 ProblemDetails` bằng cơ chế xử lý lỗi tập trung; không để exception nghiệp vụ trở thành `500` và không bắt mọi exception rồi trả `400`.

**Bước 5 — đăng ký dependency:** thêm vào `Program.cs`:

```csharp
builder.Services.AddScoped<ISeriesRepository, SeriesRepository>();
builder.Services.AddScoped<ISeriesService, SeriesService>();
```

**Bước 6 — controller:** tạo `Controllers/SeriesController.cs`. Controller chỉ phụ trách HTTP và chuyển xử lý xuống service.

```csharp
using Microsoft.AspNetCore.Mvc;
using JoyleeBook.Series.Api.DTOs.Series;
using JoyleeBook.Series.Api.Services.Interfaces;

namespace JoyleeBook.Series.Api.Controllers;

[ApiController]
[Route("api/series")]
public sealed class SeriesController(ISeriesService seriesService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<SeriesResponse>> Create(
        CreateSeriesRequest request,
        CancellationToken cancellationToken)
    {
        var result = await seriesService.CreateAsync(request, cancellationToken);
        return Created($"/api/series/{result.Id}", result);
    }
}
```

Ví dụ trên mô tả đúng vị trí và chiều phụ thuộc của code. Tên property phải theo entity thực tế được scaffold; không sửa generated entity chỉ để làm cho ví dụ biên dịch.

### 8.3. Kiểm tra trước khi bàn giao

Thực hiện kiểm tra phù hợp với service vừa code:

```bash
dotnet build JoyleeBook.sln --no-restore -m:1
dotnet test tests/JoyleeBook.Series.Tests/JoyleeBook.Series.Tests.csproj \
  --no-build --no-restore -m:1
dotnet watch --project services/JoyleeBook.Series.Api run --launch-profile http
```

Sau đó kiểm tra riêng và báo riêng từng lớp bằng chứng:

1. Test cho happy path, validation, not found và conflict.
2. `/health/live`, `/health/ready` và endpoint trực tiếp của service.
3. Swagger trực tiếp trong Development.
4. Request đi qua gateway với đúng prefix `/api/series`.
5. Nếu kiểm tra bằng trình duyệt, xác nhận frontend chỉ gọi gateway; không nói đã bấm Swagger **Try it out** nếu mới chỉ dùng `curl`.

### 8.4. Khi schema thay đổi sau lần đầu

Sau khi nhiều người đã có dữ liệu hoặc môi trường dùng chung, không xóa volume và tạo lại database. Quy trình là:

1. Viết SQL script có version cho thay đổi schema và review script.
2. Backup khi cần rồi áp dụng script vào đúng database.
3. Scaffold lại đúng service với cùng lệnh, chỉ thêm `--force` sau khi đã bảo vệ code tùy chỉnh.
4. Kiểm tra diff generated code trước khi sửa DTO và nghiệp vụ liên quan.
5. Build, test và kiểm tra HTTP lại; kết quả cũ không phải bằng chứng cho schema mới.

## 9. Câu hỏi tự kiểm tra trước khi hoàn thành

- Chức năng này có nằm đúng service sở hữu nghiệp vụ không?
- Service có truy cập database của service khác không?
- Controller có đang chứa nghiệp vụ hoặc truy vấn EF Core không?
- Request và response có dùng DTO riêng không?
- Entity có bị trả trực tiếp qua API không?
- Tất cả I/O có dùng async và truyền `CancellationToken` không?
- Invariant quan trọng đã được bảo vệ ở database chưa?
- Schema database và generated `DbContext`/entity đã đồng bộ sau lần scaffold gần nhất chưa?
- Exception nội bộ có bị lộ ra response không?
- Swagger có chỉ bật trong Development không?
- Đã có test cho happy path, validation, not found và conflict chưa?
- Request có đi qua gateway với đúng prefix không?

## 10. Tài liệu liên quan

- [Kiến trúc toàn hệ thống](../docs/Architecture.md)
- [Hướng dẫn chạy và kiểm thử](../README.md)
