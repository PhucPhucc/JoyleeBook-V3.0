namespace JoyleeBook.PaymentService.Api.Services.Options;

public sealed class PaymentOptions
{
    public const string SectionName = "Payment";

    public double VndToCoinRate { get; set; } = 0.1;
    public long MinDepositAmountVnd { get; set; } = 10000;
    public long MaxDepositAmountVnd { get; set; } = 20000000;
}
