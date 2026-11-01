namespace JoyleeBook.PaymentService.Api.Entities;

public sealed class DonationTransaction
{
    public Guid Id { get; set; }

    public Guid SenderUserId { get; set; }

    public Guid AuthorId { get; set; }

    public Guid StoryId { get; set; }

    public long Coins { get; set; }

    public string? Message { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
