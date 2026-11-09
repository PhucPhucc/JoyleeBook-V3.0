using JoyleeBook.Library.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Library.Api.Data;

public sealed class LibraryDataSeeder
{
    private readonly LibraryDbContext _database;
    private readonly IChapterCatalogClient _chapterCatalogClient;
    private readonly ILogger<LibraryDataSeeder> _logger;

    public LibraryDataSeeder(
        LibraryDbContext database,
        IChapterCatalogClient chapterCatalogClient,
        ILogger<LibraryDataSeeder> logger)
    {
        _database = database;
        _chapterCatalogClient = chapterCatalogClient;
        _logger = logger;
    }
    // Khớp với các tài khoản trong Authentication DemoDataSeeder và Series trong SeriesDataSeeder.
    // Danh sách đầy đủ ở docs/Seed-Data.md.
    public static readonly Guid DemoReaderId = UserId(1);
    public static readonly Guid DemoAuthorId = UserId(2);
    public static readonly Guid DemoAdminId = UserId(3);
    public static readonly Guid TkToanId = UserId(4);
    public static readonly Guid ToanTkId = UserId(5);
    public static readonly Guid Author2Id = UserId(7);
    public static readonly Guid Author3Id = UserId(8);
    public static readonly Guid Author4Id = UserId(9);
    public static readonly Guid SampleSeriesId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid CompletedSeriesId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private static Guid UserId(int number) => Guid.Parse($"d0000000-0000-4000-8000-{number:D12}");

    private static Guid SeriesId(int number) => Guid.Parse($"e0000000-0000-4000-8000-{number:D12}");

    private sealed record ProgressSeed(
        Guid UserId,
        Guid SeriesId,
        int CompletedChapterCount,
        int CurrentChapterIndex,
        float CurrentScrollPercentage,
        int LastReadMinutesAgo);

    private static readonly ProgressSeed[] ProgressSeeds =
    [
        // Tiến độ chung cho các tài khoản demo ban đầu trên hai Series 25 chương.
        .. new[] { DemoReaderId, DemoAuthorId, DemoAdminId, TkToanId, ToanTkId }.SelectMany(userId => new[]
        {
            new ProgressSeed(userId, SampleSeriesId, 2, 2, 42f, 15),
            new ProgressSeed(userId, CompletedSeriesId, 5, 4, 100f, 15)
        }),

        // demo.reader đọc nhiều Series của các author.
        new(DemoReaderId, SeriesId(2), 3, 3, 60f, 30),
        new(DemoReaderId, SeriesId(3), 5, 4, 100f, 60 * 24),
        new(DemoReaderId, SeriesId(5), 1, 1, 25f, 90),
        new(DemoReaderId, SeriesId(6), 5, 4, 100f, 60 * 48),
        new(DemoReaderId, SeriesId(8), 0, 0, 15f, 10),
        new(DemoReaderId, SeriesId(9), 2, 2, 70f, 60 * 5),

        // Mỗi author đọc Series của author khác.
        new(DemoAuthorId, SeriesId(2), 2, 2, 50f, 120),
        new(DemoAuthorId, SeriesId(5), 5, 4, 100f, 60 * 30),
        new(Author2Id, SampleSeriesId, 5, 5, 30f, 45),
        new(Author2Id, SeriesId(8), 1, 1, 80f, 60 * 3),
        new(Author3Id, SeriesId(3), 3, 3, 40f, 20),
        new(Author3Id, SeriesId(9), 5, 4, 100f, 60 * 26),
        new(Author4Id, CompletedSeriesId, 10, 10, 55f, 75),
        new(Author4Id, SeriesId(6), 2, 2, 35f, 60 * 8)
    ];

    // Nhiều user đọc cùng một Series: chỉ gọi Chapters API một lần cho mỗi Series.
    private readonly Dictionary<Guid, IReadOnlyList<PublishedChapter>> _chaptersBySeries = [];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        foreach (var seed in ProgressSeeds)
        {
            await SeedSeriesProgressAsync(
                seed.UserId,
                seed.SeriesId,
                seed.CompletedChapterCount,
                seed.CurrentChapterIndex,
                seed.CurrentScrollPercentage,
                seed.LastReadMinutesAgo,
                cancellationToken);

            await SeedBookmarkAsync(seed.UserId, SampleSeriesId, cancellationToken);
            await SeedBookmarkAsync(seed.UserId, CompletedSeriesId, cancellationToken);
        }
    }

    private async Task SeedBookmarkAsync(
        Guid userId,
        Guid seriesId,
        CancellationToken cancellationToken)
    {
        if (!await _database.Bookmarks.AnyAsync(
                b => b.UserId == userId && b.SeriesId == seriesId,
                cancellationToken))
        {
            await _database.Bookmarks.AddAsync(new Entities.Bookmark
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                SeriesId = seriesId,
                CreatedAt = DateTime.UtcNow.AddDays(-2)
            }, cancellationToken);
            await _database.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task SeedSeriesProgressAsync(
        Guid userId,
        Guid seriesId,
        int completedChapterCount,
        int currentChapterIndex,
        float currentScrollPercentage,
        int lastReadMinutesAgo,
        CancellationToken cancellationToken)
    {
        if (!_chaptersBySeries.TryGetValue(seriesId, out var chapters))
        {
            chapters = await LoadChaptersWithRetryAsync(seriesId, cancellationToken);
            _chaptersBySeries[seriesId] = chapters;
        }

        if (chapters.Count <= currentChapterIndex)
        {
            _logger.LogWarning(
                "Bỏ qua Library seed cho series {SeriesId} vì không có đủ published chapter.",
                seriesId);
            return;
        }

        var now = DateTime.UtcNow;
        if (!await _database.Libraries.AnyAsync(
                progress => progress.UserId == userId && progress.SeriesId == seriesId,
                cancellationToken))
        {
            var currentChapter = chapters[currentChapterIndex];
            await _database.Libraries.AddAsync(new Entities.Library
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                SeriesId = seriesId,
                ChapterId = currentChapter.Id,
                ChapterSortOrder = currentChapter.SortOrder,
                ScrollPercentage = currentScrollPercentage,
                IsCompleted = currentScrollPercentage >= 100f,
                LastReadAt = now.AddMinutes(-lastReadMinutesAgo)
            }, cancellationToken);
        }

        foreach (var chapter in chapters.Take(completedChapterCount))
        {
            if (await _database.CompletedChapters.AnyAsync(
                    completed => completed.UserId == userId && completed.ChapterId == chapter.Id,
                    cancellationToken))
            {
                continue;
            }

            await _database.CompletedChapters.AddAsync(new Entities.CompletedChapter
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                SeriesId = seriesId,
                ChapterId = chapter.Id,
                ChapterSortOrder = chapter.SortOrder,
                CompletedAt = now.AddDays(-(completedChapterCount - chapter.SortOrder + 1))
            }, cancellationToken);
        }

        await _database.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Đã đồng bộ Library seed cho reader {UserId}, series {SeriesId}.", userId, seriesId);
    }

    private async Task<IReadOnlyList<PublishedChapter>> LoadChaptersWithRetryAsync(
        Guid seriesId,
        CancellationToken cancellationToken)
    {
        const int maximumAttempts = 10;
        for (var attempt = 1; attempt <= maximumAttempts; attempt++)
        {
            var result = await _chapterCatalogClient.GetPublishedChaptersBySeriesAsync(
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
