using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Authentication.Api.DTOs;

public sealed class ReviewAuthorApplicationRequest
{
    [StringLength(500)]
    public string? Note { get; init; }
}
