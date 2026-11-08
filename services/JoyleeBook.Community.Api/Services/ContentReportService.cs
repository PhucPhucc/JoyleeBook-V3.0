using JoyleeBook.Community.Api.Common;
using JoyleeBook.Community.Api.DTOs.Requests;
using JoyleeBook.Community.Api.DTOs.Responses;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Repositories.Interfaces;
using JoyleeBook.Community.Api.Services.Interfaces;

namespace JoyleeBook.Community.Api.Services;

public sealed class ContentReportService : IContentReportService
{
    private readonly IContentReportRepository _repository;
    private readonly IReportTargetClient _targets;
    private readonly IReportContentClient _contents;
    private readonly IReportNotificationQueue _notifications;

    public ContentReportService(
        IContentReportRepository repository,
        IReportTargetClient targets,
        IReportContentClient contents,
        IReportNotificationQueue notifications)
    {
        _repository = repository;
        _targets = targets;
        _contents = contents;
        _notifications = notifications;
    }
    // Snapshot tiêu đề/tác giả lấy trực tiếp từ Series/Chapters lúc báo cáo, không tin dữ liệu client gửi.
    public async Task<Result<ContentReportResponse>> ReportAsync(ReportTargetType type, Guid targetId,
        ReportContentRequest request, Guid reporterId, CancellationToken cancellationToken = default)
    {
        var reason = request.Reason?.Trim() ?? string.Empty;
        if (!Enum.IsDefined(type) || targetId == Guid.Empty || reporterId == Guid.Empty)
            return Result<ContentReportResponse>.Failure(Error.Validation("Report.InvalidTarget", "Đối tượng báo cáo không hợp lệ."));
        if (reason.Length is < 1 or > 500)
            return Result<ContentReportResponse>.Failure(Error.Validation("Report.InvalidReason", "Lý do báo cáo phải có từ 1 đến 500 ký tự."));

        var targetResult = await _targets.GetAsync(type, targetId, cancellationToken);
        if (targetResult.IsFailure) return Result<ContentReportResponse>.Failure(targetResult.Error);
        var target = targetResult.Value!;
        if (target.AuthorId == reporterId)
            return Result<ContentReportResponse>.Failure(Error.Validation("Report.OwnContent", "Bạn không thể báo cáo nội dung của chính mình."));
        if (await _repository.ExistsAsync(type, targetId, reporterId, cancellationToken)) return Duplicate();

        var report = new ContentReport
        {
            Id = Guid.NewGuid(), TargetType = type, TargetId = targetId, StoryId = target.StoryId,
            ReporterUserId = reporterId, Reason = reason, Status = ContentReportStatus.Pending,
            CreatedAt = DateTime.UtcNow, TargetTitleSnapshot = target.Title,
            TargetAuthorIdSnapshot = target.AuthorId
        };
        return await _repository.TryAddAsync(report, cancellationToken)
            ? Result<ContentReportResponse>.Success(Map(report)) : Duplicate();
    }

    public async Task<Result<PagedResponse<ContentReportResponse>>> GetPageAsync(ReportTargetType? type,
        ContentReportStatus? status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        if ((type.HasValue && !Enum.IsDefined(type.Value)) || (status.HasValue && !Enum.IsDefined(status.Value))
            || page < 1 || pageSize is < 1 or > 50 || (long)(page - 1) * pageSize > int.MaxValue)
            return Result<PagedResponse<ContentReportResponse>>.Failure(
                Error.Validation("Report.InvalidFilter", "Bộ lọc hoặc tham số phân trang không hợp lệ."));
        var (items, total) = await _repository.GetPageAsync(type, status, (page - 1) * pageSize, pageSize, cancellationToken);
        return Result<PagedResponse<ContentReportResponse>>.Success(new(
            items.Select(Map).ToList(), page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize)));
    }

    public async Task<Result<ContentReportResponse>> HandleAsync(Guid reportId, UpdateContentReportStatusRequest request,
        Guid moderatorId, CancellationToken cancellationToken = default)
    {
        // So khớp đúng tên trạng thái; Enum.TryParse nhận cả số và chuỗi ghép như "Pending,Resolved".
        ContentReportStatus? status = request.Status?.Trim() switch
        {
            var value when string.Equals(value, nameof(ContentReportStatus.Resolved), StringComparison.OrdinalIgnoreCase)
                => ContentReportStatus.Resolved,
            var value when string.Equals(value, nameof(ContentReportStatus.Dismissed), StringComparison.OrdinalIgnoreCase)
                => ContentReportStatus.Dismissed,
            _ => null
        };
        if (reportId == Guid.Empty || moderatorId == Guid.Empty || status is null)
            return Result<ContentReportResponse>.Failure(
                Error.Validation("Report.InvalidStatus", "Trạng thái xử lý phải là Resolved hoặc Dismissed."));
        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (note?.Length > 500)
            return Result<ContentReportResponse>.Failure(
                Error.Validation("Report.InvalidNote", "Ghi chú xử lý tối đa 500 ký tự."));

        var report = await _repository.GetByIdAsync(reportId, cancellationToken);
        if (report is null)
            return Result<ContentReportResponse>.Failure(Error.NotFound("Report.NotFound", "Không tìm thấy báo cáo."));
        if (report.Status != ContentReportStatus.Pending)
            return Result<ContentReportResponse>.Failure(
                Error.Conflict("Report.AlreadyHandled", "Báo cáo này đã được xử lý trước đó."));

        // Ẩn nội dung trước khi đánh dấu Resolved: nếu service nội dung lỗi, report vẫn Pending để thử lại.
        if (status.Value == ContentReportStatus.Resolved)
        {
            var hideResult = await _contents.HideAsync(report.TargetType, report.TargetId, cancellationToken);
            if (hideResult.IsFailure)
                return Result<ContentReportResponse>.Failure(hideResult.Error);
        }

        if (!await _repository.TryHandleAsync(reportId, status.Value, moderatorId, note, DateTime.UtcNow, cancellationToken))
        {
            return Result<ContentReportResponse>.Failure(
                Error.Conflict("Report.AlreadyHandled", "Báo cáo này đã được xử lý trước đó."));
        }

        var handled = await _repository.GetByIdAsync(reportId, cancellationToken);
        if (handled is null)
            return Result<ContentReportResponse>.Failure(Error.NotFound("Report.NotFound", "Không tìm thấy báo cáo."));

        // Trạng thái đã lưu; thông báo cho người báo cáo được gửi nền (best-effort) nên không làm chậm hay hỏng kết quả.
        var message = handled.Status == ContentReportStatus.Resolved
            ? $"Báo cáo của bạn về \"{handled.TargetTitleSnapshot}\" đã được xác nhận vi phạm. Cảm ơn bạn đã góp phần giữ cộng đồng an toàn."
            : $"Báo cáo của bạn về \"{handled.TargetTitleSnapshot}\" đã được xem xét và không phát hiện vi phạm.";
        var url = handled.TargetType == ReportTargetType.Series
            ? $"/series/{handled.TargetId}"
            : $"/series/{handled.StoryId}/chapters/{handled.TargetId}";
        _notifications.TryEnqueue(new ReportNotificationPayload(handled.ReporterUserId, message, url));
        return Result<ContentReportResponse>.Success(Map(handled));
    }

    public Task<int> DeletePendingForChapterAsync(Guid chapterId, CancellationToken cancellationToken = default) =>
        _repository.DeletePendingForChapterAsync(chapterId, cancellationToken);

    public Task<int> DeletePendingForStoryAsync(Guid storyId, CancellationToken cancellationToken = default) =>
        _repository.DeletePendingForStoryAsync(storyId, cancellationToken);

    private static Result<ContentReportResponse> Duplicate() => Result<ContentReportResponse>.Failure(
        Error.Conflict("Report.Duplicate", "Bạn đã báo cáo nội dung này rồi."));
    private static ContentReportResponse Map(ContentReport r) => new(r.Id, r.TargetType.ToString(), r.TargetId,
        r.StoryId, r.ReporterUserId, r.Reason, r.Status.ToString(), DateTime.SpecifyKind(r.CreatedAt, DateTimeKind.Utc),
        r.TargetTitleSnapshot, r.TargetAuthorIdSnapshot,
        r.HandledAt is { } handledAt ? DateTime.SpecifyKind(handledAt, DateTimeKind.Utc) : null,
        r.HandledByUserId, r.ModeratorNote);
}
