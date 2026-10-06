using System.ComponentModel.DataAnnotations;
using JoyleeBook.Web.Models.Authentication;

namespace JoyleeBook.Web.Models.User;

public sealed class UserViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
    [StringLength(64, MinimumLength = 3, ErrorMessage = "Tên đăng nhập phải có từ 3 đến 64 ký tự.")]
    [RegularExpression("^[A-Za-z0-9._-]+$", ErrorMessage = "Tên đăng nhập chỉ được chứa chữ, số, dấu chấm, gạch dưới và gạch ngang.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn vai trò.")]
    public string Role { get; set; } = UserRoles.Reader;

    [StringLength(128, MinimumLength = 8, ErrorMessage = "Mật khẩu phải có từ 8 đến 128 ký tự.")]
    public string? Password { get; set; }

    public string? ConfirmPassword { get; set; }

    public bool PasswordRequired { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (PasswordRequired && string.IsNullOrWhiteSpace(Password))
        {
            yield return new ValidationResult("Vui lòng nhập mật khẩu.", [nameof(Password)]);
        }

        if (!string.IsNullOrEmpty(Password))
        {
            if (!Password.Any(char.IsLetter) || !Password.Any(char.IsDigit))
            {
                yield return new ValidationResult(
                    "Mật khẩu phải có ít nhất một chữ cái và một chữ số.",
                    [nameof(Password)]);
            }

            if (!string.Equals(Password, ConfirmPassword, StringComparison.Ordinal))
            {
                yield return new ValidationResult("Mật khẩu xác nhận không khớp.", [nameof(ConfirmPassword)]);
            }
        }
    }
}
