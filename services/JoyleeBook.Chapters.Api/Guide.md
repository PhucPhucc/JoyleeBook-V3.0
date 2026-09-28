# Chapters API — danh sách chương

Giai đoạn này chỉ làm **một** endpoint. Xem một chương, tạo, sửa, xoá làm sau.

```text
GET /api/chapters?seriesId=<guid>&page=1&pageSize=20
```

Chỉ trả chương đã xuất bản và chưa bị xoá. Không trả `Content`.

---

## 1. Entity

`Entities/Chapter.cs`

```csharp
namespace JoyleeBook.Chapters.Api.Entities;

public sealed class Chapter
{
    public Guid Id { get; set; }
    public Guid SeriesId { get; set; }
    public Guid AuthorId { get; set; }
    public int SortOrder { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime? PublishedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
```

`PublishedAt == null` là bản nháp, `DeletedAt == null` là chưa xoá. Không thêm cột `IsPublish` hay `IsDeleted`
cạnh chúng. Không khai `[MaxLength]` ở entity.

## 2. DbContext

`Data/ChaptersDbContext.cs`

```csharp
namespace JoyleeBook.Chapters.Api.Data;

public sealed class ChaptersDbContext(DbContextOptions<ChaptersDbContext> options) : DbContext(options)
{
    public DbSet<Chapter> Chapters => Set<Chapter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var chapter = modelBuilder.Entity<Chapter>();

        chapter.ToTable("Chapters");
        chapter.HasKey(c => c.Id);
        chapter.Property(c => c.Id).ValueGeneratedNever();
        chapter.Property(c => c.Title).HasMaxLength(200);
        chapter.Property(c => c.Content).IsRequired();

        chapter.HasIndex(c => new { c.SeriesId, c.SortOrder })
            .HasFilter("[DeletedAt] IS NULL AND [PublishedAt] IS NOT NULL")
            .HasDatabaseName("IX_Chapters_SeriesId_Published");
    }
}
```

Index chỉ chứa dòng chương đang hiển thị. Filter phải khớp đúng với `Where` ở bước 5.

## 3. DbContextFactory

`Data/ChaptersDbContextFactory.cs` — để `dotnet ef` chạy được mà không cần chạy app.

```csharp
namespace JoyleeBook.Chapters.Api.Data;

public sealed class ChaptersDbContextFactory : IDesignTimeDbContextFactory<ChaptersDbContext>
{
    public ChaptersDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("CHAPTERS_DB")
            ?? throw new InvalidOperationException("Thiếu biến môi trường CHAPTERS_DB.");

        var options = new DbContextOptionsBuilder<ChaptersDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new ChaptersDbContext(options);
    }
}
```

## 4. Migration

Cần database trước:

```bash
docker compose up -d sqlserver
docker compose run --rm sql-init
```

```bash
dotnet ef migrations add InitialChapters \
  --project services/JoyleeBook.Chapters.Api \
  --startup-project services/JoyleeBook.Chapters.Api \
  --output-dir Data/Migrations
```

Đọc lại file sinh ra: `Title` phải là `nvarchar(200)` và index phải có `HasFilter`. Sai thì tạo migration
bổ sung, không sửa file cũ.

Chạy `docker compose up -d --build chapters`. Container `chapters-migrations` gọi `efbundle` và apply
migration trước khi API nhận traffic, nên không cần `dotnet ef database update` thủ công. Khi làm việc
ngoài Docker thì mới dùng:

```bash
dotnet ef database update \
  --project services/JoyleeBook.Chapters.Api \
  --startup-project services/JoyleeBook.Chapters.Api
```

> Index ở bước 2 là **filtered index**. Khi tự viết SQL bằng `sqlcmd` phải thêm cờ `-I`, nếu không SQL
> Server báo lỗi `QUOTED_IDENTIFIER`. `efbundle` của EF đã bật sẵn nên migration không dính lỗi này.

## 5. DTO

Gộp chung một file vì giai đoạn này chỉ có hai record, tách file chỉ thêm đường dẫn mà không thêm
ý nghĩa gì: `DTOs/Response/ChapterDtos.cs`

```csharp
namespace JoyleeBook.Chapters.Api.DTOs.Response;

public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages
);

public sealed record ChapterSummaryResponse(
    Guid Id, Guid SeriesId, Guid AuthorId, int SortOrder, string Title,
    DateTime? PublishedAt, DateTime UpdatedAt);
```

Không có `ChapterResponse` đầy đủ vì endpoint list không trả `Content`.

## 6. Repository

`Repositories/Interfaces/IChapterRepository.cs`

```csharp
namespace JoyleeBook.Chapters.Api.Repositories.Interfaces;

public interface IChapterRepository
{
    Task<(IReadOnlyList<Chapter> Items, int TotalCount)> GetPublishedPageBySeriesAsync(
        Guid seriesId, int skip, int take, CancellationToken cancellationToken);
}
```

`Repositories/ChapterRepository.cs`

```csharp
namespace JoyleeBook.Chapters.Api.Repositories;

public sealed class ChapterRepository(ChaptersDbContext dbContext) : IChapterRepository
{
    public async Task<(IReadOnlyList<Chapter> Items, int TotalCount)> GetPublishedPageBySeriesAsync(
        Guid seriesId, int skip, int take, CancellationToken cancellationToken)
    {
        var query = dbContext.Chapters
            .AsNoTracking()
            .Where(c => c.SeriesId == seriesId
                     && c.DeletedAt == null
                     && c.PublishedAt != null);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(c => c.SortOrder)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
```

Repository trả về entity, không trả DTO. Nó chỉ biết `Entities` và `Data`, không biết tầng HTTP. Ánh xạ
entity → DTO là việc của service.

`AsNoTracking()` ở đây không phải cho hiệu năng mà vì không cần theo dõi thay đổi: nếu có tracking, 20 chương
cùng toàn bộ nội dung sẽ nằm trong change tracker cho tới hết request mà chẳng ai sửa gì.

Đánh đổi đã chấp nhận: `ToListAsync()` lấy cả cột `Content` lên, dù DTO không dùng tới nó. Truyện 500
chương × 3KB là khoảng 1.5MB đọc từ DB mỗi lần gọi endpoint danh sách. Với quy mô hiện tại thì chấp nhận
được. Nếu sau này thấy nặng, chỉ cần đổi kiểu trả về của repository thành một read model riêng — thân hàm
service giữ nguyên, chỉ khác nguồn dữ liệu.

## 7. Service

`Services/Interfaces/IChapterService.cs`

```csharp
namespace JoyleeBook.Chapters.Api.Services.Interfaces;

public interface IChapterService
{
    Task<PagedResponse<ChapterSummaryResponse>> GetPublishedPageBySeriesAsync(
        Guid seriesId, int page, int pageSize, CancellationToken cancellationToken);
}
```

`Services/ChapterService.cs`

```csharp
namespace JoyleeBook.Chapters.Api.Services;

public sealed class ChapterService(IChapterRepository repository, IMapper mapper) : IChapterService
{
    public async Task<PagedResponse<ChapterSummaryResponse>> GetPublishedPageBySeriesAsync(
        Guid seriesId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var (items, totalCount) = await repository.GetPublishedPageBySeriesAsync(
            seriesId, (page - 1) * pageSize, pageSize, cancellationToken);

        var responses = mapper.Map<IReadOnlyList<ChapterSummaryResponse>>(items);

        return new PagedResponse<ChapterSummaryResponse>(
            responses, page, pageSize, totalCount, (int)Math.Ceiling(totalCount / (double)pageSize));
    }
}
```

## 8. AutoMapper

`Profiles/ChapterProfile.cs`

```csharp
namespace JoyleeBook.Chapters.Api.Profiles;

public class ChapterProfile : Profile
{
    public ChapterProfile()
    {
        CreateMap<Chapter, ChapterSummaryResponse>();
    }
}
```

Cấu hình map tập trung ở profile thay vì rải `new ChapterSummaryResponse(...)` trong service. Thêm cặp
entity/DTO mới thì khai báo thêm một `CreateMap` ở đây, không cần sửa service.

Cố ý **không** map chiều ngược trong profile. `Id` và `CreatedAt`/`UpdatedAt` phải do service quyết
định lúc ghi, không phải mapper — profile chỉ lo chiều đọc. `SeriesProfile` của Series đang đặt
`Guid.NewGuid()` và `DateTime.UtcNow` trong profile, làm service mất quyền kiểm soát hai giá trị đó.

## 9. Controller

`Controllers/ChaptersController.cs`

```csharp
namespace JoyleeBook.Chapters.Api.Controllers;

[ApiController]
[Route("api/chapters")]
public sealed class ChaptersController(IChapterService chapterService) : ControllerBase
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;

    [HttpGet]
    public async Task<ActionResult<PagedResponse<ChapterSummaryResponse>>> GetBySeries(
        [FromQuery] Guid seriesId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        if (seriesId == Guid.Empty)
        {
            return BadRequest(new ProblemDetails { Title = "seriesId is required." });
        }

        if (page < 1)
        {
            page = 1;
        }

        if (pageSize is < 1 or > MaxPageSize)
        {
            pageSize = DefaultPageSize;
        }

        var result = await chapterService.GetPublishedPageBySeriesAsync(
            seriesId, page, pageSize, cancellationToken);

        return Ok(result);
    }
}
```

## 10. Program.cs

```csharp
builder.Services.AddAutoMapper(cfg => cfg.AddMaps(typeof(Program).Assembly));
builder.Services.AddScoped<IChapterRepository, ChapterRepository>();
builder.Services.AddScoped<IChapterService, ChapterService>();
```

`AddAutoMapper` scan profile trong assembly hiện tại, không cần khai báo từng class.

Không đăng ký authentication ở giai đoạn này — endpoint là public.

## 11. Kiểm tra

```bash
dotnet build services/JoyleeBook.Chapters.Api/JoyleeBook.Chapters.Api.csproj -v q --nologo
docker compose up -d --build chapters

curl -i "http://localhost:5081/api/chapters?seriesId=<guid>&page=1&pageSize=20"
```

Chạy tay thì thêm `appsettings.Local.json` (đã gitignore) trỏ `localhost,14333` rồi
`dotnet run --urls http://localhost:5103`.

### Dữ liệu test

Bảng mới tạo thì rỗng, endpoint trả `items: []` và chứng minh được rất ít. Nên cài sẵn vài dòng có
cả ba trạng thái để kiểm tra bộ lọc thật sự hoạt động:

```sql
-- PublishedAt NULL  -> bản nháp, phải không xuất hiện
-- DeletedAt có giá trị -> đã xoá mền, phải không xuất hiện
-- còn lại -> phải xuất hiện, đúng thứ tự SortOrder
INSERT INTO Chapters (Id, SeriesId, AuthorId, SortOrder, Title, Content,
                      CreatedAt, UpdatedAt, DeletedAt, PublishedAt)
VALUES (NEWID(), @sid, @aid, 1, N'Chương 1', N'nội dung',
        SYSUTCDATETIME(), SYSUTCDATETIME(), NULL, SYSUTCDATETIME());
```

Chạy bằng `sqlcmd ... -I`, xem ghi chú ở bước 4.

### Cần xác nhận

- Response có **không** trường `content`, và đủ `page`, `pageSize`, `totalCount`, `totalPages`.
- Bản nháp và đã xoá mền không xuất hiện; thứ tự theo `SortOrder`.
- `pageSize=2` với 3 chương công khai → `totalPages: 2`.
- Thiếu `seriesId`, `Guid.Empty`, `seriesId` sai định dạng → 400.
- `page=-5&pageSize=9999` bị ghi đè về `1`/`20` chứ không phải lỗi.
- `totalCount: 0` → `totalPages: 0`, không phải `1`.
- `/health/live` và `/health/ready` trả 200.

### Index thật sự được dùng

```sql
SET SHOWPLAN_ALL ON;
GO
SELECT ... FROM Chapters
WHERE SeriesId = @sid AND DeletedAt IS NULL AND PublishedAt IS NOT NULL
ORDER BY SortOrder;
```

Kỳ vọng: `Index Seek` trên `IX_Chapters_SeriesId_SortOrder_Published` kèm `ORDERED FORWARD` —
nghĩa là index vừa lọc vừa giúp khỏi sort. Nếu thấy `Table Scan` thì index sai hoặc thiếu.
Lưu ý `SET SHOWPLAN_ALL` phải nằm một mình trong batch, không có `SET NOCOUNT` đi cùng.
