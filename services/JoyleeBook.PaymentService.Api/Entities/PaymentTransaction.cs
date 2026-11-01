namespace JoyleeBook.PaymentService.Api.Entities;

public static class PaymentTransactionStatus
{
    public const string Pending = "Pending";
    public const string Success = "Success";
    public const string Paid = "Success"; // Alias for Success
    public const string Cancelled = "Cancelled";
    public const string Expired = "Expired";
    public const string Failed = "Failed";

    public static bool IsSuccessful(string status) =>
        string.Equals(status, Success, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(status, "Paid", StringComparison.OrdinalIgnoreCase);

    public static bool IsFinal(string status) =>
        IsSuccessful(status) ||
        string.Equals(status, Cancelled, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(status, Failed, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(status, Expired, StringComparison.OrdinalIgnoreCase);
}

public sealed class PaymentTransaction
{
    public Guid Id { get; set; }

    public long OrderCode { get; set; }

    public Guid UserId { get; set; }

    public long AmountVnd { get; set; }

    public long Coins { get; set; }

    public string Status { get; set; } = PaymentTransactionStatus.Pending;

    public string? PaymentUrl { get; set; }

    public string? QrCode { get; set; }

    public string PaymentGateway { get; set; } = "PayOS";

    public string? ExternalTransactionId { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public DateTime ExpiredAtUtc { get; set; }

    public string? FailureReason { get; set; }
}
