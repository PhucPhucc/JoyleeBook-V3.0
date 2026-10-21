using System.Net;
using System.Net.Mail;
using System.Text.Encodings.Web;
using Microsoft.Extensions.Options;
using JoyleeBook.Authentication.Api.Options;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Services;

#pragma warning disable SYSLIB0014 // SmtpClient is obsolete recommendation
public sealed class EmailService : IEmailService
{
    private readonly SmtpOptions _options;
    private readonly ILogger<EmailService> _logger;

    public EmailService(
        IOptions<SmtpOptions> smtpOptions,
        ILogger<EmailService> logger)
    {
        _options = smtpOptions.Value;
        _logger = logger;
    }

    public async Task SendPasswordResetEmailAsync(string recipientEmail, string resetUrl, CancellationToken cancellationToken)
    {
        if (!_options.IsConfigured)
        {
            _logger.LogWarning("SMTP is not configured. Password reset link for {Email}: {ResetUrl}", recipientEmail, resetUrl);
            return;
        }

        try
        {
            var fromEmail = !string.IsNullOrWhiteSpace(_options.FromEmail) ? _options.FromEmail.Trim() : _options.Username!.Trim();
            var fromName = !string.IsNullOrWhiteSpace(_options.FromName) ? _options.FromName.Trim() : "JoyleeBook";
            var username = _options.Username!.Trim();
            var password = _options.Password?.Replace(" ", "").Trim() ?? string.Empty;

            using var message = new MailMessage
            {
                From = new MailAddress(fromEmail, fromName),
                Subject = "[JoyleeBook] Đặt lại mật khẩu của bạn",
                Body = BuildHtmlBody(resetUrl),
                IsBodyHtml = true
            };
            message.To.Add(recipientEmail);

            using var client = new SmtpClient(_options.Host, _options.Port)
            {
                EnableSsl = _options.EnableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(username, password),
                Timeout = 15000
            };

            await client.SendMailAsync(message, cancellationToken);
            _logger.LogInformation("Password reset email sent successfully to {Email}", recipientEmail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send password reset email to {Email}. Reset link was: {ResetUrl}", recipientEmail, resetUrl);
            throw;
        }
    }

    private static string BuildHtmlBody(string resetUrl)
    {
        var encodedUrl = HtmlEncoder.Default.Encode(resetUrl);
        return $@"
<!DOCTYPE html>
<html lang=""vi"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Đặt lại mật khẩu</title>
</head>
<body style=""margin: 0; padding: 0; background-color: #f4f5f8; font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; color: #1e1e2d;"">
    <table role=""presentation"" width=""100%"" border=""0"" cellspacing=""0"" cellpadding=""0"" style=""background-color: #f4f5f8; padding: 40px 16px;"">
        <tr>
            <td align=""center"">
                <table role=""presentation"" width=""100%"" border=""0"" cellspacing=""0"" cellpadding=""0"" style=""max-width: 560px; background-color: #ffffff; border-radius: 16px; overflow: hidden; box-shadow: 0 4px 20px rgba(0, 0, 0, 0.05);"">
                    <!-- Header -->
                    <tr>
                        <td style=""background-color: #7059e6; padding: 32px 40px; text-align: center;"">
                            <span style=""display: inline-block; font-size: 28px; font-weight: 800; color: #ffffff; letter-spacing: -0.5px;"">JoyleeBook</span>
                        </td>
                    </tr>
                    <!-- Content -->
                    <tr>
                        <td style=""padding: 40px;"">
                            <h1 style=""margin: 0 0 16px 0; font-size: 22px; font-weight: 700; color: #1e1e2d;"">Yêu cầu đặt lại mật khẩu</h1>
                            <p style=""margin: 0 0 24px 0; font-size: 15px; line-height: 1.6; color: #4a4b57;"">
                                Xin chào,<br><br>
                                Chúng tôi nhận được yêu cầu đặt lại mật khẩu cho tài khoản JoyleeBook của bạn. Nhấn vào nút bên dưới để tiến hành tạo mật khẩu mới:
                            </p>
                            <!-- Action Button -->
                            <div style=""text-align: center; margin: 32px 0;"">
                                <a href=""{encodedUrl}"" target=""_blank"" style=""display: inline-block; background-color: #7059e6; color: #ffffff; text-decoration: none; font-size: 15px; font-weight: 600; padding: 14px 36px; border-radius: 8px; box-shadow: 0 4px 12px rgba(112, 89, 230, 0.3);"">
                                    Đặt lại mật khẩu
                                </a>
                            </div>
                            <!-- Notice -->
                            <div style=""background-color: #f8f9fc; border-left: 4px solid #7059e6; padding: 14px 16px; border-radius: 6px; margin: 28px 0 20px 0;"">
                                <p style=""margin: 0; font-size: 13px; line-height: 1.5; color: #6c7293;"">
                                    <strong>Lưu ý:</strong> Liên kết này có hiệu lực trong vòng <strong>15 phút</strong>. Nếu bạn không yêu cầu đặt lại mật khẩu, bạn có thể yên tâm bỏ qua email này. Mật khẩu của bạn vẫn an toàn.
                                </p>
                            </div>
                            <p style=""margin: 24px 0 0 0; font-size: 13px; line-height: 1.5; color: #8f92a1; word-break: break-all;"">
                                Nếu nút trên không hoạt động, bạn có thể sao chép liên kết sau vào trình duyệt:<br>
                                <a href=""{encodedUrl}"" style=""color: #7059e6; text-decoration: underline;"">{encodedUrl}</a>
                            </p>
                        </td>
                    </tr>
                    <!-- Footer -->
                    <tr>
                        <td style=""background-color: #fcfcfd; border-top: 1px solid #edf0f5; padding: 24px 40px; text-align: center;"">
                            <p style=""margin: 0; font-size: 12px; color: #9a9cae;"">
                                © 2026 JoyleeBook. Nền tảng đọc và sáng tác truyện trực tuyến.
                            </p>
                        </td>
                    </tr>
                </table>
            </td>
        </tr>
    </table>
</body>
</html>";
    }
}
#pragma warning restore SYSLIB0014
