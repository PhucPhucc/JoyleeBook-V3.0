using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Authentication.Api.DTOs.Requests;

public sealed class ChangePasswordRequest : IValidatableObject
{
    [Required]
    [StringLength(128)]
    public string CurrentPassword { get; init; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 8)]
    public string NewPassword { get; init; } = string.Empty;

    [Required]
    [Compare(nameof(NewPassword), ErrorMessage = "Password confirmation does not match.")]
    public string ConfirmNewPassword { get; init; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!NewPassword.Any(char.IsLetter) || !NewPassword.Any(char.IsDigit))
        {
            yield return new ValidationResult(
                "Password must contain at least one letter and one number.",
                [nameof(NewPassword)]);
        }

        if (string.Equals(NewPassword, CurrentPassword, StringComparison.Ordinal))
        {
            yield return new ValidationResult(
                "New password must be different from the current password.",
                [nameof(NewPassword)]);
        }
    }
}
