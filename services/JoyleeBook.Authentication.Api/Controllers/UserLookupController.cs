using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JoyleeBook.Authentication.Api.Constants;
using JoyleeBook.Authentication.Api.DTOs.Responses;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Controllers;

/// <summary>
/// Đổi Id người dùng thành username cho màn hình kiểm duyệt; tách khỏi <see cref="UsersController"/>
/// vì Censor cũng được dùng còn quản lý tài khoản chỉ dành cho Admin.
/// </summary>
[ApiController]
[Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Censor}")]
[Route("api/users/lookup")]
public sealed class UserLookupController : ControllerBase
{
    public const int MaxIds = 100;
    private readonly IUserManagementService _userManagement;

    public UserLookupController(IUserManagementService userManagement)
    {
        _userManagement = userManagement;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<UserSummaryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<UserSummaryResponse>>> Lookup(
        [FromQuery] Guid[] ids,
        CancellationToken cancellationToken)
    {
        var distinctIds = ids.Where(id => id != Guid.Empty).Distinct().ToArray();
        if (distinctIds.Length > MaxIds)
        {
            return BadRequest(new { message = $"At most {MaxIds} user ids can be looked up at once." });
        }

        return Ok(await _userManagement.GetSummariesAsync(distinctIds, cancellationToken));
    }
}
