using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Web.Models.Authentication;

public sealed class SignInRequest
{
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
    [StringLength(64, ErrorMessage = "Tên đăng nhập không được vượt quá 64 ký tự.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [StringLength(256, ErrorMessage = "Mật khẩu không được vượt quá 256 ký tự.")]
    public string Password { get; set; } = string.Empty;
}
