using System.Data;
using JoyleeBook.Library.Api.Data;
using JoyleeBook.Library.Api.Repositories.Interface;
using JoyleeBook.Library.Api.DTOs.Response;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Library.Api.Repositories;

public sealed class LibraryRepository : ILibraryRepository
{
    private readonly LibraryDbContext _context;

    public LibraryRepository(LibraryDbContext context)
    {
        _context = context;
    }

    public async Task<Entities.Library?> GetByUserAndSeriesAsync(Guid userId, Guid seriesId, CancellationToken cancellationToken = default)
    {
        return await _context.Libraries
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.UserId == userId && l.SeriesId == seriesId, cancellationToken);
    }

    public async Task<IReadOnlyList<Entities.Library>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Libraries
            .AsNoTracking()
            .Where(l => l.UserId == userId)
            .OrderByDescending(l => l.LastReadAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Entities.CompletedChapter>> GetCompletedChaptersAsync(
        Guid userId,
        Guid seriesId,
        CancellationToken cancellationToken = default)
    {
        return await _context.CompletedChapters
            .AsNoTracking()
            .Where(c => c.UserId == userId && c.SeriesId == seriesId)
            .OrderBy(c => c.ChapterSortOrder)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Entities.CompletedChapter>> GetAllCompletedChaptersAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.CompletedChapters
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.CompletedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Entities.Library> UpsertAsync(
        Entities.Library library,
        bool recordCompletion,
        CancellationToken cancellationToken = default)
    {
        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            var existing = await _context.Libraries
                .FirstOrDefaultAsync(
                    l => l.UserId == library.UserId && l.SeriesId == library.SeriesId,
                    cancellationToken);

            Entities.Library saved;
            if (existing is null)
            {
                library.Id = library.Id == Guid.Empty ? Guid.NewGuid() : library.Id;
                await _context.Libraries.AddAsync(library, cancellationToken);
                saved = library;
            }
            else if (library.LastReadAt >= existing.LastReadAt)
            {
                existing.ChapterId = library.ChapterId;
                existing.ChapterSortOrder = library.ChapterSortOrder;
                existing.ScrollPercentage = library.ScrollPercentage;
                existing.IsCompleted = library.IsCompleted;
                existing.LastReadAt = library.LastReadAt;
                saved = existing;
            }
            else
            {
                saved = existing;
            }

            if (recordCompletion)
            {
                var completed = await _context.CompletedChapters
                    .FirstOrDefaultAsync(
                        c => c.UserId == library.UserId && c.ChapterId == library.ChapterId,
                        cancellationToken);

                if (completed is null)
                {
                    await _context.CompletedChapters.AddAsync(new Entities.CompletedChapter
                    {
                        Id = Guid.NewGuid(),
                        UserId = library.UserId,
                        SeriesId = library.SeriesId,
                        ChapterId = library.ChapterId,
                        ChapterSortOrder = library.ChapterSortOrder,
                        CompletedAt = library.LastReadAt
                    }, cancellationToken);
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return saved;
        });
    }

    public async Task<SystemReadingStatisticsResponse> GetSystemStatisticsAsync(
        DateTime? fromDate,
        CancellationToken cancellationToken = default)
    {
        var totalReading = await _context.Libraries.CountAsync(cancellationToken);
        var totalCompleted = await _context.CompletedChapters.CountAsync(cancellationToken);

        var activeReadersQuery = _context.Libraries.AsNoTracking();
        if (fromDate.HasValue)
        {
            activeReadersQuery = activeReadersQuery.Where(l => l.LastReadAt >= fromDate.Value);
        }
        var activeReaders = await activeReadersQuery
            .Select(l => l.UserId)
            .Distinct()
            .CountAsync(cancellationToken);

        var completedInPeriodQuery = _context.CompletedChapters.AsNoTracking();
        if (fromDate.HasValue)
        {
            completedInPeriodQuery = completedInPeriodQuery.Where(c => c.CompletedAt >= fromDate.Value);
        }
        var completedInPeriod = await completedInPeriodQuery.CountAsync(cancellationToken);

        return new SystemReadingStatisticsResponse(
            totalReading,
            totalCompleted,
            activeReaders,
            completedInPeriod
        );
    }

    public async Task<IReadOnlyList<Guid>> GetReaderUserIdsBySeriesAsync(
        Guid seriesId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Libraries
            .AsNoTracking()
            .Where(l => l.SeriesId == seriesId)
            .Select(l => l.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public async Task<Entities.Bookmark?> GetBookmarkAsync(Guid userId, Guid seriesId, CancellationToken cancellationToken = default)
    {
        return await _context.Bookmarks
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.UserId == userId && b.SeriesId == seriesId, cancellationToken);
    }

    public async Task<IReadOnlyList<Entities.Bookmark>> GetBookmarksByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Bookmarks
            .AsNoTracking()
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Entities.Bookmark> AddBookmarkAsync(Entities.Bookmark bookmark, CancellationToken cancellationToken = default)
    {
        var existing = await _context.Bookmarks
            .FirstOrDefaultAsync(b => b.UserId == bookmark.UserId && b.SeriesId == bookmark.SeriesId, cancellationToken);

        if (existing is not null)
        {
            return existing;
        }

        if (bookmark.Id == Guid.Empty)
        {
            bookmark.Id = Guid.NewGuid();
        }

        await _context.Bookmarks.AddAsync(bookmark, cancellationToken);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return bookmark;
        }
        catch (DbUpdateException)
        {
            // Hai yêu cầu cùng lúc vướng unique index (UserId, SeriesId): trả về bản ghi đã được lưu trước.
            _context.Entry(bookmark).State = EntityState.Detached;
            var saved = await _context.Bookmarks
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.UserId == bookmark.UserId && b.SeriesId == bookmark.SeriesId, cancellationToken);
            if (saved is null)
            {
                throw;
            }

            return saved;
        }
    }

    public async Task<bool> RemoveBookmarkAsync(Guid userId, Guid seriesId, CancellationToken cancellationToken = default)
    {
        var existing = await _context.Bookmarks
            .FirstOrDefaultAsync(b => b.UserId == userId && b.SeriesId == seriesId, cancellationToken);

        if (existing is null)
        {
            return false;
        }

        _context.Bookmarks.Remove(existing);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}

