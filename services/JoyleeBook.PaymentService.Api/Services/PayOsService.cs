using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using QRCoder;
using JoyleeBook.PaymentService.Api.Common.Exceptions;
using JoyleeBook.PaymentService.Api.Services.Interfaces;
using JoyleeBook.PaymentService.Api.Services.Options;

namespace JoyleeBook.PaymentService.Api.Services;

public sealed class PayOsService : IPayOsService
{
    private readonly HttpClient _httpClient;
    private readonly PayOsOptions _options;
    private readonly ILogger<PayOsService> _logger;
    private readonly IWebHostEnvironment _environment;

    public PayOsService(
        HttpClient httpClient,
        IOptions<PayOsOptions> options,
        ILogger<PayOsService> logger,
        IWebHostEnvironment environment)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
        _environment = environment;
    }

    public async Task<CreatePaymentLinkResult> CreatePaymentLinkAsync(
        long orderCode,
        long amountVnd,
        string description,
        CancellationToken cancellationToken = default)
    {
        var isConfigured = !string.IsNullOrWhiteSpace(_options.ClientId)
                           && !string.IsNullOrWhiteSpace(_options.ApiKey)
                           && !string.IsNullOrWhiteSpace(_options.ChecksumKey);

        if (!isConfigured)
        {
            if (_environment.IsDevelopment())
            {
                _logger.LogWarning(
                    "PayOS credentials are not configured. Returning mock payment link and QR code in Development for orderCode={OrderCode}.",
                    orderCode);

                var mockCheckoutUrl = $"{_options.ReturnUrl}?orderCode={orderCode}&status=PAID&mock=true";
                var mockQrContent = $"https://joyleebook.local/pay/mock/{orderCode}?amount={amountVnd}";
                var mockQrDataUrl = GenerateQrSvgDataUrl(mockQrContent);

                return new CreatePaymentLinkResult(
                    mockCheckoutUrl,
                    mockQrContent,
                    mockQrDataUrl,
                    "999988887777",
                    "CONG TY TNHH JOYLEEBOOK",
                    "970422",
                    description,
                    $"mock-link-{orderCode}");
            }

            _logger.LogError("PayOS credentials are not configured in production.");
            throw new PaymentGatewayUnavailableException("Cổng thanh toán PayOS chưa được cấu hình.");
        }

        try
        {
            var signatureData = $"amount={amountVnd}&cancelUrl={_options.CancelUrl}&description={description}&orderCode={orderCode}&returnUrl={_options.ReturnUrl}";
            var signature = ComputeHmacSha256(signatureData, _options.ChecksumKey);

            var requestBody = new
            {
                orderCode,
                amount = amountVnd,
                description,
                cancelUrl = _options.CancelUrl,
                returnUrl = _options.ReturnUrl,
                signature
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api-merchant.payos.vn/v2/payment-requests");
            request.Headers.Add("x-client-id", _options.ClientId);
            request.Headers.Add("x-api-key", _options.ApiKey);
            request.Content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(request, cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("PayOS responded with HTTP status {StatusCode}. Response: {Response}",
                    response.StatusCode, responseContent);
                throw new PaymentGatewayUnavailableException("Không thể kết nối đến cổng thanh toán PayOS.");
            }

            using var jsonDoc = JsonDocument.Parse(responseContent);
            var root = jsonDoc.RootElement;
            var code = root.GetProperty("code").GetString();
            if (code != "00")
            {
                var desc = root.TryGetProperty("desc", out var descElem) ? descElem.GetString() : "Unknown error";
                _logger.LogError("PayOS error code {Code}: {Desc}", code, desc);
                throw new PaymentGatewayUnavailableException($"Cổng thanh toán từ chối yêu cầu: {desc}");
            }

            var data = root.GetProperty("data");
            var checkoutUrl = data.GetProperty("checkoutUrl").GetString() ?? string.Empty;
            var qrCode = data.TryGetProperty("qrCode", out var qrElem) ? qrElem.GetString() : null;
            var accountNumber = data.TryGetProperty("accountNumber", out var accNumElem) ? accNumElem.GetString() : null;
            var accountName = data.TryGetProperty("accountName", out var accNameElem) ? accNameElem.GetString() : null;
            var bin = data.TryGetProperty("bin", out var binElem) ? binElem.GetString() : null;
            var paymentLinkId = data.TryGetProperty("paymentLinkId", out var idElem) ? idElem.GetString() : null;

            // Sinh ảnh QR code trực tiếp từ chuỗi VietQR của PayOS
            var qrCodeDataUrl = GenerateQrSvgDataUrl(qrCode);

            return new CreatePaymentLinkResult(
                checkoutUrl,
                qrCode,
                qrCodeDataUrl,
                accountNumber,
                accountName,
                bin,
                description,
                paymentLinkId);
        }
        catch (PaymentGatewayUnavailableException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to PayOS API for orderCode={OrderCode}.", orderCode);
            throw new PaymentGatewayUnavailableException("Cổng thanh toán PayOS tạm thời không phản hồi. Vui lòng thử lại sau.", ex);
        }
    }

    public bool VerifyWebhookSignature(JsonElement dataElement, string receivedSignature)
    {
        if (string.IsNullOrWhiteSpace(_options.ChecksumKey) || string.IsNullOrWhiteSpace(receivedSignature))
            return false;

        try
        {
            var sortedPairs = dataElement.EnumerateObject()
                .OrderBy(p => p.Name, StringComparer.Ordinal)
                .Select(p =>
                {
                    var val = p.Value.ValueKind switch
                    {
                        JsonValueKind.Null => string.Empty,
                        JsonValueKind.String => p.Value.GetString() ?? string.Empty,
                        JsonValueKind.Number => p.Value.GetRawText(),
                        JsonValueKind.True => "true",
                        JsonValueKind.False => "false",
                        _ => p.Value.GetRawText()
                    };
                    return $"{p.Name}={val}";
                });

            var dataString = string.Join("&", sortedPairs);
            var computed = ComputeHmacSha256(dataString, _options.ChecksumKey);

            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(computed.ToLowerInvariant()),
                Encoding.UTF8.GetBytes(receivedSignature.ToLowerInvariant()));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xác minh chữ ký webhook PayOS.");
            return false;
        }
    }

    public async Task CancelPaymentLinkAsync(long orderCode, string? cancellationReason = null, CancellationToken cancellationToken = default)
    {
        var isConfigured = !string.IsNullOrWhiteSpace(_options.ClientId)
                           && !string.IsNullOrWhiteSpace(_options.ApiKey)
                           && !string.IsNullOrWhiteSpace(_options.ChecksumKey);

        if (!isConfigured) return;

        try
        {
            var url = $"https://api-merchant.payos.vn/v2/payment-requests/{orderCode}/cancel";
            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.Add("x-client-id", _options.ClientId);
            request.Headers.Add("x-api-key", _options.ApiKey);
            request.Content = System.Net.Http.Json.JsonContent.Create(new
            {
                cancellationReason = string.IsNullOrWhiteSpace(cancellationReason) ? "User cancelled" : cancellationReason
            });

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            _logger.LogInformation("PayOS cancel payment link response: {StatusCode} for orderCode={OrderCode}", response.StatusCode, orderCode);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to call PayOS cancel API for orderCode={OrderCode}. Continuing with local cancellation.", orderCode);
        }
    }

    public string? GenerateQrSvgDataUrl(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return null;

        try
        {
            using var qrGenerator = new QRCodeGenerator();
            using var qrCodeData = qrGenerator.CreateQrCode(content, QRCodeGenerator.ECCLevel.M);
            var svgQrCode = new SvgQRCode(qrCodeData);
            var svgString = svgQrCode.GetGraphic(5);
            var base64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(svgString));
            return $"data:image/svg+xml;base64,{base64}";
        }
        catch
        {
            return null;
        }
    }

    private static string ComputeHmacSha256(string data, string key)
    {
        var keyBytes = Encoding.UTF8.GetBytes(key);
        var dataBytes = Encoding.UTF8.GetBytes(data);
        using var hmac = new HMACSHA256(keyBytes);
        var hash = hmac.ComputeHash(dataBytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
