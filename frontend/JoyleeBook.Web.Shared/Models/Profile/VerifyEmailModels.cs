namespace JoyleeBook.Web.Shared.Models.Profile;

public sealed record VerifyEmailRequest(string Token);

public sealed record VerifyEmailResponse(string Email);
