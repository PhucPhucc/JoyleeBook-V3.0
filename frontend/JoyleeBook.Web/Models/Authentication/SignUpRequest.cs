using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Web.Models.Authentication;

public sealed class SignUpRequest : IValidatableObject
{
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
    [StringLength(64, MinimumLength = 3, ErrorMessage = "Tên đăng nhập phải có từ 3 đến 64 ký tự.")]
    [RegularExpression("^[A-Za-z0-9._-]+$", ErrorMessage = "Chỉ dùng chữ cái, số, dấu chấm, gạch dưới hoặc gạch ngang.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "Mật khẩu phải có từ 8 đến 128 ký tự.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu.")]
    [Compare(nameof(Password), ErrorMessage = "Mật khẩu nhập lại chưa khớp.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Password.Any(char.IsLetter) || !Password.Any(char.IsDigit))
        {
            yield return new ValidationResult(
                "Mật khẩu cần có ít nhất một chữ cái và một chữ số.",
                [nameof(Password)]);
        }
    }
}
