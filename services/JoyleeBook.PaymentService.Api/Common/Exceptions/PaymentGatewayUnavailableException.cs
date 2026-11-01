namespace JoyleeBook.PaymentService.Api.Common.Exceptions;

public sealed class PaymentGatewayUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
