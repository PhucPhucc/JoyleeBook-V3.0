namespace JoyleeBook.Web.Shared.Models.Payment;

public sealed record WalletResponse(
    Guid UserId,
    long Balance,
    DateTime UpdatedAtUtc);
