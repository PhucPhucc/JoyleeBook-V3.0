using System.ComponentModel.DataAnnotations;
using JoyleeBook.Authentication.Api.Constants;

namespace JoyleeBook.Authentication.Api.DTOs.Requests;

public sealed class CreateUserRequest : IValidatableObject
{
    [Required]
    [StringLength(64, MinimumLength = 3)]
    [RegularExpression("^[A-Za-z0-9._-]+$", ErrorMessage = "Username may contain only letters, numbers, periods, underscores, and hyphens.")]
    public string Username { get; init; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 8)]
    public string Password { get; init; } = string.Empty;

    [Required]
    [Compare(nameof(Password), ErrorMessage = "Password confirmation does not match.")]
    public string ConfirmPassword { get; init; } = string.Empty;

    [Required]
    public string Role { get; init; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Username))
        {
            yield return new ValidationResult("Username is required.", [nameof(Username)]);
        }

        if (!Password.Any(char.IsLetter) || !Password.Any(char.IsDigit))
        {
            yield return new ValidationResult(
                "Password must contain at least one letter and one number.",
                [nameof(Password)]);
        }

        if (UserRoles.Normalize(Role) is null)
        {
            yield return new ValidationResult("Role is invalid.", [nameof(Role)]);
        }
    }
}
