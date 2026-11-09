using JoyleeBook.SeriesService.Api.Data;
using JoyleeBook.SeriesService.Api.Entities;
using JoyleeBook.SeriesService.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.SeriesService.Api.Repositories;

public sealed class SeriesVectorSyncRepository : ISeriesVectorSyncRepository
{
    private readonly SeriesDbContext _dbContext;

    public SeriesVectorSyncRepository(SeriesDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    private const int MaxErrorLength = 1000;

    public async Task<SeriesVectorSyncJob?> GetBySeriesIdAsync(Guid seriesId, CancellationToken cancellationToken)
    {
        return await _dbContext.SeriesVectorSyncJobs
            .FirstOrDefaultAsync(j => j.SeriesId == seriesId, cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetSyncedOrQueuedSeriesIdsAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.SeriesVectorSyncJobs
            .AsNoTracking()
            .Select(j => j.SeriesId)
            .ToListAsync(cancellationToken);
    }

    public async Task<SeriesVectorSyncJob> EnqueueAsync(
        Guid seriesId,
        VectorSyncOperation operation,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var existing = await _dbContext.SeriesVectorSyncJobs
            .FirstOrDefaultAsync(j => j.SeriesId == seriesId, cancellationToken);

        if (existing is null)
        {
            existing = new SeriesVectorSyncJob
            {
                Id = Guid.NewGuid(),
                SeriesId = seriesId,
                Operation = operation,
                Status = VectorSyncStatus.Pending,
                AttemptCount = 0,
                NextRetryAtUtc = now,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            _dbContext.SeriesVectorSyncJobs.Add(existing);
        }
        else
        {
            existing.Operation = operation;
            existing.Status = VectorSyncStatus.Pending;
            existing.AttemptCount = 0;
            existing.NextRetryAtUtc = now;
            existing.LastError = null;
            existing.UpdatedAtUtc = now;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return existing;
    }

    public async Task<IReadOnlyList<SeriesVectorSyncJob>> GetDueJobsAsync(
        DateTime utcNow,
        int maxRetryCount,
        int take,
        CancellationToken cancellationToken)
    {
        return await _dbContext.SeriesVectorSyncJobs
            .AsNoTracking()
            .Where(j => j.Status != VectorSyncStatus.Synced
                && j.AttemptCount < maxRetryCount
                && j.NextRetryAtUtc <= utcNow)
            .OrderBy(j => j.NextRetryAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task MarkSyncedAsync(
        Guid seriesId,
        VectorSyncOperation operation,
        string? contentHash,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var existing = await _dbContext.SeriesVectorSyncJobs
            .FirstOrDefaultAsync(j => j.SeriesId == seriesId, cancellationToken);

        if (existing is null)
        {
            existing = new SeriesVectorSyncJob
            {
                Id = Guid.NewGuid(),
                SeriesId = seriesId,
                Operation = operation,
                Status = VectorSyncStatus.Synced,
                AttemptCount = 0,
                NextRetryAtUtc = now,
                ContentHash = contentHash,
                LastError = null,
                LastSyncedAtUtc = now,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            _dbContext.SeriesVectorSyncJobs.Add(existing);
        }
        else
        {
            existing.Operation = operation;
            existing.Status = VectorSyncStatus.Synced;
            existing.AttemptCount = 0;
            existing.ContentHash = contentHash;
            existing.LastError = null;
            existing.LastSyncedAtUtc = now;
            existing.UpdatedAtUtc = now;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkFailedAsync(
        Guid seriesId,
        VectorSyncOperation operation,
        string errorMessage,
        TimeSpan retryDelay,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var truncatedError = errorMessage.Length > MaxErrorLength
            ? errorMessage[..MaxErrorLength]
            : errorMessage;

        var existing = await _dbContext.SeriesVectorSyncJobs
            .FirstOrDefaultAsync(j => j.SeriesId == seriesId, cancellationToken);

        if (existing is null)
        {
            existing = new SeriesVectorSyncJob
            {
                Id = Guid.NewGuid(),
                SeriesId = seriesId,
                Operation = operation,
                Status = VectorSyncStatus.Failed,
                AttemptCount = 1,
                NextRetryAtUtc = now.Add(retryDelay),
                LastError = truncatedError,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            _dbContext.SeriesVectorSyncJobs.Add(existing);
        }
        else
        {
            existing.Operation = operation;
            existing.Status = VectorSyncStatus.Failed;
            existing.AttemptCount += 1;
            existing.NextRetryAtUtc = now.Add(retryDelay);
            existing.LastError = truncatedError;
            existing.UpdatedAtUtc = now;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ResetAllSyncedToPendingAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var syncedJobs = await _dbContext.SeriesVectorSyncJobs
            .Where(j => j.Status == VectorSyncStatus.Synced && j.Operation == VectorSyncOperation.Upsert)
            .ToListAsync(cancellationToken);

        if (syncedJobs.Count == 0)
        {
            return;
        }

        foreach (var job in syncedJobs)
        {
            job.Status = VectorSyncStatus.Pending;
            job.AttemptCount = 0;
            job.NextRetryAtUtc = now;
            job.ContentHash = null;
            job.UpdatedAtUtc = now;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
