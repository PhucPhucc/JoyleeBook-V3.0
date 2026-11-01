namespace JoyleeBook.Web.Shared.Models.Payment;

public sealed record PaymentTransactionResponse(
    Guid Id,
    long OrderCode,
    long AmountVnd,
    long Coins,
    string Status,
    string? PaymentUrl,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc);
