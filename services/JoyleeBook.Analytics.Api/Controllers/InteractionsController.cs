using System.Security.Claims;
using JoyleeBook.Analytics.Api.DTOs.Requests;
using JoyleeBook.Analytics.Api.DTOs.Responses;
using JoyleeBook.Analytics.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JoyleeBook.Analytics.Api.Controllers;

/// <summary>[Authorize] ở đây nghĩa là request đi qua Gateway (đúng X-Gateway-Key); khách chưa đăng nhập vẫn hợp lệ.</summary>
[Authorize]
[Route("api/analytics")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class InteractionsController : BaseApiController
{
    private readonly IInteractionService _interactions;

    public InteractionsController(IInteractionService interactions)
    {
        _interactions = interactions;
    }

    /// <summary>Ghi nhận một lô lượt đọc/lượt click. Chỉ đưa lên hàng đợi rồi trả 202; consumer ghi database sau.</summary>
    [HttpPost("events")]
    [ProducesResponseType(typeof(TrackInteractionsResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult> Track(TrackInteractionsRequest request, CancellationToken cancellationToken)
    {
        Guid? userId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
        return HandleResult(await _interactions.TrackAsync(userId, request, cancellationToken),
            StatusCodes.Status202Accepted);
    }

    /// <summary>Thống kê tương tác cho Admin trong <paramref name="days"/> ngày gần nhất (gồm hôm nay).</summary>
    [HttpGet("summary")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(InteractionSummaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> GetSummary(
        [FromQuery] int days = 7,
        [FromQuery] int utcOffsetMinutes = 0,
        CancellationToken cancellationToken = default) =>
        HandleResult(await _interactions.GetSummaryAsync(days, utcOffsetMinutes, cancellationToken));
}
