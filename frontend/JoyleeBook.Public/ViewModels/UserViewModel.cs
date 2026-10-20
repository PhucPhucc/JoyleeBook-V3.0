using System.ComponentModel.DataAnnotations;
using JoyleeBook.Web.Shared.Models.Authentication;

namespace JoyleeBook.Public.ViewModels;

public sealed class UserViewModel : IValidatableObject
{
    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.UsernameRequired))]
    [StringLength(64, MinimumLength = 3, ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.UsernameLength))]
    [RegularExpression("^[A-Za-z0-9._-]+$", ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.UsernameCharacters))]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.RoleRequired))]
    public string Role { get; set; } = UserRoles.Reader;

    [StringLength(128, MinimumLength = 8, ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.PasswordLength))]
    public string? Password { get; set; }

    public string? ConfirmPassword { get; set; }

    public bool PasswordRequired { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (PasswordRequired && string.IsNullOrWhiteSpace(Password))
        {
            yield return new ValidationResult(ValidationMessages.PasswordRequired, [nameof(Password)]);
        }

        if (!string.IsNullOrEmpty(Password))
        {
            if (!Password.Any(char.IsLetter) || !Password.Any(char.IsDigit))
            {
                yield return new ValidationResult(
                    ValidationMessages.PasswordCharacters,
                    [nameof(Password)]);
            }

            if (!string.Equals(Password, ConfirmPassword, StringComparison.Ordinal))
            {
                yield return new ValidationResult(ValidationMessages.ConfirmPasswordMatch, [nameof(ConfirmPassword)]);
            }
        }
    }
}
