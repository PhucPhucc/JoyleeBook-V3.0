using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Authentication.Api.DTOs.Requests;

public sealed class RefreshTokenRequest
{
    [Required]
    [StringLength(256, MinimumLength = 1)]
    public string RefreshToken { get; init; } = string.Empty;
}
