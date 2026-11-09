namespace JoyleeBook.PaymentService.Api.Common.Exceptions;

public sealed class PaymentGatewayUnavailableException : Exception
{
    public PaymentGatewayUnavailableException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
