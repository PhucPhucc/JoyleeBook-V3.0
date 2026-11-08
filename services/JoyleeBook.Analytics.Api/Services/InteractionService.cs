using JoyleeBook.Analytics.Api.Common;
using JoyleeBook.Analytics.Api.DTOs.Requests;
using JoyleeBook.Analytics.Api.DTOs.Responses;
using JoyleeBook.Analytics.Api.Entities;
using JoyleeBook.Analytics.Api.Messaging;
using JoyleeBook.Analytics.Api.Repositories.Interfaces;
using JoyleeBook.Analytics.Api.Services.Interfaces;

namespace JoyleeBook.Analytics.Api.Services;

public sealed class InteractionService : IInteractionService
{
    private readonly IInteractionPublisher _publisher;
    private readonly IInteractionQueueMonitor _queueMonitor;
    private readonly IInteractionEventRepository _repository;
    private readonly TimeProvider _time;

    public InteractionService(
        IInteractionPublisher publisher,
        IInteractionQueueMonitor queueMonitor,
        IInteractionEventRepository repository,
        TimeProvider time)
    {
        _publisher = publisher;
        _queueMonitor = queueMonitor;
        _repository = repository;
        _time = time;
    }
    public const int MaxEvents = 50;
    public const int MaxDays = 90;
    private const int MaxUtcOffsetMinutes = 14 * 60;
    private const int TopCount = 10;
    // Đồng hồ trình duyệt/máy chủ có thể lệch; ngoài khoảng này thì dùng thời điểm nhận.
    private static readonly TimeSpan MaxClientAge = TimeSpan.FromHours(1);
    private static readonly TimeSpan MaxClientSkew = TimeSpan.FromMinutes(5);

    public async Task<Result<TrackInteractionsResponse>> TrackAsync(
        Guid? userId,
        TrackInteractionsRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Events is not { Count: > 0 } items || items.Count > MaxEvents)
            return Result<TrackInteractionsResponse>.Failure(Error.Validation(
                "Analytics.InvalidBatch", $"Cần từ 1 đến {MaxEvents} tương tác mỗi lần gửi."));

        var now = _time.GetUtcNow().UtcDateTime;
        var messages = new List<InteractionRecordedMessage>(items.Count);
        foreach (var item in items)
        {
            if (item?.Type is not { } type || !Enum.IsDefined(type))
                return Invalid("Analytics.InvalidType", "Loại tương tác phải là Read hoặc Click.");
            if (item.Target is not { } target || !InteractionTarget.IsValid(target))
                return Invalid("Analytics.InvalidTarget",
                    "Target chỉ gồm chữ thường, số, dấu gạch ngang và dài tối đa 64 ký tự.");
            if (item.SeriesId == Guid.Empty || item.ChapterId == Guid.Empty || item.EventId == Guid.Empty)
                return Invalid("Analytics.InvalidReference", "EventId/SeriesId/ChapterId không được là Guid rỗng.");
            if (type == InteractionType.Read && item.ChapterId is null)
                return Invalid("Analytics.ChapterRequired", "Lượt đọc phải có ChapterId.");

            // EventId của caller giúp retry sau khi publish được một phần lô không sinh bản ghi trùng.
            messages.Add(InteractionRecordedMessage.Create(
                item.EventId ?? Guid.NewGuid(),
                OccurredAt(item.OccurredAtUtc, now),
                new InteractionRecordedData(type, target, item.SeriesId, item.ChapterId, userId)));
        }

        return await _publisher.PublishAsync(messages, cancellationToken)
            ? Result<TrackInteractionsResponse>.Success(new TrackInteractionsResponse(messages.Count))
            : Result<TrackInteractionsResponse>.Failure(Error.Unavailable(
                "Analytics.QueueUnavailable", "Hàng đợi tương tác tạm thời không khả dụng."));
    }

    public async Task<Result<InteractionSummaryResponse>> GetSummaryAsync(
        int days,
        int utcOffsetMinutes,
        CancellationToken cancellationToken)
    {
        if (days is < 1 or > MaxDays)
            return Result<InteractionSummaryResponse>.Failure(Error.Validation(
                "Analytics.InvalidDays", $"Số ngày phải từ 1 đến {MaxDays}."));
        if (Math.Abs(utcOffsetMinutes) > MaxUtcOffsetMinutes)
            return Result<InteractionSummaryResponse>.Failure(Error.Validation(
                "Analytics.InvalidUtcOffset", "Độ lệch múi giờ không hợp lệ."));

        // Khoảng thống kê bắt đầu từ nửa đêm theo múi giờ của người xem, gồm cả hôm nay.
        var offset = TimeSpan.FromMinutes(utcOffsetMinutes);
        var firstDay = (_time.GetUtcNow().UtcDateTime + offset).Date.AddDays(1 - days);
        var fromUtc = DateTime.SpecifyKind(firstDay - offset, DateTimeKind.Utc);
        var toUtc = fromUtc.AddDays(days);

        // Trạng thái queue đọc từ broker nên chạy song song với SQL; các truy vấn SQL dùng chung DbContext nên phải tuần tự.
        var queueTask = _queueMonitor.GetStatusAsync(cancellationToken);
        var daily = await _repository.CountDailyAsync(fromUtc, toUtc, utcOffsetMinutes, cancellationToken);
        var uniqueUsers = await _repository.CountDistinctUsersAsync(fromUtc, toUtc, cancellationToken);
        var anonymous = await _repository.CountAnonymousAsync(fromUtc, toUtc, cancellationToken);
        var topTargets = await _repository.TopClickTargetsAsync(fromUtc, toUtc, TopCount, cancellationToken);
        var topSeries = await _repository.TopReadSeriesAsync(fromUtc, toUtc, TopCount, cancellationToken);
        var queue = await queueTask;

        // Tổng tính từ cùng dữ liệu theo ngày nên luôn khớp với bảng Daily.
        var reads = daily.Where(d => d.Type == InteractionType.Read).Sum(d => d.Count);
        var clicks = daily.Where(d => d.Type == InteractionType.Click).Sum(d => d.Count);
        var dailyRows = Enumerable.Range(0, days)
            .Select(index => firstDay.AddDays(index))
            .Select(day => new DailyInteractionResponse(
                DateOnly.FromDateTime(day),
                daily.Where(d => d.Day == day && d.Type == InteractionType.Read).Sum(d => d.Count),
                daily.Where(d => d.Day == day && d.Type == InteractionType.Click).Sum(d => d.Count)))
            .ToList();

        return Result<InteractionSummaryResponse>.Success(new InteractionSummaryResponse(
            days,
            fromUtc,
            reads + clicks,
            reads,
            clicks,
            uniqueUsers,
            anonymous,
            dailyRows,
            topTargets.Select(t => new TargetInteractionResponse(t.Target, t.Count)).ToList(),
            topSeries.Select(s => new SeriesInteractionResponse(s.SeriesId, s.Count)).ToList(),
            queue is null ? null : new QueueStatusResponse(queue.Pending, queue.Consumers, queue.DeadLettered)));
    }

    private static DateTime OccurredAt(DateTime? clientValue, DateTime now)
    {
        if (clientValue is not { } value)
            return now;

        var utc = value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc);
        return utc < now - MaxClientAge || utc > now + MaxClientSkew ? now : utc;
    }

    private static Result<TrackInteractionsResponse> Invalid(string code, string description) =>
        Result<TrackInteractionsResponse>.Failure(Error.Validation(code, description));
}
