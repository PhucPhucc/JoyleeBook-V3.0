using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Public.ViewModels;

public sealed class ForgotPasswordViewModel
{
    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.EmailRequired))]
    [EmailAddress(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.EmailInvalid))]
    public string Email { get; set; } = string.Empty;
}
