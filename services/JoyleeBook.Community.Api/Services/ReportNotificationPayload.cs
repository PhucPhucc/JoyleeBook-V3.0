namespace JoyleeBook.Community.Api.Services;

// Dữ liệu tối thiểu để thông báo kết quả xử lý báo cáo, dùng chung cho report nội dung và report bình luận.
public sealed record ReportNotificationPayload(Guid ReporterUserId, string Message, string Url);
