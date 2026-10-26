namespace JoyleeBook.Web.Shared.Models.User;

/// <summary>Kết quả <c>GET /api/users/lookup</c>: Id không tồn tại sẽ không có trong danh sách.</summary>
public sealed record UserSummaryResponse(Guid Id, string Username);
