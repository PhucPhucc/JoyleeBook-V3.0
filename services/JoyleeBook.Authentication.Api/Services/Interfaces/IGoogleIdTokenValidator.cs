namespace JoyleeBook.Authentication.Api.Services.Interfaces;

public sealed record GoogleIdentity(string Subject, string Email);

/// <summary>Google chưa được cấu hình hoặc không tải được khóa xác thực; khác với token không hợp lệ.</summary>
public sealed class GoogleSignInUnavailableException : Exception
{
    public GoogleSignInUnavailableException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

public interface IGoogleIdTokenValidator
{
    /// <returns>Danh tính Google, hoặc null khi token không hợp lệ.</returns>
    /// <exception cref="GoogleSignInUnavailableException">Không thể xác thực token lúc này.</exception>
    Task<GoogleIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken);
}
