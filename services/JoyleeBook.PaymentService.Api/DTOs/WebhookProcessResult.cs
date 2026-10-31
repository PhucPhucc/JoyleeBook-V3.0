namespace JoyleeBook.PaymentService.Api.DTOs;

public readonly record struct WebhookProcessResult(bool IsSuccess, bool IsInvalidSignature, string Message)
{
    public static WebhookProcessResult Success(string message = "OK") => new(true, false, message);
    public static WebhookProcessResult InvalidSignature(string message = "Chữ ký webhook không hợp lệ.") => new(false, true, message);
    public static WebhookProcessResult Failed(string message) => new(false, false, message);
}
