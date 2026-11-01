namespace JoyleeBook.PaymentService.Api.DTOs.Responses;

public sealed record WalletResponse(
    Guid UserId,
    long Balance,
    DateTime UpdatedAtUtc);
