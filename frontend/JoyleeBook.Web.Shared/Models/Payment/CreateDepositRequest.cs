using System.ComponentModel.DataAnnotations;
using JoyleeBook.Web.Shared.Localization;

namespace JoyleeBook.Web.Shared.Models.Payment;

public sealed class CreateDepositRequest
{
    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.DepositAmountRequired))]
    [Range(10000, 50000000, ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.DepositAmountRange))]
    public long AmountVnd { get; set; } = 20000;

    public string Gateway { get; set; } = "PayOS";
}
