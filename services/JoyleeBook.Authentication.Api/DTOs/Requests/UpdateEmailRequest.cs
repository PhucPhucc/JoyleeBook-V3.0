using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Authentication.Api.DTOs.Requests;

/// <summary>
/// Email dùng để đăng nhập và khôi phục mật khẩu. Null hoặc chuỗi rỗng sẽ xóa email khỏi tài khoản.
/// Đặt email mới hoặc xóa email đều cần <see cref="CurrentPassword"/>; nhập lại email hiện tại thì không.
/// </summary>
public sealed class UpdateEmailRequest : IValidatableObject
{
    [StringLength(256)]
    public string? Email { get; init; }

    [StringLength(128)]
    public string? CurrentPassword { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Email) && !new EmailAddressAttribute().IsValid(Email.Trim()))
        {
            yield return new ValidationResult("Email is invalid.", [nameof(Email)]);
        }
    }
}
