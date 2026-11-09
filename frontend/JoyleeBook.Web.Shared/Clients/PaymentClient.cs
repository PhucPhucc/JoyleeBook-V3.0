using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Http;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Payment;

namespace JoyleeBook.Web.Shared.Clients;

public sealed class PaymentClient : IPaymentClient
{
    private readonly IApiClient _apiClient;

    public PaymentClient(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public Task<ApiResponse<DepositResponse>> CreateDepositAsync(
        CreateDepositRequest request,
        CancellationToken cancellationToken = default) =>
        _apiClient.PostAsync<DepositResponse>("/api/payments/deposits", request, cancellationToken);

    public Task<ApiResponse<DepositResponse>> GetDepositAsync(
        long orderCode,
        CancellationToken cancellationToken = default) =>
        _apiClient.GetAuthorizedAsync<DepositResponse>($"/api/payments/deposits/{orderCode}", cancellationToken);

    public Task<ApiResponse<CancelDepositResponse>> CancelDepositAsync(
        long orderCode,
        CancellationToken cancellationToken = default) =>
        _apiClient.PostAsync<CancelDepositResponse>($"/api/payments/deposits/{orderCode}/cancel", new { }, cancellationToken);

    public Task<ApiResponse<WalletResponse>> GetWalletAsync(
        CancellationToken cancellationToken = default) =>
        _apiClient.GetAuthorizedAsync<WalletResponse>("/api/payments/wallet", cancellationToken);

    public Task<ApiResponse<IReadOnlyList<PaymentTransactionResponse>>> GetTransactionsAsync(
        CancellationToken cancellationToken = default) =>
        _apiClient.GetAuthorizedAsync<IReadOnlyList<PaymentTransactionResponse>>("/api/payments/transactions", cancellationToken);

    public Task<ApiResponse<TransactionStatusResponse>> GetTransactionStatusAsync(
        long orderCode,
        CancellationToken cancellationToken = default) =>
        _apiClient.GetAuthorizedAsync<TransactionStatusResponse>($"/api/payments/transactions/{orderCode}/status", cancellationToken);

    public Task<ApiResponse<DonateResponse>> DonateToStoryAsync(
        DonateRequest request,
        CancellationToken cancellationToken = default) =>
        _apiClient.PostAsync<DonateResponse>("/api/payments/donate", request, cancellationToken);

    public Task<ApiResponse<IReadOnlyList<StoryDonationItemResponse>>> GetStoryDonationsAsync(
        Guid storyId,
        CancellationToken cancellationToken = default) =>
        _apiClient.GetAsync<IReadOnlyList<StoryDonationItemResponse>>($"/api/payments/stories/{storyId}/donations", cancellationToken);
}
