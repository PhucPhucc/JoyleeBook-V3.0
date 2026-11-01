namespace JoyleeBook.PaymentService.Api.DTOs.Responses;

public sealed record StoryDonationItemResponse(
    Guid Id,
    Guid SenderUserId,
    long Coins,
    string? Message,
    DateTime CreatedAtUtc);
