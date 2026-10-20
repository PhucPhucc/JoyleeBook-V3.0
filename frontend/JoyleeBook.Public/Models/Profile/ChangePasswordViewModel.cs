using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Public.Models.Profile;

public sealed class ChangePasswordViewModel : IValidatableObject
{
    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.CurrentPasswordRequired))]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.PasswordRequired))]
    [StringLength(128, MinimumLength = 8, ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.PasswordLength))]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.ConfirmPasswordRequired))]
    public string ConfirmNewPassword { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrEmpty(NewPassword) && (!NewPassword.Any(char.IsLetter) || !NewPassword.Any(char.IsDigit)))
        {
            yield return new ValidationResult(ValidationMessages.PasswordCharacters, [nameof(NewPassword)]);
        }

        if (!string.IsNullOrEmpty(NewPassword) && string.Equals(NewPassword, CurrentPassword, StringComparison.Ordinal))
        {
            yield return new ValidationResult(ValidationMessages.NewPasswordDifferent, [nameof(NewPassword)]);
        }

        if (!string.Equals(NewPassword, ConfirmNewPassword, StringComparison.Ordinal))
        {
            yield return new ValidationResult(ValidationMessages.ConfirmPasswordMatch, [nameof(ConfirmNewPassword)]);
        }
    }
}
