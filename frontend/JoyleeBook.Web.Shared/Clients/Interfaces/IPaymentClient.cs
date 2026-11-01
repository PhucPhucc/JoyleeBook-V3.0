using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Payment;

namespace JoyleeBook.Web.Shared.Clients.Interfaces;

public interface IPaymentClient
{
    Task<ApiResponse<DepositResponse>> CreateDepositAsync(
        CreateDepositRequest request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<DepositResponse>> GetDepositAsync(
        long orderCode,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<CancelDepositResponse>> CancelDepositAsync(
        long orderCode,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<WalletResponse>> GetWalletAsync(
        CancellationToken cancellationToken = default);

    Task<ApiResponse<IReadOnlyList<PaymentTransactionResponse>>> GetTransactionsAsync(
        CancellationToken cancellationToken = default);

    Task<ApiResponse<TransactionStatusResponse>> GetTransactionStatusAsync(
        long orderCode,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<DonateResponse>> DonateToStoryAsync(
        DonateRequest request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<IReadOnlyList<StoryDonationItemResponse>>> GetStoryDonationsAsync(
        Guid storyId,
        CancellationToken cancellationToken = default);
}
