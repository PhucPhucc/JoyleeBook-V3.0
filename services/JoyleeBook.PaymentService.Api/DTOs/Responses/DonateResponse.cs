namespace JoyleeBook.PaymentService.Api.DTOs.Responses;

public sealed record DonateResponse(
    Guid DonationId,
    Guid StoryId,
    long Coins,
    string? Message,
    long SenderBalanceRemaining,
    DateTime CreatedAtUtc);
