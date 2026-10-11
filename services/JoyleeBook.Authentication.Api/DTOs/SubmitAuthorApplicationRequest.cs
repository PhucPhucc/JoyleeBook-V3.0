using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Authentication.Api.DTOs;

public sealed class SubmitAuthorApplicationRequest
{
    [StringLength(500)]
    public string? Message { get; init; }
}
