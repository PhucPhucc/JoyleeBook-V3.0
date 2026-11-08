using System.Net;
using System.Net.Http.Json;
using JoyleeBook.UserService.Api.Common;
using JoyleeBook.UserService.Api.Services.Interfaces;

namespace JoyleeBook.UserService.Api.Services;

// Authentication tự xác thực JWT nên chỉ cần chuyển tiếp nguyên header Authorization; không log giá trị header.
public sealed class AuthAccountClient : IAuthAccountClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<AuthAccountClient> _logger;

    public AuthAccountClient(HttpClient httpClient, ILogger<AuthAccountClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }
    public Task<Result<AccountInfo>> GetAccountAsync(string authorization, CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Get, "api/auth/me/account", authorization, content: null, cancellationToken);

    public Task<Result<AccountInfo>> UpdateEmailAsync(
        string authorization,
        string email,
        string? currentPassword,
        CancellationToken cancellationToken) =>
        SendAsync(
            HttpMethod.Put,
            "api/auth/me/email",
            authorization,
            JsonContent.Create(new { Email = email, CurrentPassword = currentPassword }),
            cancellationToken);

    private async Task<Result<AccountInfo>> SendAsync(
        HttpMethod method,
        string path,
        string authorization,
        HttpContent? content,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        request.Headers.TryAddWithoutValidation("Authorization", authorization);

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            switch (response.StatusCode)
            {
                case HttpStatusCode.Unauthorized:
                    return Result<AccountInfo>.Failure(
                        Error.Unauthorized("Profile.Unauthorized", "Phiên đăng nhập không còn hợp lệ."));
                case HttpStatusCode.Conflict:
                    return Result<AccountInfo>.Failure(
                        Error.Conflict("Profile.EmailTaken", "Email này đã được tài khoản khác sử dụng."));
                case HttpStatusCode.BadRequest:
                    return Result<AccountInfo>.Failure(await ReadErrorCodeAsync(response, cancellationToken) switch
                    {
                        "Account.InvalidPassword" => Error.Validation(
                            "Profile.InvalidPassword", "Mật khẩu hiện tại không đúng."),
                        "Account.PasswordNotSet" => Error.Validation(
                            "Profile.PasswordNotSet", "Tài khoản chưa có mật khẩu. Hãy tạo mật khẩu bằng chức năng quên mật khẩu trước."),
                        _ => Error.Validation("Profile.InvalidEmail", "Email không hợp lệ.")
                    });
                case HttpStatusCode.TooManyRequests:
                    return Result<AccountInfo>.Failure(await ReadErrorCodeAsync(response, cancellationToken) switch
                    {
                        "Account.PasswordAttemptsExceeded" => Error.RateLimited(
                            "Profile.PasswordAttemptsExceeded", "Nhập sai mật khẩu quá nhiều lần. Vui lòng thử lại sau."),
                        _ => Error.RateLimited(
                            "Profile.EmailVerificationTooSoon", "Email xác minh vừa được gửi. Vui lòng đợi trước khi gửi lại.")
                    });
                case HttpStatusCode.ServiceUnavailable when method == HttpMethod.Put:
                    return Result<AccountInfo>.Failure(Error.Unavailable(
                        "Profile.EmailVerificationSendFailed", "Chưa gửi được email xác minh. Vui lòng thử lại sau."));
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Authentication trả {StatusCode} cho {Method} {Path}", (int)response.StatusCode, method, path);
                return AccountUnavailable();
            }

            var account = await response.Content.ReadFromJsonAsync<AccountInfo>(cancellationToken);
            return account is null ? AccountUnavailable() : Result<AccountInfo>.Success(account);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            _logger.LogWarning(exception, "Không gọi được Authentication cho {Method} {Path}", method, path);
            return AccountUnavailable();
        }
    }

    private static async Task<string?> ReadErrorCodeAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var body = await response.Content.ReadFromJsonAsync<ErrorContract>(cancellationToken);
            return body?.ErrorCode;
        }
        catch (Exception exception) when (exception is System.Text.Json.JsonException or NotSupportedException)
        {
            return null;
        }
    }

    private sealed record ErrorContract(string? ErrorCode);

    private static Result<AccountInfo> AccountUnavailable() => Result<AccountInfo>.Failure(
        Error.Unavailable("Profile.AccountUnavailable", "Chưa thể kết nối dịch vụ tài khoản. Vui lòng thử lại sau."));
}
