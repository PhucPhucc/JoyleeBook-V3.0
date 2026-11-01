namespace JoyleeBook.PaymentService.Api.Authentication;

public sealed class GatewayTrustOptions
{
    public const string SectionName = "GatewayTrust";

    public string Key { get; set; } = string.Empty;
}
