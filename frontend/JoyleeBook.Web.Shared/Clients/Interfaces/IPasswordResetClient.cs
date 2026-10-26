using JoyleeBook.Web.Shared.Models.Authentication;
using JoyleeBook.Web.Shared.Models.Common;

namespace JoyleeBook.Web.Shared.Clients.Interfaces;

/// <summary>Quên/đặt lại mật khẩu qua liên kết email; người dùng chưa đăng nhập.</summary>
public interface IPasswordResetClient
{
    /// <summary>POST /api/auth/forgot-password. API luôn trả thành công để không lộ email nào đã đăng ký.</summary>
    Task<ApiResponse<object>> RequestResetAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);

    /// <summary>GET /api/auth/validate-reset-token: liên kết còn hiệu lực hay không.</summary>
    Task<ApiResponse<object>> ValidateTokenAsync(string email, string token, CancellationToken cancellationToken = default);

    /// <summary>POST /api/auth/reset-password.</summary>
    Task<ApiResponse<object>> ResetAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
}
