namespace JoyleeBook.Web.Shared.Models.Payment;

public sealed record DonateResponse(
    Guid DonationId,
    Guid StoryId,
    long Coins,
    string? Message,
    long SenderBalanceRemaining,
    DateTime CreatedAtUtc);
