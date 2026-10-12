using JoyleeBook.Community.Api.Common;
using JoyleeBook.Community.Api.DTOs.Requests;
using JoyleeBook.Community.Api.DTOs.Responses;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Repositories.Interfaces;
using JoyleeBook.Community.Api.Services.Interfaces;

namespace JoyleeBook.Community.Api.Services;

// Service: nghiệp vụ báo cáo bình luận vi phạm
public class CommentReportService(
    ICommentRepository commentRepository,
    ICommentReportRepository reportRepository) : ICommentReportService
{
    private const int MaxReasonLength = 500;
    private const int MaxPageSize = 50;

    // US-41: báo cáo bình luận
    public async Task<Result<CommentReportResponse>> ReportAsync(
        Guid commentId,
        ReportCommentRequest request,
        Guid reporterUserId,
        CancellationToken cancellationToken = default)
    {
        // Lý do bắt buộc, tối đa 500 ký tự
        var reason = request.Reason?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(reason))
        {
            return Result<CommentReportResponse>.Failure(
                Error.Validation("Report.EmptyReason", "Vui lòng nhập lý do báo cáo."));
        }

        if (reason.Length > MaxReasonLength)
        {
            return Result<CommentReportResponse>.Failure(
                Error.Validation("Report.ReasonTooLong", $"Lý do báo cáo tối đa {MaxReasonLength} ký tự."));
        }

        // Bình luận phải tồn tại
        var comment = await commentRepository.GetByIdAsync(commentId, cancellationToken);
        if (comment is null)
        {
            return Result<CommentReportResponse>.Failure(
                Error.NotFound("Comment.NotFound", "Không tìm thấy bình luận."));
        }

        // Không được tự báo cáo bình luận của mình
        if (comment.UserId == reporterUserId)
        {
            return Result<CommentReportResponse>.Failure(
                Error.Validation("Report.OwnComment", "Bạn không thể báo cáo bình luận của chính mình."));
        }

        // Đã báo cáo rồi => 409 Conflict
        if (await reportRepository.ExistsAsync(commentId, reporterUserId, cancellationToken))
        {
            return Result<CommentReportResponse>.Failure(
                Error.Conflict("Report.Duplicate", "Bạn đã báo cáo bình luận này rồi."));
        }

        // Tạo báo cáo ở trạng thái Pending chờ kiểm duyệt
        var report = new CommentReport
        {
            Id = Guid.NewGuid(),
            CommentId = commentId,
            ReporterUserId = reporterUserId,
            Reason = reason,
            Status = CommentReportStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            Comment = comment
        };

        await reportRepository.AddAsync(report, cancellationToken);
        await reportRepository.SaveChangesAsync(cancellationToken);

        return Result<CommentReportResponse>.Success(MapToResponse(report));
    }

    // Kiểm duyệt viên xem danh sách báo cáo, có lọc trạng thái
    public async Task<Result<PagedResponse<CommentReportResponse>>> GetReportsAsync(
        CommentReportStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var (items, totalCount) = await reportRepository.GetPageAsync(status, page, pageSize, cancellationToken);
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return Result<PagedResponse<CommentReportResponse>>.Success(
            new PagedResponse<CommentReportResponse>(items.Select(MapToResponse).ToList(), page, pageSize, totalCount, totalPages));
    }

    // Entity => DTO, kèm thông tin bình luận bị báo cáo
    private static CommentReportResponse MapToResponse(CommentReport r) =>
        new(
            r.Id,
            r.CommentId,
            r.Comment.ChapterId,
            r.ReporterUserId,
            r.Reason,
            r.Status.ToString(),
            r.CreatedAt,
            r.Comment.UserId,
            r.Comment.Username,
            r.Comment.Content);
}
