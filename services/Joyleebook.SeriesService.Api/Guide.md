# Hướng dẫn chi tiết triển khai SeriesService.Api (Step-by-Step Guide)

Tài liệu này là cẩm nang toàn diện hướng dẫn lập trình viên triển khai **`JoyleeBook.SeriesService.Api`** từ con số 0 đến khi tích hợp hoàn chỉnh với **YARP Gateway** và **Frontend (Blazor Web App)**. (Đã refactor theo đúng cấu trúc Entities/Series.cs hiện tại).

---

## Mục lục

1. [Tổng quan nghiệp vụ & Kiến trúc](#1-tổng-quan-nghiệp-vụ--kiến-trúc)
2. [Cấu trúc thư mục chuẩn](#2-cấu-trúc-thư-mục-chuẩn)
3. [Bước 1: Khởi tạo Project & Cài đặt NuGet](#bước-1-khởi-tạo-project--cài-đặt-nuget)
4. [Bước 2: Cấu hình Cơ sở dữ liệu (SQL Server) & Docker](#bước-2-cấu-hình-cơ-sở-dữ-liệu-sql-server--docker)
5. [Bước 3: Thiết kế Entities & DbContext (Code-First)](#bước-3-thiết-kế-entities--dbcontext-code-first)
6. [Bước 4: Result Pattern & Xử lý lỗi rõ nghĩa (HandleResult)](#bước-4-result-pattern--xử-lý-lỗi-rõ-nghĩa-handleresult)
7. [Bước 5: Áp dụng CancellationToken toàn diện](#bước-5-áp-dụng-cancellationtoken-toàn-diện)
8. [Bước 6: Tối ưu hiệu năng với Redis Caching](#bước-6-tối-ưu-hiệu-năng-với-redis-caching)
9. [Bước 7: Triển khai DTOs, Repository & Service Logic](#bước-7-triển-khai-dtos-repository--service-logic)
10. [Bước 8: Xây dựng Controller](#bước-8-xây-dựng-controller)
11. [Bước 9: Cấu hình YARP Gateway để Frontend gọi API](#bước-9-cấu-hình-yarp-gateway-để-frontend-gọi-api)
12. [Bước 10: Tích hợp vào Frontend (JoyleeBook.Web)](#bước-10-tích-hợp-vào-frontend-joyleebookweb)
13. [Quy trình kiểm thử & Xác minh (Verification Checklist)](#quy-trình-kiểm-thử--xác-minh-verification-checklist)

---

## 1. Tổng quan nghiệp vụ & Kiến trúc

### 1.1. Nghiệp vụ của SeriesService
- **Series (Bộ truyện / Tuyển tập / Vũ trụ truyện):** Gom nhóm hoặc phân loại các nội dung thuộc cùng một series do một tác giả (`AuthorId`) quản lý, bao gồm các thông tin cơ bản: tiêu đề, mô tả, ảnh bìa, trạng thái hoàn thành và cờ xuất bản.

### 1.2. Quy tắc kiến trúc Microservices của JoyleeBook
1. **Database-per-service:** `SeriesService.Api` sở hữu database riêng là `SeriesDb`. Tuyệt đối **không** tạo Foreign Key hay truy vấn chéo sang `StoryDb` hoặc dịch vụ khác.
2. **Tham chiếu xuyên dịch vụ:** Khi cần thông tin chi tiết của Tác giả (User/Author), gọi HTTP API của dịch vụ liên quan qua Gateway.
3. **Clean Architecture / Layered Design:**
   - Controller chỉ làm việc với HTTP, DTOs và gọi Service.
   - Service xử lý nghiệp vụ, kiểm tra ràng buộc, tương tác Cache (Redis) và Repository/DbContext.
   - Entities được đóng gói, không trả trực tiếp về Client.

---

## 2. Cấu trúc thư mục chuẩn

```text
services/JoyleeBook.SeriesService.Api/
├── Controllers/
│   ├── BaseApiController.cs         # Base Controller chứa HandleResult
│   ├── HealthController.cs          # Health check endpoint (/api/series/health)
│   └── SeriesController.cs          # Endpoints CRUD Series
├── Common/
│   ├── Result.cs                    # Generic Result Pattern (Success, Failure)
│   ├── Error.cs                     # Error types (NotFound, Validation, Conflict, Failure)
│   └── PagedResult.cs               # DTO phân trang
├── DTOs/
│   ├── Requests/
│   │   ├── CreateSeriesRequest.cs
│   │   ├── UpdateSeriesRequest.cs
│   │   └── SeriesFilterRequest.cs
│   └── Responses/
│       └── SeriesResponse.cs
├── Entities/
│   └── Series.cs
├── Data/
│   ├── SeriesDbContext.cs
│   └── Configurations/
│       └── SeriesConfiguration.cs
├── Migrations/                      # EF Core Migrations
├── Repositories/
│   ├── Interfaces/
│   │   └── ISeriesRepository.cs
│   └── SeriesRepository.cs
├── Services/
│   ├── Interfaces/
│   │   ├── ISeriesService.cs
│   │   └── ICacheService.cs
│   ├── SeriesService.cs
│   └── RedisCacheService.cs
├── Profiles/
│   └── SeriesProfile.cs             # AutoMapper Profile
├── HealthChecks/
│   ├── DatabaseHealthCheck.cs
│   └── RedisHealthCheck.cs
├── Properties/
│   └── launchSettings.json
├── Program.cs
├── appsettings.json
├── appsettings.Development.json
├── Dockerfile
└── JoyleeBook.SeriesService.Api.csproj
```

---

## Bước 1: Khởi tạo Project & Cài đặt NuGet

### 1.1. Tạo project ASP.NET Core Web API (.NET 8)
Mở terminal tại thư mục gốc của Solution (`JoyleeBook-V3.0`):

```bash
# Tạo project Web API
dotnet new webapi -n JoyleeBook.SeriesService.Api -o services/JoyleeBook.SeriesService.Api --no-openapi

# Thêm project vào solution
dotnet sln JoyleeBook.sln add services/JoyleeBook.SeriesService.Api/JoyleeBook.SeriesService.Api.csproj
```

### 1.2. Cài đặt các thư viện NuGet cần thiết
Vào thư mục project hoặc chạy lệnh:

```bash
dotnet add services/JoyleeBook.SeriesService.Api package Microsoft.EntityFrameworkCore.SqlServer --version 8.0.20
dotnet add services/JoyleeBook.SeriesService.Api package Microsoft.EntityFrameworkCore.Design --version 8.0.20
dotnet add services/JoyleeBook.SeriesService.Api package AutoMapper --version 16.2.0
dotnet add services/JoyleeBook.SeriesService.Api package Swashbuckle.AspNetCore --version 6.6.2
dotnet add services/JoyleeBook.SeriesService.Api package Microsoft.Extensions.Caching.StackExchangeRedis --version 8.0.11
```

### 1.3. Cấu hình file `launchSettings.json`
Đảm bảo cổng cục bộ không bị trùng với 6 service khác (Port quy ước cho SeriesService là `5107`):

```json
{
  "$schema": "https://json.schemastore.org/launchsettings.json",
  "profiles": {
    "http": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": false,
      "applicationUrl": "http://localhost:5107",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

---

## Bước 2: Cấu hình Cơ sở dữ liệu (SQL Server) & Docker

### 2.1. Cập nhật `infrastructure/sqlserver/init.sql`
Mở file `infrastructure/sqlserver/init.sql` và thêm cấu hình tạo database và login cho Series:

```sql
USE [master];
GO
IF DB_ID(N'SeriesDb') IS NULL CREATE DATABASE [SeriesDb];
GO
IF SUSER_ID(N'joyleebook_series') IS NULL
    CREATE LOGIN [joyleebook_series] WITH PASSWORD = '$(SERVICES_DB_PASSWORD)', CHECK_POLICY = ON;
ELSE IF PWDCOMPARE('$(SERVICES_DB_PASSWORD)', CONVERT(varbinary(256), LOGINPROPERTY(N'joyleebook_series', 'PasswordHash'))) = 0
    ALTER LOGIN [joyleebook_series] WITH PASSWORD = '$(SERVICES_DB_PASSWORD)';
GO
USE [SeriesDb];
GO
IF USER_ID(N'joyleebook_series') IS NULL
    CREATE USER [joyleebook_series] FOR LOGIN [joyleebook_series];
IF IS_ROLEMEMBER(N'db_owner', N'joyleebook_series') <> 1
    ALTER ROLE [db_owner] ADD MEMBER [joyleebook_series];
GO
```

### 2.2. Cấu hình Connection String trong `appsettings.json`
Thêm cấu hình kết nối SQL Server và Redis:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "Database": "Server=localhost,14333;Database=SeriesDb;User Id=joyleebook_series;Password=YOUR_LOCAL_DEV_PASSWORD;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5",
    "Redis": "localhost:6379"
  }
}
```

> **Lưu ý bảo mật:** Không commit mật khẩu thật lên Git. Dùng file `appsettings.Local.json` (được ignore) hoặc biến môi trường `ConnectionStrings__Database`.

### 2.3. Tạo `Dockerfile`
Tạo file `services/JoyleeBook.SeriesService.Api/Dockerfile`:

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["services/JoyleeBook.SeriesService.Api/JoyleeBook.SeriesService.Api.csproj", "services/JoyleeBook.SeriesService.Api/"]
RUN dotnet restore "services/JoyleeBook.SeriesService.Api/JoyleeBook.SeriesService.Api.csproj"
COPY . .
WORKDIR "/src/services/JoyleeBook.SeriesService.Api"
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "JoyleeBook.SeriesService.Api.dll"]
```

---

## Bước 3: Thiết kế Entities & DbContext (Code-First)

### 3.1. Tạo Entities

#### `Entities/Series.cs`
```csharp
using System.ComponentModel.DataAnnotations;

namespace Joyleebook.SeriesService.Api.Entities;

public class Series
{
    public Guid Id { get; set; }
    public Guid AuthorId { get; set; }

    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(200)]
    public string CoverImageUrl { get; set; } = string.Empty;

    public StatusEnum Status { get; set; }

    public bool IsPublish { get; set; }
    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public enum StatusEnum
{
    Completed,
    Ongoing,
}
```

### 3.2. Cấu hình DbContext & Fluent API

#### `Data/SeriesDbContext.cs`
```csharp
using Joyleebook.SeriesService.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Joyleebook.SeriesService.Api.Data;

public class SeriesDbContext : DbContext
{
    public SeriesDbContext(DbContextOptions<SeriesDbContext> options) : base(options) { }

    public DbSet<Series> Series => Set<Series>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Cấu hình Series
        modelBuilder.Entity<Series>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AuthorId).IsRequired();

            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.CoverImageUrl).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Status).IsRequired();

            entity.Property(e => e.IsPublish).IsRequired();
            entity.Property(e => e.IsDeleted).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();
        });
    }
}
```

### 3.3. Tạo và áp dụng Migration

#### Bước 3.3.1: Tạo file Migration
Chạy từ thư mục gốc của solution:

```bash
dotnet ef migrations add InitialSeriesSchema \
  --project services/Joyleebook.SeriesService.Api \
  --startup-project services/Joyleebook.SeriesService.Api
```

> **Lưu ý quan trọng:** Lệnh này yêu cầu `SeriesDbContext` phải được đăng ký trong `Program.cs` thông qua `builder.Services.AddDbContext<SeriesDbContext>(...)`.

#### Bước 3.3.2: Chuẩn bị SQL Server & Database trước khi Update
Xem thêm hướng dẫn chạy `docker compose run --rm sql-init` với biến môi trường phù hợp. Và sử dụng file `appsettings.Local.json` chứa connection string `Server=127.0.0.1,14333` để kết nối từ Host OS.

#### Bước 3.3.3: Chạy áp dụng Migration vào Database
Chạy lệnh cập nhật database:

```powershell
dotnet ef database update \
  --project services/Joyleebook.SeriesService.Api \
  --startup-project services/Joyleebook.SeriesService.Api
```

---

## Bước 4: Result Pattern & Xử lý lỗi rõ nghĩa (HandleResult)

(Tương tự như hướng dẫn cũ - dùng `Common/Result.cs` và `Common/Error.cs` kết hợp với `BaseApiController` sử dụng `ProblemDetailsFactory.CreateProblemDetails`).

---

## Bước 5: Áp dụng CancellationToken toàn diện

Trong mọi Controller và Service, sử dụng tham số `CancellationToken cancellationToken` và truyền nó vào các hàm async như `ToListAsync(cancellationToken)`, `SaveChangesAsync(cancellationToken)` của EF Core, hoặc các hàm I/O khác để huỷ tác vụ khi người dùng ngắt kết nối.

---

## Bước 6: Tối ưu hiệu năng với Redis Caching

Xây dựng `ICacheService` và triển khai `RedisCacheService` tương tự hướng dẫn gốc, nhằm giúp hệ thống lưu trữ các danh sách/chi tiết series, giảm tải cho Database.

---

## Bước 7: Triển khai DTOs, Repository & Service Logic

### 7.1. DTOs

#### `DTOs/Requests/CreateSeriesRequest.cs`
```csharp
using System.ComponentModel.DataAnnotations;
using Joyleebook.SeriesService.Api.Entities;

namespace JoyleeBook.SeriesService.Api.DTOs.Requests;

public sealed record CreateSeriesRequest(
    [Required] Guid AuthorId,
    [Required, StringLength(200, MinimumLength = 1)] string Title,
    [StringLength(1000)] string? Description,
    [Required, StringLength(200)] string CoverImageUrl,
    StatusEnum Status,
    bool IsPublish);
```

#### `DTOs/Requests/UpdateSeriesRequest.cs`
```csharp
using System.ComponentModel.DataAnnotations;
using Joyleebook.SeriesService.Api.Entities;

namespace JoyleeBook.SeriesService.Api.DTOs.Requests;

public sealed record UpdateSeriesRequest(
    [Required, StringLength(200, MinimumLength = 1)] string Title,
    [StringLength(1000)] string? Description,
    [Required, StringLength(200)] string CoverImageUrl,
    StatusEnum Status,
    bool IsPublish);
```

#### `DTOs/Responses/SeriesResponse.cs`
```csharp
using Joyleebook.SeriesService.Api.Entities;

namespace JoyleeBook.SeriesService.Api.DTOs.Responses;

public sealed record SeriesResponse(
    Guid Id,
    Guid AuthorId,
    string Title,
    string Description,
    string CoverImageUrl,
    StatusEnum Status,
    bool IsPublish,
    bool IsDeleted,
    DateTime CreatedAt,
    DateTime UpdatedAt);
```

### 7.2. AutoMapper Profile
Tạo `Profiles/SeriesProfile.cs`:

```csharp
using AutoMapper;
using JoyleeBook.SeriesService.Api.DTOs.Requests;
using JoyleeBook.SeriesService.Api.DTOs.Responses;
using Joyleebook.SeriesService.Api.Entities;

namespace JoyleeBook.SeriesService.Api.Profiles;

public class SeriesProfile : Profile
{
    public SeriesProfile()
    {
        // Entity -> Response DTO
        CreateMap<Series, SeriesResponse>();

        // CreateSeriesRequest -> Entity (Mapper ngược khi tạo mới)
        CreateMap<CreateSeriesRequest, Series>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(_ => Guid.NewGuid()))
            .ForMember(dest => dest.Title, opt => opt.MapFrom(src => src.Title.Trim()))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description != null ? src.Description.Trim() : string.Empty))
            .ForMember(dest => dest.CoverImageUrl, opt => opt.MapFrom(src => src.CoverImageUrl.Trim()))
            .ForMember(dest => dest.IsDeleted, opt => opt.MapFrom(_ => false))
            .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(_ => DateTime.UtcNow))
            .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(_ => DateTime.UtcNow));

        // UpdateSeriesRequest -> Entity (Mapper ngược khi cập nhật)
        CreateMap<UpdateSeriesRequest, Series>()
            .ForMember(dest => dest.Title, opt => opt.MapFrom(src => src.Title.Trim()))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description != null ? src.Description.Trim() : string.Empty))
            .ForMember(dest => dest.CoverImageUrl, opt => opt.MapFrom(src => src.CoverImageUrl.Trim()))
            .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(_ => DateTime.UtcNow));
    }
}
```

### 7.3. Repository Interface & Implementation

#### `Repositories/Interfaces/ISeriesRepository.cs`
```csharp
using Joyleebook.SeriesService.Api.Entities;

namespace JoyleeBook.SeriesService.Api.Repositories.Interfaces;

public interface ISeriesRepository
{
    Task<IReadOnlyList<Series>> GetAllAsync(CancellationToken cancellationToken);
    Task<Series?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Series> CreateAsync(Series series, CancellationToken cancellationToken);
    Task<Series> UpdateAsync(Series series, CancellationToken cancellationToken);
    Task DeleteAsync(Series series, CancellationToken cancellationToken);
}
```

#### `Repositories/SeriesRepository.cs`
```csharp
using Microsoft.EntityFrameworkCore;
using JoyleeBook.SeriesService.Api.Data;
using JoyleeBook.SeriesService.Api.Repositories.Interfaces;
using Joyleebook.SeriesService.Api.Entities;

namespace JoyleeBook.SeriesService.Api.Repositories;

public class SeriesRepository : ISeriesRepository
{
    private readonly SeriesDbContext _dbContext;

    public SeriesRepository(SeriesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Series>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Series
            .AsNoTracking()
            .Where(s => !s.IsDeleted)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Series?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.Series
            .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted, cancellationToken);
    }

    public async Task<Series> CreateAsync(Series series, CancellationToken cancellationToken)
    {
        _dbContext.Series.Add(series);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return series;
    }

    public async Task<Series> UpdateAsync(Series series, CancellationToken cancellationToken)
    {
        _dbContext.Series.Update(series);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return series;
    }

    public async Task DeleteAsync(Series series, CancellationToken cancellationToken)
    {
        series.IsDeleted = true;
        series.UpdatedAt = DateTime.UtcNow;
        _dbContext.Series.Update(series);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
```

### 7.4. Service Interface & Implementation

#### `Services/Interfaces/ISeriesService.cs`
```csharp
using JoyleeBook.SeriesService.Api.Common;
using JoyleeBook.SeriesService.Api.DTOs.Requests;
using JoyleeBook.SeriesService.Api.DTOs.Responses;

namespace JoyleeBook.SeriesService.Api.Services.Interfaces;

public interface ISeriesService
{
    Task<Result<IReadOnlyList<SeriesResponse>>> GetAllAsync(CancellationToken cancellationToken);
    Task<Result<SeriesResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Result<SeriesResponse>> CreateAsync(CreateSeriesRequest request, CancellationToken cancellationToken);
    Task<Result<SeriesResponse>> UpdateAsync(Guid id, UpdateSeriesRequest request, CancellationToken cancellationToken);
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
```

#### `Services/SeriesService.cs`
```csharp
using AutoMapper;
using JoyleeBook.SeriesService.Api.Common;
using JoyleeBook.SeriesService.Api.DTOs.Requests;
using JoyleeBook.SeriesService.Api.DTOs.Responses;
using JoyleeBook.SeriesService.Api.Repositories.Interfaces;
using JoyleeBook.SeriesService.Api.Services.Interfaces;
using Joyleebook.SeriesService.Api.Entities;

namespace JoyleeBook.SeriesService.Api.Services;

public class SeriesService : ISeriesService
{
    private readonly ISeriesRepository _seriesRepository;
    private readonly IMapper _mapper;
    private readonly ILogger<SeriesService> _logger;

    public SeriesService(
        ISeriesRepository seriesRepository,
        IMapper mapper,
        ILogger<SeriesService> logger)
    {
        _seriesRepository = seriesRepository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<SeriesResponse>>> GetAllAsync(CancellationToken cancellationToken)
    {
        var list = await _seriesRepository.GetAllAsync(cancellationToken);
        var result = _mapper.Map<IReadOnlyList<SeriesResponse>>(list);
        return Result<IReadOnlyList<SeriesResponse>>.Success(result);
    }

    public async Task<Result<SeriesResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var series = await _seriesRepository.GetByIdAsync(id, cancellationToken);

        if (series is null)
        {
            return Result<SeriesResponse>.Failure(
                Error.NotFound("SERIES_NOT_FOUND", $"Không tìm thấy Series với Id '{id}'."));
        }

        return Result<SeriesResponse>.Success(_mapper.Map<SeriesResponse>(series));
    }

    public async Task<Result<SeriesResponse>> CreateAsync(CreateSeriesRequest request, CancellationToken cancellationToken)
    {
        var series = _mapper.Map<Series>(request);

        await _seriesRepository.CreateAsync(series, cancellationToken);

        _logger.LogInformation("Tạo Series thành công: {SeriesId} - {Title}", series.Id, series.Title);

        return Result<SeriesResponse>.Success(_mapper.Map<SeriesResponse>(series));
    }

    public async Task<Result<SeriesResponse>> UpdateAsync(Guid id, UpdateSeriesRequest request, CancellationToken cancellationToken)
    {
        var series = await _seriesRepository.GetByIdAsync(id, cancellationToken);

        if (series is null)
        {
            return Result<SeriesResponse>.Failure(
                Error.NotFound("SERIES_NOT_FOUND", $"Không tìm thấy Series với Id '{id}'."));
        }

        _mapper.Map(request, series);

        await _seriesRepository.UpdateAsync(series, cancellationToken);

        _logger.LogInformation("Cập nhật Series thành công: {SeriesId}", id);

        return Result<SeriesResponse>.Success(_mapper.Map<SeriesResponse>(series));
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var series = await _seriesRepository.GetByIdAsync(id, cancellationToken);

        if (series is null)
        {
            return Result.Failure(
                Error.NotFound("SERIES_NOT_FOUND", $"Không tìm thấy Series với Id '{id}'."));
        }

        await _seriesRepository.DeleteAsync(series, cancellationToken);

        _logger.LogInformation("Xóa Series (soft delete) thành công: {SeriesId}", id);

        return Result.Success();
    }
}
```

### 7.5. Đăng ký DI trong `Program.cs`
```csharp
builder.Services.AddAutoMapper(cfg => cfg.AddMaps(typeof(Program).Assembly));
builder.Services.AddScoped<ISeriesRepository, SeriesRepository>();
builder.Services.AddScoped<ISeriesService, SeriesService>();
```

---

## Bước 8: Xây dựng Controller

#### `Controllers/SeriesController.cs`
```csharp
using Microsoft.AspNetCore.Mvc;
using JoyleeBook.SeriesService.Api.DTOs.Requests;
using JoyleeBook.SeriesService.Api.DTOs.Responses;
using JoyleeBook.SeriesService.Api.Services.Interfaces;

namespace JoyleeBook.SeriesService.Api.Controllers;

[Route("api/series")]
public class SeriesController : BaseApiController
{
    private readonly ISeriesService _seriesService;

    public SeriesController(ISeriesService seriesService)
    {
        _seriesService = seriesService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<SeriesResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _seriesService.GetAllAsync(cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(SeriesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _seriesService.GetByIdAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(SeriesResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> Create([FromBody] CreateSeriesRequest request, CancellationToken cancellationToken)
    {
        var result = await _seriesService.CreateAsync(request, cancellationToken);
        return HandleCreatedResult(result, $"/api/series/{result.Value?.Id}");
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(SeriesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Update(Guid id, [FromBody] UpdateSeriesRequest request, CancellationToken cancellationToken)
    {
        var result = await _seriesService.UpdateAsync(id, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await _seriesService.DeleteAsync(id, cancellationToken);
        return HandleResult(result);
    }
}
```

---

## Bước 9: Cấu hình YARP Gateway để Frontend gọi API

Frontend không bao giờ gọi trực tiếp cổng `5107` của SeriesService. Mọi yêu cầu từ Frontend đều thông qua **YARP Gateway** (`http://localhost:5081`).

### 9.1. Cập nhật `gateway/JoyleeBook.Gateway/appsettings.json`

Thêm cấu hình trỏ sang endpoint `series`:

```json
{
  "ReverseProxy": {
    "Routes": {
      "series": {
        "ClusterId": "series",
        "Match": {
          "Path": "/api/series/{**catch-all}"
        }
      }
    },
    "Clusters": {
      "series": {
        "Destinations": {
          "primary": {
            "Address": "http://localhost:5107/"
          }
        }
      }
    }
  }
}
```

---

## Bước 10: Tích hợp vào Frontend (JoyleeBook.Web)

### 10.1. Tạo Model trên Frontend
Trong `frontend/JoyleeBook.Web/Models/Series/SeriesModel.cs`:

```csharp
namespace JoyleeBook.Web.Models.Series;

public class SeriesModel
{
    public Guid Id { get; set; }
    public Guid AuthorId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string CoverImageUrl { get; set; } = string.Empty;
    public int Status { get; set; }
    public bool IsPublish { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
```

### 10.2. Service gọi Gateway Frontend
Cấu hình service tại UI với endpoint `http://localhost:5081/api/series` (tương tự như các service đã có).
