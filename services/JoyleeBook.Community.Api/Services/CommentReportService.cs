using JoyleeBook.Community.Api.Common;
using JoyleeBook.Community.Api.DTOs.Requests;
using JoyleeBook.Community.Api.DTOs.Responses;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Repositories.Interfaces;
using JoyleeBook.Community.Api.Services.Interfaces;

namespace JoyleeBook.Community.Api.Services;

// Service: nghiệp vụ báo cáo bình luận vi phạm
public class CommentReportService : ICommentReportService
{
    private readonly ICommentRepository _commentRepository;
    private readonly ICommentReportRepository _reportRepository;
    private readonly IReportNotificationQueue _notifications;

    public CommentReportService(
        ICommentRepository commentRepository,
        ICommentReportRepository reportRepository,
        IReportNotificationQueue notifications)
    {
        _commentRepository = commentRepository;
        _reportRepository = reportRepository;
        _notifications = notifications;
    }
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

        // Bình luận phải tồn tại và chưa bị kiểm duyệt ẩn
        var comment = await _commentRepository.GetByIdAsync(commentId, cancellationToken);
        if (comment is null || comment.IsHidden)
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
        if (await _reportRepository.ExistsAsync(commentId, reporterUserId, cancellationToken))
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

        await _reportRepository.AddAsync(report, cancellationToken);
        await _reportRepository.SaveChangesAsync(cancellationToken);

        return Result<CommentReportResponse>.Success(MapToResponse(report));
    }

    // Admin/Censor xử lý báo cáo: Resolved ẩn bình luận, Dismissed bỏ qua; gửi thông báo nền cho người báo cáo.
    public async Task<Result<CommentReportResponse>> HandleAsync(
        Guid reportId,
        UpdateCommentReportStatusRequest request,
        Guid moderatorId,
        CancellationToken cancellationToken = default)
    {
        // So khớp đúng tên trạng thái; Enum.TryParse nhận cả số và chuỗi ghép như "Pending,Resolved".
        CommentReportStatus? status = request.Status?.Trim() switch
        {
            var value when string.Equals(value, nameof(CommentReportStatus.Resolved), StringComparison.OrdinalIgnoreCase)
                => CommentReportStatus.Resolved,
            var value when string.Equals(value, nameof(CommentReportStatus.Dismissed), StringComparison.OrdinalIgnoreCase)
                => CommentReportStatus.Dismissed,
            _ => null
        };
        if (reportId == Guid.Empty || moderatorId == Guid.Empty || status is null)
        {
            return Result<CommentReportResponse>.Failure(
                Error.Validation("Report.InvalidStatus", "Trạng thái xử lý phải là Resolved hoặc Dismissed."));
        }

        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (note?.Length > MaxReasonLength)
        {
            return Result<CommentReportResponse>.Failure(
                Error.Validation("Report.InvalidNote", $"Ghi chú xử lý tối đa {MaxReasonLength} ký tự."));
        }

        var report = await _reportRepository.GetByIdAsync(reportId, cancellationToken);
        if (report is null)
        {
            return Result<CommentReportResponse>.Failure(
                Error.NotFound("Report.NotFound", "Không tìm thấy báo cáo."));
        }

        if (report.Status != CommentReportStatus.Pending)
        {
            return Result<CommentReportResponse>.Failure(
                Error.Conflict("Report.AlreadyHandled", "Báo cáo này đã được xử lý trước đó."));
        }

        // Resolved => ẩn bình luận vi phạm; Dismissed => giữ nguyên nội dung.
        var hideComment = status.Value == CommentReportStatus.Resolved;
        if (!await _reportRepository.TryHandleAsync(reportId, status.Value, moderatorId, note,
                DateTime.UtcNow, hideComment, cancellationToken))
        {
            return Result<CommentReportResponse>.Failure(
                Error.Conflict("Report.AlreadyHandled", "Báo cáo này đã được xử lý trước đó."));
        }

        var handled = await _reportRepository.GetByIdAsync(reportId, cancellationToken);
        if (handled is null)
        {
            return Result<CommentReportResponse>.Failure(
                Error.NotFound("Report.NotFound", "Không tìm thấy báo cáo."));
        }

        var message = handled.Status == CommentReportStatus.Resolved
            ? "Báo cáo của bạn về một bình luận đã được xác nhận vi phạm. Cảm ơn bạn đã góp phần giữ cộng đồng an toàn."
            : "Báo cáo của bạn về một bình luận đã được xem xét và không phát hiện vi phạm.";
        var url = $"/series/{handled.Comment.SeriesId}/chapters/{handled.Comment.ChapterId}";
        _notifications.TryEnqueue(new ReportNotificationPayload(handled.ReporterUserId, message, url));

        return Result<CommentReportResponse>.Success(MapToResponse(handled));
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

        var (items, totalCount) = await _reportRepository.GetPageAsync(status, page, pageSize, cancellationToken);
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
            r.Comment.Content,
            r.HandledAt,
            r.HandledByUserId,
            r.ModeratorNote);
}
