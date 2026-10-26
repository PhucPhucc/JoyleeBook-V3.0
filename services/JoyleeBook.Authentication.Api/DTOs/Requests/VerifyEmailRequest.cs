using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Authentication.Api.DTOs.Requests;

public sealed record VerifyEmailRequest([Required, StringLength(128)] string Token);
