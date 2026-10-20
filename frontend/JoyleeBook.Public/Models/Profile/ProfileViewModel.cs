using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Public.Models.Profile;

public sealed class ProfileViewModel
{
    [StringLength(64, ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.DisplayNameLength))]
    public string? DisplayName { get; set; }

    [StringLength(500, ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.BioLength))]
    public string? Bio { get; set; }

    [StringLength(256, ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.EmailLength))]
    [EmailAddress(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.EmailInvalid))]
    public string? Email { get; set; }
}
