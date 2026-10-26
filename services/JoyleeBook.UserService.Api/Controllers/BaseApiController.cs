using JoyleeBook.UserService.Api.Common;
using Microsoft.AspNetCore.Mvc;

namespace JoyleeBook.UserService.Api.Controllers;

[ApiController]
public abstract class BaseApiController : ControllerBase
{
    protected ActionResult HandleResult<T>(Result<T> result, int successStatus = StatusCodes.Status200OK)
    {
        if (result.IsSuccess)
            return StatusCode(successStatus, result.Value);

        var status = result.Error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Unavailable => StatusCodes.Status503ServiceUnavailable,
            ErrorType.RateLimited => StatusCodes.Status429TooManyRequests,
            _ => StatusCodes.Status500InternalServerError
        };
        var problem = ProblemDetailsFactory.CreateProblemDetails(
            HttpContext, statusCode: status, detail: result.Error.Description);
        problem.Extensions["errorCode"] = result.Error.Code;
        return StatusCode(status, problem);
    }
}
