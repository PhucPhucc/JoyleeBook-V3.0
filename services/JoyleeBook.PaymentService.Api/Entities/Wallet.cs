namespace JoyleeBook.PaymentService.Api.Entities;

public sealed class Wallet
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public long Balance { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = [];
}
