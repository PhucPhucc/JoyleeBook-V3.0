using JoyleeBook.Library.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Library.Api.Data;

public sealed class LibraryDataSeeder(
    LibraryDbContext database,
    IChapterCatalogClient chapterCatalogClient,
    ILogger<LibraryDataSeeder> logger)
{
    // Khớp với các tài khoản trong Authentication DemoDataSeeder để các tài khoản demo đều thấy lịch sử đọc.
    public static readonly Guid DemoReaderId = Guid.Parse("d0000000-0000-4000-8000-000000000001");
    public static readonly Guid DemoAuthorId = Guid.Parse("d0000000-0000-4000-8000-000000000002");
    public static readonly Guid DemoAdminId = Guid.Parse("d0000000-0000-4000-8000-000000000003");
    public static readonly Guid TkToanId = Guid.Parse("d0000000-0000-4000-8000-000000000004");
    public static readonly Guid ToanTkId = Guid.Parse("d0000000-0000-4000-8000-000000000005");
    public static readonly Guid AdminId = Guid.Parse("bb0d0f5e-7e83-4dfb-b2c3-d2b948982926");
    public static readonly Guid SampleSeriesId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid CompletedSeriesId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private static readonly Guid[] DemoUserIds =
    [
        DemoReaderId,
        DemoAuthorId,
        DemoAdminId,
        TkToanId,
        ToanTkId,
        AdminId
    ];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        foreach (var userId in DemoUserIds)
        {
            await SeedSeriesProgressAsync(
                userId,
                SampleSeriesId,
                completedChapterCount: 2,
                currentChapterIndex: 2,
                currentScrollPercentage: 42f,
                cancellationToken);

            await SeedSeriesProgressAsync(
                userId,
                CompletedSeriesId,
                completedChapterCount: 5,
                currentChapterIndex: 4,
                currentScrollPercentage: 100f,
                cancellationToken);

            await SeedBookmarkAsync(userId, SampleSeriesId, cancellationToken);
            await SeedBookmarkAsync(userId, CompletedSeriesId, cancellationToken);
        }
    }

    private async Task SeedBookmarkAsync(
        Guid userId,
        Guid seriesId,
        CancellationToken cancellationToken)
    {
        if (!await database.Bookmarks.AnyAsync(
                b => b.UserId == userId && b.SeriesId == seriesId,
                cancellationToken))
        {
            await database.Bookmarks.AddAsync(new Entities.Bookmark
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                SeriesId = seriesId,
                CreatedAt = DateTime.UtcNow.AddDays(-2)
            }, cancellationToken);
            await database.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task SeedSeriesProgressAsync(
        Guid userId,
        Guid seriesId,
        int completedChapterCount,
        int currentChapterIndex,
        float currentScrollPercentage,
        CancellationToken cancellationToken)
    {
        var chapters = await LoadChaptersWithRetryAsync(seriesId, cancellationToken);
        if (chapters.Count <= currentChapterIndex)
        {
            logger.LogWarning(
                "Bỏ qua Library seed cho series {SeriesId} vì không có đủ published chapter.",
                seriesId);
            return;
        }

        var now = DateTime.UtcNow;
        if (!await database.Libraries.AnyAsync(
                progress => progress.UserId == userId && progress.SeriesId == seriesId,
                cancellationToken))
        {
            var currentChapter = chapters[currentChapterIndex];
            await database.Libraries.AddAsync(new Entities.Library
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                SeriesId = seriesId,
                ChapterId = currentChapter.Id,
                ChapterSortOrder = currentChapter.SortOrder,
                ScrollPercentage = currentScrollPercentage,
                IsCompleted = currentScrollPercentage >= 100f,
                LastReadAt = now.AddMinutes(-15)
            }, cancellationToken);
        }

        foreach (var chapter in chapters.Take(completedChapterCount))
        {
            if (await database.CompletedChapters.AnyAsync(
                    completed => completed.UserId == userId && completed.ChapterId == chapter.Id,
                    cancellationToken))
            {
                continue;
            }

            await database.CompletedChapters.AddAsync(new Entities.CompletedChapter
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                SeriesId = seriesId,
                ChapterId = chapter.Id,
                ChapterSortOrder = chapter.SortOrder,
                CompletedAt = now.AddDays(-(completedChapterCount - chapter.SortOrder + 1))
            }, cancellationToken);
        }

        await database.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Đã đồng bộ Library seed cho reader {UserId}, series {SeriesId}.", userId, seriesId);
    }

    private async Task<IReadOnlyList<PublishedChapter>> LoadChaptersWithRetryAsync(
        Guid seriesId,
        CancellationToken cancellationToken)
    {
        const int maximumAttempts = 10;
        for (var attempt = 1; attempt <= maximumAttempts; attempt++)
        {
            var result = await chapterCatalogClient.GetPublishedChaptersBySeriesAsync(
                seriesId,
                pageSize: 20,
                cancellationToken);

            if (result.IsSuccess)
            {
                return result.Value!;
            }

            if (attempt < maximumAttempts)
            {
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
            }
        }

        return Array.Empty<PublishedChapter>();
    }
}
