namespace JoyleeBook.PaymentService.Api.DTOs.Responses;

public sealed record TransactionStatusResponse(
    long OrderCode,
    string Status,
    long AmountVnd,
    long Coins,
    DateTime? CompletedAtUtc);
