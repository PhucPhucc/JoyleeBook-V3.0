using JoyleeBook.Community.Api.Common;
using JoyleeBook.Community.Api.DTOs.Requests;
using JoyleeBook.Community.Api.DTOs.Responses;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Repositories.Interfaces;
using JoyleeBook.Community.Api.Services.Interfaces;

namespace JoyleeBook.Community.Api.Services;

public sealed class ContentReportService(IContentReportRepository repository, IReportTargetClient targets) : IContentReportService
{
    public async Task<Result<ContentReportResponse>> ReportAsync(ReportTargetType type, Guid targetId,
        ReportContentRequest request, Guid reporterId, CancellationToken cancellationToken = default)
    {
        var reason = request.Reason?.Trim() ?? string.Empty;
        if (!Enum.IsDefined(type) || targetId == Guid.Empty || reporterId == Guid.Empty)
            return Result<ContentReportResponse>.Failure(Error.Validation("Report.InvalidTarget", "Đối tượng báo cáo không hợp lệ."));
        if (reason.Length is < 1 or > 500)
            return Result<ContentReportResponse>.Failure(Error.Validation("Report.InvalidReason", "Lý do báo cáo phải có từ 1 đến 500 ký tự."));

        var targetResult = await targets.GetAsync(type, targetId, cancellationToken);
        if (targetResult.IsFailure) return Result<ContentReportResponse>.Failure(targetResult.Error);
        var target = targetResult.Value;
        if (target.AuthorId == reporterId)
            return Result<ContentReportResponse>.Failure(Error.Validation("Report.OwnContent", "Bạn không thể báo cáo nội dung của chính mình."));
        if (await repository.ExistsAsync(type, targetId, reporterId, cancellationToken)) return Duplicate();

        var report = new ContentReport
        {
            Id = Guid.NewGuid(), TargetType = type, TargetId = targetId, StoryId = target.StoryId,
            ReporterUserId = reporterId, Reason = reason, Status = ContentReportStatus.Pending,
            CreatedAt = DateTime.UtcNow, TargetTitleSnapshot = target.Title,
            TargetAuthorIdSnapshot = target.AuthorId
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

    private static Result<ContentReportResponse> Duplicate() => Result<ContentReportResponse>.Failure(
        Error.Conflict("Report.Duplicate", "Bạn đã báo cáo nội dung này rồi."));
    private static ContentReportResponse Map(ContentReport r) => new(r.Id, r.TargetType.ToString(), r.TargetId,
        r.StoryId, r.ReporterUserId, r.Reason, r.Status.ToString(), DateTime.SpecifyKind(r.CreatedAt, DateTimeKind.Utc),
        r.TargetTitleSnapshot, r.TargetAuthorIdSnapshot);
}
