namespace JoyleeBook.Authentication.Api.Services.Interfaces;

public interface IEmailService
{
    Task SendPasswordResetEmailAsync(string recipientEmail, string resetUrl, CancellationToken cancellationToken);
}
