using System.ComponentModel.DataAnnotations;
using JoyleeBook.Authentication.Api.Constants;

namespace JoyleeBook.Authentication.Api.DTOs.Requests;

public sealed class UpdateUserRequest : IValidatableObject
{
    [Required]
    [StringLength(64, MinimumLength = 3)]
    [RegularExpression("^[A-Za-z0-9._-]+$", ErrorMessage = "Username may contain only letters, numbers, periods, underscores, and hyphens.")]
    public string Username { get; init; } = string.Empty;

    [Required]
    public string Role { get; init; } = string.Empty;

    [StringLength(128)]
    public string? Password { get; init; }

    public string? ConfirmPassword { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Username))
        {
            yield return new ValidationResult("Username is required.", [nameof(Username)]);
        }

        if (UserRoles.Normalize(Role) is null)
        {
            yield return new ValidationResult("Role is invalid.", [nameof(Role)]);
        }

        if (string.IsNullOrEmpty(Password))
        {
            if (!string.IsNullOrEmpty(ConfirmPassword))
            {
                yield return new ValidationResult(
                    "Password is required when password confirmation is provided.",
                    [nameof(Password)]);
            }

            yield break;
        }

        if (Password.Length < 8 || !Password.Any(char.IsLetter) || !Password.Any(char.IsDigit))
        {
            yield return new ValidationResult(
                "Password must be at least 8 characters and contain at least one letter and one number.",
                [nameof(Password)]);
        }

        if (!string.Equals(Password, ConfirmPassword, StringComparison.Ordinal))
        {
            yield return new ValidationResult(
                "Password confirmation does not match.",
                [nameof(ConfirmPassword)]);
        }
    }
}
