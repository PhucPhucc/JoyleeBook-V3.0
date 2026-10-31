using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Http;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Payment;

namespace JoyleeBook.Web.Shared.Clients;

public sealed class PaymentClient(IApiClient apiClient) : IPaymentClient
{
    public Task<ApiResponse<DepositResponse>> CreateDepositAsync(
        CreateDepositRequest request,
        CancellationToken cancellationToken = default) =>
        apiClient.PostAsync<DepositResponse>("/api/payments/deposits", request, cancellationToken);

    public Task<ApiResponse<DepositResponse>> GetDepositAsync(
        long orderCode,
        CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<DepositResponse>($"/api/payments/deposits/{orderCode}", cancellationToken);

    public Task<ApiResponse<CancelDepositResponse>> CancelDepositAsync(
        long orderCode,
        CancellationToken cancellationToken = default) =>
        apiClient.PostAsync<CancelDepositResponse>($"/api/payments/deposits/{orderCode}/cancel", new { }, cancellationToken);

    public Task<ApiResponse<WalletResponse>> GetWalletAsync(
        CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<WalletResponse>("/api/payments/wallet", cancellationToken);

    public Task<ApiResponse<IReadOnlyList<PaymentTransactionResponse>>> GetTransactionsAsync(
        CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<IReadOnlyList<PaymentTransactionResponse>>("/api/payments/transactions", cancellationToken);

    public Task<ApiResponse<TransactionStatusResponse>> GetTransactionStatusAsync(
        long orderCode,
        CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<TransactionStatusResponse>($"/api/payments/transactions/{orderCode}/status", cancellationToken);

    public Task<ApiResponse<DonateResponse>> DonateToStoryAsync(
        DonateRequest request,
        CancellationToken cancellationToken = default) =>
        apiClient.PostAsync<DonateResponse>("/api/payments/donate", request, cancellationToken);

    public Task<ApiResponse<IReadOnlyList<StoryDonationItemResponse>>> GetStoryDonationsAsync(
        Guid storyId,
        CancellationToken cancellationToken = default) =>
        apiClient.GetAsync<IReadOnlyList<StoryDonationItemResponse>>($"/api/payments/stories/{storyId}/donations", cancellationToken);
}
