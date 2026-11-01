using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.SeriesService.Api.Entities;

public enum VectorSyncOperation
{
    Upsert = 0,
    Delete = 1
}

public enum VectorSyncStatus
{
    Pending = 0,
    Synced = 1,
    Failed = 2
}

public class SeriesVectorSyncJob
{
    public Guid Id { get; set; }
    public Guid SeriesId { get; set; }

    public VectorSyncOperation Operation { get; set; }
    public VectorSyncStatus Status { get; set; }

    public int AttemptCount { get; set; }
    public DateTime NextRetryAtUtc { get; set; }

    [MaxLength(128)]
    public string? ContentHash { get; set; }

    [MaxLength(1000)]
    public string? LastError { get; set; }

    public DateTime? LastSyncedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
