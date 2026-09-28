using Joyleebook.SeriesService.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.SeriesService.Api.Data;

public static class DemoDataSeeder
{
    public static async Task SeedAsync(SeriesDbContext database, IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        if (!configuration.GetValue<bool>("DemoSeed:Enabled")) return;

        // Same fixture ID as Authentication's demo.author; each seeder owns only its database.
        var authorId = Guid.Parse("d0000000-0000-4000-8000-000000000002");
        var samples = new[]
        {
            (Guid.Parse("e0000000-0000-4000-8000-000000000001"), "Chuyến tàu qua mùa hạ", StatusEnum.Ongoing, true),
            (Guid.Parse("e0000000-0000-4000-8000-000000000002"), "Tiệm sách cuối con đường", StatusEnum.Completed, true),
            (Guid.Parse("e0000000-0000-4000-8000-000000000003"), "Những lá thư chưa gửi", StatusEnum.Ongoing, false)
        };
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        foreach (var (id, title, status, published) in samples)
        {
            if (await database.Series.AnyAsync(series => series.Id == id, cancellationToken)) continue;
            database.Series.Add(new Series
            {
                Id = id, AuthorId = authorId, Title = title,
                Description = "Truyện mẫu để kiểm tra danh sách, chi tiết và Author Studio trong môi trường demo/local.",
                CoverImageUrl = string.Empty, Status = status, IsPublish = published,
                IsDeleted = false, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
            });
        }
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
