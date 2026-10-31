using JoyleeBook.Analytics.Api.Entities;

namespace JoyleeBook.Analytics.Api.Repositories.Interfaces;

public interface IInteractionEventRepository
{
    /// <summary>Ghi các sự kiện chưa có trong database (theo Id) trong một lần lưu; trả số bản ghi mới.</summary>
    Task<int> AddMissingAsync(IReadOnlyCollection<InteractionEvent> events, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<InteractionType, int>> CountByTypeAsync(DateTime fromUtc, CancellationToken cancellationToken);
    Task<int> CountDistinctUsersAsync(DateTime fromUtc, CancellationToken cancellationToken);
    Task<int> CountAnonymousAsync(DateTime fromUtc, CancellationToken cancellationToken);

    /// <summary>Số sự kiện theo ngày (theo múi giờ lệch <paramref name="utcOffsetMinutes"/>) và loại.</summary>
    Task<IReadOnlyList<DailyInteractionCount>> CountDailyAsync(DateTime fromUtc, int utcOffsetMinutes, CancellationToken cancellationToken);

    Task<IReadOnlyList<(string Target, int Count)>> TopClickTargetsAsync(DateTime fromUtc, int take, CancellationToken cancellationToken);
    Task<IReadOnlyList<(Guid SeriesId, int Count)>> TopReadSeriesAsync(DateTime fromUtc, int take, CancellationToken cancellationToken);
}

public sealed record DailyInteractionCount(DateTime Day, InteractionType Type, int Count);
