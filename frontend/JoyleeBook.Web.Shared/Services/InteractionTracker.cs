using System.Text.RegularExpressions;
using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Models.Analytics;
using Microsoft.Extensions.Logging;

namespace JoyleeBook.Web.Shared.Services;

/// <summary>
/// Scoped theo circuit. Gom sự kiện rồi gửi một lô khi đủ <see cref="BatchSize"/> hoặc sau <see cref="FlushDelay"/>;
/// các lô gửi lần lượt. Khi circuit đóng, phần còn lại được gửi (chờ tối đa <see cref="DisposeWait"/>).
/// </summary>
public sealed partial class InteractionTracker : IInteractionTracker, IAsyncDisposable
{
    private readonly IAnalyticsClient _analytics;
    private readonly TimeProvider _time;
    private readonly ILogger<InteractionTracker> _logger;

    public InteractionTracker(
        IAnalyticsClient analytics,
        TimeProvider time,
        ILogger<InteractionTracker> logger)
    {
        _analytics = analytics;
        _time = time;
        _logger = logger;
    }
    private const int BatchSize = 20;
    // Analytics không nhận được trong lúc dài thì bỏ bớt thay vì giữ vô hạn trong bộ nhớ.
    private const int MaxPending = 200;
    private const string ReadTarget = "chapter";
    private static readonly TimeSpan FlushDelay = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan DisposeWait = TimeSpan.FromSeconds(3);

    private readonly object _sync = new();
    private readonly List<InteractionEventRequest> _pending = [];
    private ITimer? _timer;
    private Task _sending = Task.CompletedTask;
    private bool _disposed;

    public void TrackRead(Guid seriesId, Guid chapterId)
    {
        if (seriesId == Guid.Empty || chapterId == Guid.Empty)
            return;
        Enqueue(InteractionTypes.Read, ReadTarget, seriesId, chapterId);
    }

    public void TrackClick(string target, Guid? seriesId = null, Guid? chapterId = null)
    {
        if (string.IsNullOrEmpty(target) || !TargetPattern().IsMatch(target))
            return;
        Enqueue(InteractionTypes.Click, target, NullIfEmpty(seriesId), NullIfEmpty(chapterId));
    }

    private void Enqueue(string type, string target, Guid? seriesId, Guid? chapterId)
    {
        var item = new InteractionEventRequest(type, target, seriesId, chapterId, _time.GetUtcNow().UtcDateTime, Guid.NewGuid());
        lock (_sync)
        {
            if (_disposed || _pending.Count >= MaxPending)
                return;

            _pending.Add(item);
            if (_pending.Count >= BatchSize)
                StartFlush();
            else
                _timer ??= _time.CreateTimer(_ => { lock (_sync) StartFlush(); }, null, FlushDelay, Timeout.InfiniteTimeSpan);
        }
    }

    // Gọi khi đang giữ _sync.
    private void StartFlush()
    {
        _timer?.Dispose();
        _timer = null;
        if (_pending.Count == 0)
            return;

        var batch = _pending.ToList();
        _pending.Clear();
        // Gửi trên thread pool: không giữ lock và không chiếm dispatcher của circuit trong lúc gọi HTTP.
        var previous = _sending;
        _sending = Task.Run(() => SendAfterAsync(previous, batch));
    }

    private async Task SendAfterAsync(Task previous, IReadOnlyList<InteractionEventRequest> batch)
    {
        await previous;
        try
        {
            if (!await _analytics.TrackAsync(batch))
                _logger.LogDebug("Analytics không nhận {Count} tương tác; bỏ qua lô này.", batch.Count);
        }
        catch (Exception exception)
        {
            _logger.LogDebug(exception, "Không gửi được {Count} tương tác.", batch.Count);
        }
    }

    public async ValueTask DisposeAsync()
    {
        Task sending;
        lock (_sync)
        {
            if (_disposed)
                return;
            StartFlush();
            _disposed = true;
            sending = _sending;
        }

        await Task.WhenAny(sending, Task.Delay(DisposeWait, _time));
    }

    private static Guid? NullIfEmpty(Guid? id) => id == Guid.Empty ? null : id;

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{0,63}$")]
    private static partial Regex TargetPattern();
}
