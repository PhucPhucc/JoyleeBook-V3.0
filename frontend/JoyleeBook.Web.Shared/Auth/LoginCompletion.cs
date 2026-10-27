namespace JoyleeBook.Web.Shared.Auth;

/// <summary>
/// Mã dùng một lần cùng trang mở sau khi <c>/account/complete</c> ghi cookie đăng nhập.
/// <see cref="Username"/>, <see cref="Role"/> giúp trang đăng nhập chuyển tài khoản sang đúng app.
/// </summary>
public sealed record LoginCompletion(string Code, string ReturnUrl, string Username, string Role);
