namespace JoyleeBook.PaymentService.Api.Entities;

public static class WalletTransactionType
{
    public const string Deposit = "Deposit";
    public const string DonateSend = "DonateSend";
    public const string DonateReceive = "DonateReceive";
}

public sealed class WalletTransactionHistory
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string Type { get; set; } = string.Empty;

    public long Amount { get; set; }

    public long BalanceAfter { get; set; }

    public string? ReferenceType { get; set; }

    public Guid? ReferenceId { get; set; }

    public string? Description { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
