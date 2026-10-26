using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Authentication.Api.DTOs;

public sealed class ForgotPasswordRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
}
