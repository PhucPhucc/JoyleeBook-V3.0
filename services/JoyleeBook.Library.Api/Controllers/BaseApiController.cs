using JoyleeBook.Library.Api.Common;
using Microsoft.AspNetCore.Mvc;

namespace JoyleeBook.Library.Api.Controllers;

[ApiController]
public abstract class BaseApiController : ControllerBase
{
    protected ActionResult HandleResult<T>(Result<T> result)
    {
        if (result.IsSuccess)
        {
            return result.Value is null ? NoContent() : Ok(result.Value);
        }

        return HandleError(result.Error);
    }

    protected ActionResult HandleCreatedResult<T>(Result<T> result, string uri)
    {
        if (result.IsSuccess)
        {
            return Created(uri, result.Value);
        }

        return HandleError(result.Error);
    }

    private ActionResult HandleError(Error error)
    {
        var (statusCode, title) = error.Type switch
        {
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "Not Found"),
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "Validation Error"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            ErrorType.Forbidden => (StatusCodes.Status403Forbidden, "Forbidden"),
            ErrorType.Unavailable => (StatusCodes.Status503ServiceUnavailable, "Service Unavailable"),
            _ => (StatusCodes.Status500InternalServerError, "Server Error")
        };

        var isServerError = error.Type == ErrorType.Failure || error.Type == ErrorType.Unavailable || statusCode >= 500;
        var detail = isServerError
            ? "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau."
            : error.Description;

        var problemDetails = ProblemDetailsFactory.CreateProblemDetails(
            HttpContext,
            statusCode: statusCode,
            title: title,
            detail: detail);

        problemDetails.Extensions["errorCode"] = isServerError ? "Server.InternalError" : error.Code;

        return new ObjectResult(problemDetails)
        {
            StatusCode = statusCode
        };
    }
}
