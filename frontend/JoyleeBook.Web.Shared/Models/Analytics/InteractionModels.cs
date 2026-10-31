namespace JoyleeBook.Web.Shared.Models.Analytics;

/// <summary>Giá trị <c>Type</c> mà Analytics API nhận.</summary>
public static class InteractionTypes
{
    public const string Read = "Read";
    public const string Click = "Click";
}

/// <param name="Target">Chữ thường, số, dấu gạch ngang, tối đa 64 ký tự; ví dụ <c>series-card</c>.</param>
/// <param name="EventId">Sinh một lần cho mỗi sự kiện; gửi lại cùng giá trị thì Analytics không ghi trùng.</param>
public sealed record InteractionEventRequest(
    string Type,
    string Target,
    Guid? SeriesId,
    Guid? ChapterId,
    DateTime OccurredAtUtc,
    Guid EventId);

public sealed record TrackInteractionsRequest(IReadOnlyList<InteractionEventRequest> Events);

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
    InteractionQueueResponse? Queue);

public sealed record DailyInteractionResponse(DateOnly Date, int Reads, int Clicks);

public sealed record TargetInteractionResponse(string Target, int Clicks);

public sealed record SeriesInteractionResponse(Guid SeriesId, int Reads);

/// <summary>Null trong summary khi broker không truy cập được.</summary>
public sealed record InteractionQueueResponse(long Pending, long Consumers, long DeadLettered);
