using System.Security.Claims;
using JoyleeBook.Notifications.Api.Common;
using Microsoft.AspNetCore.Mvc;

namespace JoyleeBook.Notifications.Api.Controllers;

[ApiController]
public abstract class BaseApiController : ControllerBase
{
    protected bool TryGetCurrentUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId) && userId != Guid.Empty;

    protected Guid? CurrentUserId =>
        TryGetCurrentUserId(out var userId) ? userId : null;

    protected ActionResult<T> HandleResult<T>(Result<T> result, int successStatus = StatusCodes.Status200OK)
    {
        if (result.IsSuccess)
            return StatusCode(successStatus, result.Value);

        var status = result.Error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        };
        var problem = ProblemDetailsFactory.CreateProblemDetails(
            HttpContext, statusCode: status, detail: result.Error.Description);
        problem.Extensions["errorCode"] = result.Error.Code;
        return StatusCode(status, problem);
    }
}
