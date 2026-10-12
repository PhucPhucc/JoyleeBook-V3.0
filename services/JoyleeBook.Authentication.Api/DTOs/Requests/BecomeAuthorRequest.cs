using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Authentication.Api.DTOs.Requests;

public sealed class BecomeAuthorRequest : IValidatableObject
{
    public bool AcceptTerms { get; init; }

    [Required]
    [StringLength(32)]
    public string TermsVersion { get; init; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!AcceptTerms)
        {
            yield return new ValidationResult("You must accept the author terms.", [nameof(AcceptTerms)]);
        }
    }
}
