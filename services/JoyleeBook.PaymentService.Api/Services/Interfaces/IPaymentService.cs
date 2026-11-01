using System.Text.Json;
using JoyleeBook.PaymentService.Api.DTOs;
using JoyleeBook.PaymentService.Api.DTOs.Requests;
using JoyleeBook.PaymentService.Api.DTOs.Responses;

namespace JoyleeBook.PaymentService.Api.Services.Interfaces;

public interface IPaymentService
{
    Task<DepositResponse> CreateDepositAsync(
        Guid userId,
        CreateDepositRequest request,
        CancellationToken cancellationToken = default);

    Task<WalletResponse> GetOrCreateWalletAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PaymentTransactionResponse>> GetUserTransactionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<TransactionStatusResponse?> GetTransactionStatusAsync(
        long orderCode,
        CancellationToken cancellationToken = default);

    Task<DepositResponse?> GetDepositByOrderCodeAsync(
        long orderCode,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<bool> CancelDepositAsync(
        long orderCode,
        Guid userId,
        string? reason = null,
        CancellationToken cancellationToken = default);

    Task<DonateResponse> DonateToStoryAsync(
        Guid senderUserId,
        DonateRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StoryDonationItemResponse>> GetStoryDonationsAsync(
        Guid storyId,
        CancellationToken cancellationToken = default);

    Task<WebhookProcessResult> ProcessWebhookAsync(
        JsonElement rootElement,
        CancellationToken cancellationToken = default);
}
