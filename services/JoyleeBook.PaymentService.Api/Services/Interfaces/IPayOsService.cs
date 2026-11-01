using System.Text.Json;

namespace JoyleeBook.PaymentService.Api.Services.Interfaces;

public sealed record CreatePaymentLinkResult(
    string CheckoutUrl,
    string? QrCode,
    string? QrCodeDataUrl,
    string? AccountNumber,
    string? AccountName,
    string? Bin,
    string? Description,
    string? PaymentLinkId);

public interface IPayOsService
{
    Task<CreatePaymentLinkResult> CreatePaymentLinkAsync(
        long orderCode,
        long amountVnd,
        string description,
        CancellationToken cancellationToken = default);

    bool VerifyWebhookSignature(JsonElement dataElement, string receivedSignature);

    Task CancelPaymentLinkAsync(long orderCode, string? cancellationReason = null, CancellationToken cancellationToken = default);

    string? GenerateQrSvgDataUrl(string? content);
}
