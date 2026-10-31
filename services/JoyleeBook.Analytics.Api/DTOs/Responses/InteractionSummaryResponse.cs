namespace JoyleeBook.Analytics.Api.DTOs.Responses;

public sealed record InteractionSummaryResponse(
    int Days,
    DateTime FromUtc,
    int TotalEvents,
    int Reads,
    int Clicks,
    int UniqueUsers,
    int AnonymousEvents,
    IReadOnlyList<DailyInteractionResponse> Daily,
    IReadOnlyList<TargetInteractionResponse> TopTargets,
    IReadOnlyList<SeriesInteractionResponse> TopSeries,
    QueueStatusResponse? Queue);

public sealed record DailyInteractionResponse(DateOnly Date, int Reads, int Clicks);

public sealed record TargetInteractionResponse(string Target, int Clicks);

public sealed record SeriesInteractionResponse(Guid SeriesId, int Reads);

/// <summary>Trạng thái queue lúc truy vấn; null trong response khi broker không truy cập được.</summary>
public sealed record QueueStatusResponse(long Pending, long Consumers, long DeadLettered);
