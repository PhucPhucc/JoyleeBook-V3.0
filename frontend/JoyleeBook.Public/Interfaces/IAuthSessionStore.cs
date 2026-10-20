using JoyleeBook.Web.Shared.Models.Authentication;

namespace JoyleeBook.Public.Interfaces;

/// <summary>
/// Phiên đăng nhập của circuit. Token nằm trong cookie HttpOnly của trình duyệt; circuit chỉ giữ bản access token trong bộ nhớ server.
/// </summary>
public interface IAuthSessionStore
{
    /// <summary>Raised after sign-in, refresh, sign-out or when the refresh token is rejected.</summary>
    event Action? SessionChanged;

    /// <summary>Phiên hiện tại; access token có thể đã hết hạn.</summary>
    BrowserAuthSession? Current { get; }

    /// <summary>True khi trình duyệt còn refresh token cookie để xin access token mới.</summary>
    bool CanRefresh { get; }

    /// <summary>
    /// Trả về phiên có access token còn hạn, tự làm mới qua refresh token cookie khi sắp hết hạn
    /// hoặc khi <paramref name="forceRefresh"/> là true. Trả về null nếu không còn phiên dùng được.
    /// </summary>
    Task<BrowserAuthSession?> GetValidAsync(bool forceRefresh = false, CancellationToken cancellationToken = default);

    /// <summary>Lưu token do API cấp vào cookie HttpOnly; trả về false nếu access token không đọc được.</summary>
    Task<bool> SetAsync(SignInResponse response, CancellationToken cancellationToken = default);

    Task ClearAsync(CancellationToken cancellationToken = default);
}
