using System.Security.Cryptography;
using System.Text;
using JoyleeBook.SeriesService.Api.Authentication;
using JoyleeBook.SeriesService.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace JoyleeBook.SeriesService.Api.Controllers;

// Endpoint nội bộ để Chapters API báo đồng bộ lại Vector DB khi chương thay đổi (US-63).
// Gateway không có route tới "internal/**", đồng thời endpoint vẫn xác minh khóa nội bộ X-Gateway-Key.
[ApiController]
[Route("internal/series")]
[AllowAnonymous]
public sealed class InternalSeriesVectorSyncController : ControllerBase
{
    private readonly ISeriesVectorSyncService _vectorSyncService;
    private readonly IOptions<GatewayTrustOptions> _trustOptions;

    public InternalSeriesVectorSyncController(
        ISeriesVectorSyncService vectorSyncService,
        IOptions<GatewayTrustOptions> trustOptions)
    {
        _vectorSyncService = vectorSyncService;
        _trustOptions = trustOptions;
    }

    [HttpPost("{seriesId:guid}/sync-vector")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> EnqueueVectorSync(Guid seriesId, CancellationToken cancellationToken)
    {
        if (!HasValidTrustKey())
        {
            return Unauthorized();
        }

        if (seriesId == Guid.Empty)
        {
            return BadRequest();
        }

        await _vectorSyncService.ScheduleUpsertAsync(seriesId, cancellationToken);
        return Accepted();
    }

    private bool HasValidTrustKey()
    {
        var expectedKey = _trustOptions.Value.Key;
        if (string.IsNullOrWhiteSpace(expectedKey) || Encoding.UTF8.GetByteCount(expectedKey) < 32)
        {
            return false;
        }

        if (!Request.Headers.TryGetValue(GatewayHeaderAuthenticationHandler.HeaderGatewayKey, out var keys)
            || keys.Count != 1
            || string.IsNullOrWhiteSpace(keys[0]))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(expectedKey)),
            SHA256.HashData(Encoding.UTF8.GetBytes(keys[0]!)));
    }
}
