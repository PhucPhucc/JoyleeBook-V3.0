namespace JoyleeBook.PaymentService.Api.DTOs.Responses;

public sealed record PaymentTransactionResponse(
    Guid Id,
    long OrderCode,
    long AmountVnd,
    long Coins,
    string Status,
    string? PaymentUrl,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc);
