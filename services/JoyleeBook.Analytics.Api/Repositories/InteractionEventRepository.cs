using JoyleeBook.Analytics.Api.Data;
using JoyleeBook.Analytics.Api.Entities;
using JoyleeBook.Analytics.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Analytics.Api.Repositories;

public sealed class InteractionEventRepository : IInteractionEventRepository
{
    private readonly AnalyticsDbContext _database;

    public InteractionEventRepository(AnalyticsDbContext database)
    {
        _database = database;
    }

    public async Task<int> AddMissingAsync(IReadOnlyCollection<InteractionEvent> events, CancellationToken cancellationToken)
    {
        var ids = events.Select(e => e.Id).Distinct().ToList();
        var existing = await _database.InteractionEvents
            .Where(e => ids.Contains(e.Id))
            .Select(e => e.Id)
            .ToListAsync(cancellationToken);
        var known = existing.ToHashSet();
        var added = events.DistinctBy(e => e.Id).Where(e => !known.Contains(e.Id)).ToList();
        if (added.Count == 0)
            return 0;

        _database.InteractionEvents.AddRange(added);
        await _database.SaveChangesAsync(cancellationToken);
        return added.Count;
    }

    public Task<bool> CanConnectAsync(CancellationToken cancellationToken) =>
        _database.Database.CanConnectAsync(cancellationToken);

    public Task<int> CountDistinctUsersAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken) =>
        Between(fromUtc, toUtc).Where(e => e.UserId != null).Select(e => e.UserId).Distinct().CountAsync(cancellationToken);

    public Task<int> CountAnonymousAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken) =>
        Between(fromUtc, toUtc).CountAsync(e => e.UserId == null, cancellationToken);

    public async Task<IReadOnlyList<DailyInteractionCount>> CountDailyAsync(
        DateTime fromUtc,
        DateTime toUtc,
        int utcOffsetMinutes,
        CancellationToken cancellationToken) =>
        await Between(fromUtc, toUtc)
            .GroupBy(e => new { Day = e.OccurredAtUtc.AddMinutes(utcOffsetMinutes).Date, e.Type })
            .Select(g => new DailyInteractionCount(g.Key.Day, g.Key.Type, g.Count()))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<(string Target, int Count)>> TopClickTargetsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        int take,
        CancellationToken cancellationToken)
    {
        var rows = await Between(fromUtc, toUtc)
            .Where(e => e.Type == InteractionType.Click)
            .GroupBy(e => e.Target)
            .Select(g => new { Target = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ThenBy(x => x.Target)
            .Take(take)
            .ToListAsync(cancellationToken);
        return rows.Select(x => (x.Target, x.Count)).ToList();
    }

    public async Task<IReadOnlyList<(Guid SeriesId, int Count)>> TopReadSeriesAsync(
        DateTime fromUtc,
        DateTime toUtc,
        int take,
        CancellationToken cancellationToken)
    {
        var rows = await Between(fromUtc, toUtc)
            .Where(e => e.Type == InteractionType.Read && e.SeriesId != null)
            .GroupBy(e => e.SeriesId!.Value)
            .Select(g => new { SeriesId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ThenBy(x => x.SeriesId)
            .Take(take)
            .ToListAsync(cancellationToken);
        return rows.Select(x => (x.SeriesId, x.Count)).ToList();
    }

    // Có cận trên để sự kiện có OccurredAt hơi ở tương lai (đồng hồ client lệch) không lọt vào tổng mà thiếu ở bảng theo ngày.
    private IQueryable<InteractionEvent> Between(DateTime fromUtc, DateTime toUtc) =>
        _database.InteractionEvents.AsNoTracking().Where(e => e.OccurredAtUtc >= fromUtc && e.OccurredAtUtc < toUtc);
}
