using System.ComponentModel.DataAnnotations;
using JoyleeBook.Web.Shared.Localization;

namespace JoyleeBook.Web.Shared.Models.Payment;

public sealed class DonateRequest
{
    [Required]
    public Guid StoryId { get; set; }

    [Range(10, 10000000, ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.DonationMinCoins))]
    public long Coins { get; set; } = 50;

    [MaxLength(500, ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.DonationMessageLength))]
    public string? Message { get; set; }
}
