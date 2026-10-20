namespace JoyleeBook.Authentication.Api.DTOs.Responses;

/// <summary>Thông tin tối thiểu để hiển thị tên người dùng thay cho Id (ví dụ trang kiểm duyệt).</summary>
public sealed record UserSummaryResponse(Guid Id, string Username);
