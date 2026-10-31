using JoyleeBook.Analytics.Api.Data;
using JoyleeBook.Analytics.Api.Entities;
using JoyleeBook.Analytics.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Analytics.Api.Repositories;

public sealed class InteractionEventRepository(AnalyticsDbContext database) : IInteractionEventRepository
{
    public async Task<int> AddMissingAsync(IReadOnlyCollection<InteractionEvent> events, CancellationToken cancellationToken)
    {
        var ids = events.Select(e => e.Id).Distinct().ToList();
        var existing = await database.InteractionEvents
            .Where(e => ids.Contains(e.Id))
            .Select(e => e.Id)
            .ToListAsync(cancellationToken);
        var known = existing.ToHashSet();
        var added = events.DistinctBy(e => e.Id).Where(e => !known.Contains(e.Id)).ToList();
        if (added.Count == 0)
            return 0;

        database.InteractionEvents.AddRange(added);
        await database.SaveChangesAsync(cancellationToken);
        return added.Count;
    }

    public async Task<IReadOnlyDictionary<InteractionType, int>> CountByTypeAsync(
        DateTime fromUtc,
        CancellationToken cancellationToken) =>
        await Since(fromUtc)
            .GroupBy(e => e.Type)
            .Select(g => new { Type = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Type, x => x.Count, cancellationToken);

    public Task<int> CountDistinctUsersAsync(DateTime fromUtc, CancellationToken cancellationToken) =>
        Since(fromUtc).Where(e => e.UserId != null).Select(e => e.UserId).Distinct().CountAsync(cancellationToken);

    public Task<int> CountAnonymousAsync(DateTime fromUtc, CancellationToken cancellationToken) =>
        Since(fromUtc).CountAsync(e => e.UserId == null, cancellationToken);

    public async Task<IReadOnlyList<DailyInteractionCount>> CountDailyAsync(
        DateTime fromUtc,
        int utcOffsetMinutes,
        CancellationToken cancellationToken) =>
        await Since(fromUtc)
            .GroupBy(e => new { Day = e.OccurredAtUtc.AddMinutes(utcOffsetMinutes).Date, e.Type })
            .Select(g => new DailyInteractionCount(g.Key.Day, g.Key.Type, g.Count()))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<(string Target, int Count)>> TopClickTargetsAsync(
        DateTime fromUtc,
        int take,
        CancellationToken cancellationToken)
    {
        var rows = await Since(fromUtc)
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
        int take,
        CancellationToken cancellationToken)
    {
        var rows = await Since(fromUtc)
            .Where(e => e.Type == InteractionType.Read && e.SeriesId != null)
            .GroupBy(e => e.SeriesId!.Value)
            .Select(g => new { SeriesId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ThenBy(x => x.SeriesId)
            .Take(take)
            .ToListAsync(cancellationToken);
        return rows.Select(x => (x.SeriesId, x.Count)).ToList();
    }

    private IQueryable<InteractionEvent> Since(DateTime fromUtc) =>
        database.InteractionEvents.AsNoTracking().Where(e => e.OccurredAtUtc >= fromUtc);
}
