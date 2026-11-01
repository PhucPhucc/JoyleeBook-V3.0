namespace JoyleeBook.Web.Shared.Models.Payment;

public sealed record TransactionStatusResponse(
    long OrderCode,
    string Status,
    long AmountVnd,
    long Coins,
    DateTime? CompletedAtUtc);
