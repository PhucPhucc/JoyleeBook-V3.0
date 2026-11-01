using JoyleeBook.Analytics.Api.Entities;

namespace JoyleeBook.Analytics.Api.Repositories.Interfaces;

public interface IInteractionEventRepository
{
    /// <summary>Ghi các sự kiện chưa có trong database (theo Id) trong một lần lưu; trả số bản ghi mới.</summary>
    Task<int> AddMissingAsync(IReadOnlyCollection<InteractionEvent> events, CancellationToken cancellationToken);

    /// <summary>Database có kết nối được không; consumer dùng để phân biệt lỗi tạm thời với message không ghi được.</summary>
    Task<bool> CanConnectAsync(CancellationToken cancellationToken);

    // Các truy vấn thống kê lọc theo khoảng [fromUtc, toUtc) của OccurredAtUtc.
    Task<int> CountDistinctUsersAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);
    Task<int> CountAnonymousAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);

    /// <summary>Số sự kiện theo ngày (theo múi giờ lệch <paramref name="utcOffsetMinutes"/>) và loại.</summary>
    Task<IReadOnlyList<DailyInteractionCount>> CountDailyAsync(
        DateTime fromUtc, DateTime toUtc, int utcOffsetMinutes, CancellationToken cancellationToken);

    Task<IReadOnlyList<(string Target, int Count)>> TopClickTargetsAsync(
        DateTime fromUtc, DateTime toUtc, int take, CancellationToken cancellationToken);
    Task<IReadOnlyList<(Guid SeriesId, int Count)>> TopReadSeriesAsync(
        DateTime fromUtc, DateTime toUtc, int take, CancellationToken cancellationToken);
}

public sealed record DailyInteractionCount(DateTime Day, InteractionType Type, int Count);
