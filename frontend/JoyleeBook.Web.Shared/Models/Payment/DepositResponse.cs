namespace JoyleeBook.Web.Shared.Models.Payment;

public sealed record DepositResponse(
    Guid TransactionId,
    long OrderCode,
    long AmountVnd,
    long Coins,
    string Status,
    string? CheckoutUrl,
    string? QrCode,
    string? QrCodeDataUrl,
    string? AccountNumber,
    string? AccountName,
    string? Bin,
    string? Description,
    DateTime ExpiredAtUtc);
