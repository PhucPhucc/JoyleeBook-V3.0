namespace JoyleeBook.Web.Shared.Auth;

/// <summary>Mã dùng một lần cùng trang mở sau khi <c>/account/complete</c> ghi cookie đăng nhập.</summary>
public sealed record LoginCompletion(string Code, string ReturnUrl);
