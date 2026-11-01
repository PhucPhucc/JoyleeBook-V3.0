namespace JoyleeBook.Web.Shared.Models.Payment;

public sealed record StoryDonationItemResponse(
    Guid Id,
    Guid SenderUserId,
    long Coins,
    string? Message,
    DateTime CreatedAtUtc);
