using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace JoyleeBook.UserService.Api.DTOs.Requests;

public sealed class UpdateProfileRequest : IValidatableObject
{
    [StringLength(64)]
    public string? DisplayName { get; init; }

    [StringLength(500)]
    public string? Bio { get; init; }

    [StringLength(500)]
    public string? AvatarUrl { get; set; }

    public IFormFile? AvatarFile { get; init; }

    /// <summary>
    /// Email thuộc Authentication API: null = giữ nguyên, chuỗi rỗng = xóa, giá trị khác = đổi email.
    /// </summary>
    [StringLength(256)]
    public string? Email { get; init; }

    /// <summary>Bắt buộc khi đổi hoặc xóa email; chỉ chuyển tiếp cho Authentication, không lưu và không ghi log.</summary>
    [StringLength(128)]
    public string? CurrentPassword { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(AvatarUrl)
            && (!Uri.TryCreate(AvatarUrl.Trim(), UriKind.Absolute, out var avatarUri)
                || avatarUri.Scheme != Uri.UriSchemeHttps))
        {
            yield return new ValidationResult("Avatar URL must be an absolute HTTPS URL.", [nameof(AvatarUrl)]);
        }

        if (!string.IsNullOrWhiteSpace(Email) && !new EmailAddressAttribute().IsValid(Email.Trim()))
        {
            yield return new ValidationResult("Email is invalid.", [nameof(Email)]);
        }
    }
}
