using System.ComponentModel.DataAnnotations;
using JoyleeBook.Web.Localization;

namespace JoyleeBook.Web.Models.Authentication;

public sealed class ForgotPasswordViewModel
{
    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.EmailRequired))]
    [EmailAddress(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.EmailInvalid))]
    public string Email { get; set; } = string.Empty;
}
