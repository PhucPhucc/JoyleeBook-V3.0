using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Authentication.Api.DTOs.Requests;

public sealed class GoogleSignInRequest
{
    [Required]
    [StringLength(4096, MinimumLength = 1)]
    public string IdToken { get; init; } = string.Empty;
}
