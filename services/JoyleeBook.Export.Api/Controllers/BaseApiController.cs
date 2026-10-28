using JoyleeBook.Export.Api.Common;
using Microsoft.AspNetCore.Mvc;

namespace JoyleeBook.Export.Api.Controllers;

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

    protected ActionResult HandleError(ResultError error)
    {
        var (statusCode, title) = error.Type switch
        {
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "Not Found"),
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "Validation Error"),
            ErrorType.Unprocessable => (StatusCodes.Status422UnprocessableEntity, "Unprocessable Entity"),
            ErrorType.Unavailable => (StatusCodes.Status503ServiceUnavailable, "Service Unavailable"),
            _ => (StatusCodes.Status500InternalServerError, "Server Error")
        };

        var isServerError = statusCode >= 500 && error.Type != ErrorType.Unavailable;
        var problemDetails = ProblemDetailsFactory.CreateProblemDetails(
            HttpContext,
            statusCode: statusCode,
            title: title,
            detail: isServerError ? "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau." : error.Description);

        problemDetails.Extensions["errorCode"] = isServerError ? "Server.InternalError" : error.Code;

        return new ObjectResult(problemDetails)
        {
            StatusCode = statusCode
        };
    }
}
