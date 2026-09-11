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
- Sở hữu database, `DbContext`, entity và migration riêng.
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
│   ├── SeriesDbContext.cs
│   ├── Configurations/
│   │   └── NovelSeriesConfiguration.cs
│   └── Migrations/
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
    E --> F["SeriesDbContext"]
    F --> G[("SeriesDb")]
    G --> F["SeriesResponse DTO"]
    F --> C
    C -->|"HTTP 201 Created"| B
    B --> A
```

Luồng xử lý:

1. JavaScript gửi `POST /api/series` đến gateway.
2. YARP nhận diện prefix `/api/series` và chuyển request đến Series API.
3. ASP.NET Core chuyển JSON thành `CreateSeriesRequest`.
4. `SeriesController` kiểm tra request ở mức HTTP rồi gọi `ISeriesService`.
5. `SeriesService` kiểm tra quy tắc nghiệp vụ.
6. Service tạo entity `NovelSeries`.
7. `SeriesDbContext` dùng EF Core ghi entity vào `SeriesDb`.
8. Service chuyển kết quả thành `SeriesResponse`.
9. Controller trả `201 Created`.
10. Gateway chuyển response về frontend.

Gateway không hiểu nghiệp vụ và không truy cập database. Controller không chứa toàn bộ nghiệp vụ. Entity không được trả trực tiếp ra ngoài API.

## 4. Chức năng của từng folder

### 4.1. `Controllers`

Controller là cửa vào HTTP của service. Controller chịu trách nhiệm:

- Định nghĩa route và HTTP method.
- Nhận route parameter, query string, header và request body.
- Gọi service nghiệp vụ.
- Chuyển kết quả nghiệp vụ thành HTTP response.
- Trả status code phù hợp.

Ví dụ:

```csharp
using JoyleeBook.Series.Api.DTOs.Series;
using JoyleeBook.Series.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace JoyleeBook.Series.Api.Controllers;

[ApiController]
[Route("api/series")]
public sealed class SeriesController(ISeriesService seriesService)
    : ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(SeriesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SeriesResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var series = await seriesService.GetByIdAsync(id, cancellationToken);

        return series is null
            ? NotFound()
            : Ok(series);
    }

    [HttpPost]
    [ProducesResponseType(typeof(SeriesResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SeriesResponse>> Create(
        CreateSeriesRequest request,
        CancellationToken cancellationToken)
    {
        var series = await seriesService.CreateAsync(
            request,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = series.Id },
            series);
    }
}
```

Controller nên ngắn. Controller không nên:

- Truy vấn `DbContext` trực tiếp.
- Chứa quy tắc nghiệp vụ phức tạp.
- Tạo hoặc thay đổi nhiều entity.
- Tự điều phối transaction.
- Trả chi tiết exception hoặc connection string cho client.

Những phần này thuộc `Services` hoặc tầng dữ liệu thích hợp.

### 4.2. `Services`

Folder này chứa cách triển khai use case và quy tắc nghiệp vụ. Ví dụ Series service có thể:

- Chuẩn hóa tên và slug của truyện.
- Kiểm tra slug có bị trùng hay không.
- Xác nhận tác giả và thể loại hợp lệ.
- Kiểm tra việc chuyển trạng thái truyện.
- Tạo hoặc cập nhật entity.
- Lưu thay đổi vào database.
- Chuyển entity thành response DTO.

Ví dụ implementation:

```csharp
using JoyleeBook.Series.Api.Data;
using JoyleeBook.Series.Api.DTOs.Series;
using JoyleeBook.Series.Api.Entities;
using JoyleeBook.Series.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Series.Api.Services;

public sealed class SeriesService(SeriesDbContext database)
    : ISeriesService
{
    public async Task<SeriesResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await database.Series
            .AsNoTracking()
            .Where(series => series.Id == id)
            .Select(series => new SeriesResponse(
                series.Id,
                series.Title,
                series.Slug,
                series.Description,
                series.Status))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<SeriesResponse> CreateAsync(
        CreateSeriesRequest request,
        CancellationToken cancellationToken)
    {
        var title = request.Title.Trim();
        var slug = CreateSlug(title);

        var slugExists = await database.Series.AnyAsync(
            series => series.Slug == slug,
            cancellationToken);

        if (slugExists)
        {
            throw new InvalidOperationException(
                "Slug của truyện đã tồn tại.");
        }

        var entity = new NovelSeries
        {
            Id = Guid.NewGuid(),
            Title = title,
            Slug = slug,
            Description = request.Description?.Trim(),
            Status = SeriesStatus.Ongoing,
            CreatedAtUtc = DateTime.UtcNow
        };

        database.Series.Add(entity);
        await database.SaveChangesAsync(cancellationToken);

        return new SeriesResponse(
            entity.Id,
            entity.Title,
            entity.Slug,
            entity.Description,
            entity.Status);
    }

    private static string CreateSlug(string title)
    {
        return title.Trim()
            .ToLowerInvariant()
            .Replace(' ', '-');
    }
}
```

Hàm tạo slug trên chỉ minh họa luồng. Khi triển khai thật cần xử lý dấu tiếng Việt, ký tự đặc biệt, nhiều khoảng trắng và xung đột slug.

Theo kiến trúc hiện tại, service nghiệp vụ có thể sử dụng EF Core `DbContext` trực tiếp. Không cần thêm Repository chỉ để bọc lại các lệnh EF Core giống hệt nhau. Chỉ thêm abstraction mới khi nó giải quyết một nhu cầu thật.

### 4.3. `Services/Interfaces`

Folder này chứa hợp đồng giữa controller và lớp xử lý nghiệp vụ:

```csharp
using JoyleeBook.Series.Api.DTOs.Series;

namespace JoyleeBook.Series.Api.Services.Interfaces;

public interface ISeriesService
{
    Task<SeriesResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<SeriesResponse> CreateAsync(
        CreateSeriesRequest request,
        CancellationToken cancellationToken);
}
```

Interface giúp:

- Controller phụ thuộc vào hợp đồng thay vì implementation.
- Nhìn nhanh các use case mà service cung cấp.
- Thay implementation khi cần.
- Mock dependency trong unit test.

Interface nghiệp vụ không trả `IActionResult`; đó là kiểu thuộc tầng HTTP. Service nên trả dữ liệu hoặc một kết quả nghiệp vụ rõ ràng.

### 4.4. `DTOs`

DTO là hợp đồng dữ liệu đi qua ranh giới HTTP. Thường có:

- `Create...Request`: dữ liệu được phép gửi khi tạo mới.
- `Update...Request`: dữ liệu được phép sửa.
- `...Response`: dữ liệu API cam kết trả về.

Request ví dụ:

```csharp
using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Series.Api.DTOs.Series;

public sealed record CreateSeriesRequest(
    [property: Required]
    [property: StringLength(200, MinimumLength = 1)]
    string Title,

    [property: StringLength(2000)]
    string? Description);
```

Response ví dụ:

```csharp
using JoyleeBook.Series.Api.Entities;

namespace JoyleeBook.Series.Api.DTOs.Series;

public sealed record SeriesResponse(
    Guid Id,
    string Title,
    string Slug,
    string? Description,
    SeriesStatus Status);
```

Không dùng một class duy nhất cho request, database và response. Nếu trả entity trực tiếp, thay đổi schema có thể vô tình thay đổi hợp đồng API hoặc làm lộ field nội bộ.

### 4.5. `Entities`

Entity biểu diễn dữ liệu nội bộ mà service sở hữu:

```csharp
namespace JoyleeBook.Series.Api.Entities;

public sealed class NovelSeries
{
    public Guid Id { get; set; }

    public required string Title { get; set; }

    public required string Slug { get; set; }

    public string? Description { get; set; }

    public SeriesStatus Status { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}

public enum SeriesStatus
{
    Ongoing,
    Completed,
    Hiatus
}
```

`SeriesDb` có thể chứa bảng truyện, tác giả và thể loại vì chúng thuộc phạm vi Series. Không thêm navigation property đến `Chapter` hoặc `Comment`, vì những dữ liệu đó thuộc service khác.

### 4.6. `Data` và `DbContext`

`DbContext` là cầu nối giữa code C# và SQL Server:

```csharp
using JoyleeBook.Series.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Series.Api.Data;

public sealed class SeriesDbContext(
    DbContextOptions<SeriesDbContext> options)
    : DbContext(options)
{
    public DbSet<NovelSeries> Series => Set<NovelSeries>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(SeriesDbContext).Assembly);
    }
}
```

`DbContext` nên tập trung vào:

- Khai báo `DbSet`.
- Áp dụng entity configuration.
- Quản lý kết nối và transaction trong database của service.

Không đặt quy tắc tạo slug, phân quyền hoặc chuyển trạng thái nghiệp vụ trong `DbContext`.

### 4.7. `Data/Configurations`

Folder này chứa mapping EF Core cho từng entity:

```csharp
using JoyleeBook.Series.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JoyleeBook.Series.Api.Data.Configurations;

public sealed class NovelSeriesConfiguration
    : IEntityTypeConfiguration<NovelSeries>
{
    public void Configure(EntityTypeBuilder<NovelSeries> builder)
    {
        builder.ToTable("Series");
        builder.HasKey(series => series.Id);

        builder.Property(series => series.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(series => series.Slug)
            .HasMaxLength(220)
            .IsRequired();

        builder.HasIndex(series => series.Slug)
            .IsUnique();

        builder.Property(series => series.Description)
            .HasMaxLength(2000);

        builder.Property(series => series.Status)
            .HasConversion<string>()
            .HasMaxLength(30);
    }
}
```

Invariant quan trọng nên được bảo vệ ở nhiều lớp:

- DTO kiểm tra dữ liệu đầu vào để báo lỗi sớm.
- Service kiểm tra quy tắc nghiệp vụ.
- Database dùng unique index và constraint để bảo vệ dữ liệu cuối cùng.

Ví dụ hai request tạo cùng slug đến đồng thời có thể cùng vượt qua `AnyAsync`; unique index trong database vẫn phải chặn bản ghi thứ hai.

### 4.8. `Data/Migrations`

Migration ghi lại lịch sử thay đổi schema:

```text
Data/Migrations/
├── 20260912080000_InitialSeriesSchema.cs
├── 20260912080000_InitialSeriesSchema.Designer.cs
└── SeriesDbContextModelSnapshot.cs
```

Ví dụ tạo migration từ gốc solution:

```bash
dotnet ef migrations add InitialSeriesSchema \
  --project services/JoyleeBook.Series.Api \
  --output-dir Data/Migrations
```

Mỗi service chỉ tạo migration cho database của chính nó. Migration đã được áp dụng không nên bị sửa lại; hãy tạo migration mới cho thay đổi tiếp theo.

### 4.9. `HealthChecks`

`DatabaseHealthCheck` kiểm tra khả năng kết nối database thuộc service. Mỗi API có ba endpoint liên quan:

- `/health/live`: tiến trình ASP.NET Core còn chạy; không phụ thuộc SQL.
- `/health/ready`: service sẵn sàng nhận request; có kiểm tra SQL.
- `/api/<prefix>/health`: health API đi qua gateway và trả JSON đơn giản.

Nếu SQL hỏng, liveness vẫn trả `200`, còn readiness và health API trả `503`. Response không được lộ connection string hoặc exception nội bộ.

### 4.10. `Program.cs`

`Program.cs` là composition root, nơi lắp các thành phần của ứng dụng:

1. Tạo application builder.
2. Đăng ký controller.
3. Đăng ký `DbContext`.
4. Đăng ký service nghiệp vụ.
5. Đăng ký health check và Swagger.
6. Build ứng dụng.
7. Cấu hình middleware.
8. Map controller và health endpoint.
9. Chạy ứng dụng.

Khi thêm `SeriesService`, đăng ký dependency:

```csharp
builder.Services.AddScoped<ISeriesService, SeriesService>();
```

`AddScoped` tạo một instance service cho mỗi HTTP request. EF Core `DbContext` cũng có lifetime scoped nên hai thành phần phù hợp với nhau.

Dòng sau được giữ ở cuối `Program.cs`:

```csharp
public partial class Program { }
```

Nó cho phép `WebApplicationFactory<Program>` tìm và khởi động API trong integration test.

### 4.11. `appsettings.json` và cấu hình

`appsettings.json` chứa cấu hình không bí mật như log level và allowed hosts. Không commit password hoặc connection string thật.

Connection string được đọc bằng:

```csharp
builder.Configuration.GetConnectionString("Database")
```

Khi phát triển local, cấu hình database đến từ user secrets hoặc biến môi trường `ConnectionStrings__Database`. Khi chạy Docker, Compose truyền biến này vào container.

`appsettings.Development.json` dành cho cấu hình Development, chẳng hạn tăng log level. File này cũng không nên chứa bí mật.

### 4.12. `Properties/launchSettings.json`

File này chỉ điều khiển cách chạy local bằng IDE hoặc `dotnet run` có launch profile. Các API local sử dụng cổng:

- Authentication: `5101`
- Series: `5102`
- Chapters: `5103`
- Library: `5104`
- Community: `5105`
- Notification: `5106`

`launchSettings.json` không quyết định cổng khi chạy Docker hoặc production.

### 4.13. `Dockerfile`

Dockerfile của mỗi API có hai stage:

1. Dùng .NET SDK để restore, build và publish.
2. Chép output sang ASP.NET Core runtime image nhỏ hơn.

Trong Docker, mỗi API nghe cổng `8080`, không publish trực tiếp ra host và chạy dưới user `app`. Gateway là điểm vào HTTP chung của backend.

## 5. Ví dụ đầy đủ: `POST /api/series`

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

## 6. Giao tiếp giữa các service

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

## 7. Quy tắc code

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
- Truyền `CancellationToken` đến EF Core và HTTP client.
- Không trả `IActionResult`.
- Không phụ thuộc vào controller.
- Dùng transaction khi nhiều thay đổi trong cùng database phải thành công cùng nhau.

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
DbContext và Entity
    ↓
Database riêng của service
```

Không tạo chiều phụ thuộc ngược như `DbContext → Service` hoặc `Entity → Controller`.

## 8. Validation và xử lý lỗi

Nên chia validation thành ba tầng:

1. DTO kiểm tra hình dạng request: required, độ dài, range và format.
2. Service kiểm tra quy tắc nghiệp vụ: trạng thái hợp lệ, dữ liệu liên quan tồn tại, người dùng có quyền thực hiện.
3. Database bảo vệ invariant cuối cùng bằng unique index, foreign key nội bộ service và constraint.

Không bắt mọi exception trong controller rồi trả `400`. Lỗi request, không tìm thấy, xung đột và lỗi hệ thống có ý nghĩa khác nhau. Khi số use case tăng, nên bổ sung cơ chế xử lý exception tập trung và trả `ProblemDetails` nhất quán.

## 9. Kiểm thử một service

Mỗi API có project xUnit tương ứng. Ví dụ Series API được kiểm tra bởi `tests/JoyleeBook.Series.Tests`.

Test hạ tầng hiện tại kiểm tra:

- Database lỗi không làm liveness lỗi.
- Readiness trả `503` khi database lỗi.
- Health API không lộ chi tiết nội bộ.
- Swagger chỉ bật trong Development.
- Swagger bị tắt trong Production.

Khi thêm CRUD, nên có integration test cho các hành vi chính:

```text
POST hợp lệ        → 201 và lưu dữ liệu
POST thiếu title   → 400
POST trùng slug    → 409
GET ID tồn tại     → 200
GET ID không có    → 404
PUT hợp lệ         → 200
DELETE tồn tại     → 204
```

Unit test phù hợp với logic độc lập phức tạp. Với truy vấn EF Core và HTTP endpoint, integration test thường cung cấp bằng chứng hữu ích hơn.

## 10. Thứ tự triển khai một chức năng mới

Ví dụ triển khai chức năng tạo truyện:

1. Xác định service sở hữu nghiệp vụ và dữ liệu.
2. Xác định endpoint, request, response và status code.
3. Tạo entity.
4. Tạo EF Core configuration.
5. Thêm `DbSet` vào `DbContext`.
6. Tạo migration.
7. Tạo request và response DTO.
8. Tạo interface service.
9. Viết service implementation.
10. Đăng ký service trong `Program.cs`.
11. Viết controller.
12. Viết integration test.
13. Restore, build và test solution.
14. Kiểm tra OpenAPI/Swagger trong Development.
15. Kiểm tra request qua gateway.

## 11. Câu hỏi tự kiểm tra trước khi hoàn thành

- Chức năng này có nằm đúng service sở hữu nghiệp vụ không?
- Service có truy cập database của service khác không?
- Controller có đang chứa nghiệp vụ hoặc truy vấn EF Core không?
- Request và response có dùng DTO riêng không?
- Entity có bị trả trực tiếp qua API không?
- Tất cả I/O có dùng async và truyền `CancellationToken` không?
- Invariant quan trọng đã được bảo vệ ở database chưa?
- Exception nội bộ có bị lộ ra response không?
- Swagger có chỉ bật trong Development không?
- Đã có test cho happy path, validation, not found và conflict chưa?
- Request có đi qua gateway với đúng prefix không?

## 12. Tài liệu liên quan

- [Kiến trúc toàn hệ thống](../docs/Architecture.md)
- [Hướng dẫn chạy và kiểm thử](../README.md)
- [Hướng dẫn riêng của Series API](JoyleeBook.Series.Api/README.md)
- [Code hạ tầng hiện tại của Series API](JoyleeBook.Series.Api/Program.cs)
- [Integration test hiện tại](../tests/JoyleeBook.Series.Tests/InfrastructureTests.cs)
