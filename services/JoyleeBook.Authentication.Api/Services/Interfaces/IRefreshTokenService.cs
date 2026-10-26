using JoyleeBook.Authentication.Api.DTOs.Responses;
using JoyleeBook.Authentication.Api.Entities;

namespace JoyleeBook.Authentication.Api.Services.Interfaces;

public interface IRefreshTokenService
{
    /// <summary>Mở phiên đăng nhập mới: cấp access token và refresh token cùng SessionId.</summary>
    Task<SignInResponse> IssueAsync(UserAccount account, CancellationToken cancellationToken);

    /// <summary>Xoay vòng refresh token; trả về null nếu token không hợp lệ, hết hạn, đã thu hồi hoặc tài khoản bị khóa.</summary>
    Task<SignInResponse?> RefreshAsync(string refreshToken, CancellationToken cancellationToken);

    Task RevokeSessionAsync(Guid sessionId, CancellationToken cancellationToken);

    Task RevokeAllForUserAsync(Guid userAccountId, CancellationToken cancellationToken);
}
