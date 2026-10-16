using JoyleeBook.Community.Api.Common;
using JoyleeBook.Community.Api.DTOs.Requests;
using JoyleeBook.Community.Api.DTOs.Responses;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Repositories.Interfaces;
using JoyleeBook.Community.Api.Services.Interfaces;

namespace JoyleeBook.Community.Api.Services;

public sealed class ContentReportService(IContentReportRepository repository) : IContentReportService
{
    // Snapshot do frontend gửi sau khi đọc đối tượng qua Gateway; Community không gọi Series/Chapters.
    // Đây là dữ liệu client khai báo: kiểm duyệt viên đối chiếu nội dung thật qua link "Xem nội dung".
    public async Task<Result<ContentReportResponse>> ReportAsync(ReportTargetType type, Guid targetId,
        ReportContentRequest request, Guid reporterId, CancellationToken cancellationToken = default)
    {
        var reason = request.Reason?.Trim() ?? string.Empty;
        var title = request.Title?.Trim() ?? string.Empty;
        if (!Enum.IsDefined(type) || targetId == Guid.Empty || reporterId == Guid.Empty
            || request.StoryId == Guid.Empty || request.AuthorId == Guid.Empty
            || (type == ReportTargetType.Series && request.StoryId != targetId))
            return Result<ContentReportResponse>.Failure(Error.Validation("Report.InvalidTarget", "Đối tượng báo cáo không hợp lệ."));
        if (reason.Length is < 1 or > 500)
            return Result<ContentReportResponse>.Failure(Error.Validation("Report.InvalidReason", "Lý do báo cáo phải có từ 1 đến 500 ký tự."));
        if (title.Length is < 1 or > 250)
            return Result<ContentReportResponse>.Failure(Error.Validation("Report.InvalidTitle", "Tiêu đề đối tượng phải có từ 1 đến 250 ký tự."));
        if (request.AuthorId == reporterId)
            return Result<ContentReportResponse>.Failure(Error.Validation("Report.OwnContent", "Bạn không thể báo cáo nội dung của chính mình."));
        if (await repository.ExistsAsync(type, targetId, reporterId, cancellationToken)) return Duplicate();

        var report = new ContentReport
        {
            Id = Guid.NewGuid(), TargetType = type, TargetId = targetId, StoryId = request.StoryId,
            ReporterUserId = reporterId, Reason = reason, Status = ContentReportStatus.Pending,
            CreatedAt = DateTime.UtcNow, TargetTitleSnapshot = title,
            TargetAuthorIdSnapshot = request.AuthorId
        };
        return await repository.TryAddAsync(report, cancellationToken)
            ? Result<ContentReportResponse>.Success(Map(report)) : Duplicate();
    }

    public async Task<Result<PagedResponse<ContentReportResponse>>> GetPageAsync(ReportTargetType? type,
        ContentReportStatus? status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        if ((type.HasValue && !Enum.IsDefined(type.Value)) || (status.HasValue && !Enum.IsDefined(status.Value))
            || page < 1 || pageSize is < 1 or > 50 || (long)(page - 1) * pageSize > int.MaxValue)
            return Result<PagedResponse<ContentReportResponse>>.Failure(
                Error.Validation("Report.InvalidFilter", "Bộ lọc hoặc tham số phân trang không hợp lệ."));
        var (items, total) = await repository.GetPageAsync(type, status, (page - 1) * pageSize, pageSize, cancellationToken);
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

        if (!await repository.TryHandleAsync(reportId, status.Value, moderatorId, note, DateTime.UtcNow, cancellationToken))
        {
            return await repository.GetByIdAsync(reportId, cancellationToken) is null
                ? Result<ContentReportResponse>.Failure(Error.NotFound("Report.NotFound", "Không tìm thấy báo cáo."))
                : Result<ContentReportResponse>.Failure(
                    Error.Conflict("Report.AlreadyHandled", "Báo cáo này đã được xử lý trước đó."));
        }

        var handled = await repository.GetByIdAsync(reportId, cancellationToken);
        return handled is null
            ? Result<ContentReportResponse>.Failure(Error.NotFound("Report.NotFound", "Không tìm thấy báo cáo."))
            : Result<ContentReportResponse>.Success(Map(handled));
    }

    private static Result<ContentReportResponse> Duplicate() => Result<ContentReportResponse>.Failure(
        Error.Conflict("Report.Duplicate", "Bạn đã báo cáo nội dung này rồi."));
    private static ContentReportResponse Map(ContentReport r) => new(r.Id, r.TargetType.ToString(), r.TargetId,
        r.StoryId, r.ReporterUserId, r.Reason, r.Status.ToString(), DateTime.SpecifyKind(r.CreatedAt, DateTimeKind.Utc),
        r.TargetTitleSnapshot, r.TargetAuthorIdSnapshot,
        r.HandledAt is { } handledAt ? DateTime.SpecifyKind(handledAt, DateTimeKind.Utc) : null,
        r.HandledByUserId, r.ModeratorNote);
}
