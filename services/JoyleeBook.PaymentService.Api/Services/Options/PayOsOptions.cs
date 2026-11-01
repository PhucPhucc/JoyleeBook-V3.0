namespace JoyleeBook.PaymentService.Api.Services.Options;

public sealed class PayOsOptions
{
    public const string SectionName = "PayOS";

    public string ClientId { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string ChecksumKey { get; set; } = string.Empty;
    public string ReturnUrl { get; set; } = "http://localhost:5080/wallet";
    public string CancelUrl { get; set; } = "http://localhost:5080/wallet";
}
