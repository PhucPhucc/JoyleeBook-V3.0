using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using JoyleeBook.Community.Api.Common;

namespace JoyleeBook.Community.Api.Controllers;

[ApiController]
public abstract class BaseApiController : ControllerBase
{
    // Lấy userId của người đang đăng nhập từ claim NameIdentifier
    protected bool TryGetCurrentUserId(out Guid currentUserId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(userId, out currentUserId);
    }

    // Đổi Result<T> của Service thành HTTP: thành công => 200, lỗi => HandleError
    protected ActionResult HandleResult<T>(Result<T> result)
    {
        if (result.IsSuccess)
        {
            return result.Value is null ? NoContent() : Ok(result.Value);
        }

        return HandleError(result.Error);
    }

    // Result không có dữ liệu: thành công => 204 No Content
    protected ActionResult HandleResult(Result result)
    {
        if (result.IsSuccess)
        {
            return NoContent();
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

    // Map loại lỗi => mã HTTP, trả về dạng ProblemDetails
    private ActionResult HandleError(Error error)
    {
        var (statusCode, title) = error.Type switch
        {
            ErrorType.Unavailable => (StatusCodes.Status503ServiceUnavailable, "Service Unavailable"),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "Not Found"),
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "Validation Error"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            ErrorType.Forbidden => (StatusCodes.Status403Forbidden, "Forbidden"),
            _ => (StatusCodes.Status500InternalServerError, "Server Error")
        };

        var problemDetails = ProblemDetailsFactory.CreateProblemDetails(
            HttpContext,
            statusCode: statusCode,
            title: title,
            detail: error.Description);

        problemDetails.Extensions["errorCode"] = error.Code;

        return new ObjectResult(problemDetails)
        {
            StatusCode = statusCode
        };
    }
}
