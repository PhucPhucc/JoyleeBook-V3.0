using System.ComponentModel.DataAnnotations;
using JoyleeBook.Web.Localization;

namespace JoyleeBook.Web.Models.Authentication;

public sealed class ResetPasswordViewModel : IValidatableObject
{
    public string Email { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.PasswordRequired))]
    [StringLength(128, MinimumLength = 8, ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.PasswordLength))]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.ConfirmPasswordRequired))]
    public string ConfirmPassword { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrEmpty(NewPassword) && (!NewPassword.Any(char.IsLetter) || !NewPassword.Any(char.IsDigit)))
        {
            yield return new ValidationResult(ValidationMessages.PasswordCharacters, [nameof(NewPassword)]);
        }

        if (!string.Equals(NewPassword, ConfirmPassword, StringComparison.Ordinal))
        {
            yield return new ValidationResult(ValidationMessages.ConfirmPasswordMatch, [nameof(ConfirmPassword)]);
        }
    }
}
