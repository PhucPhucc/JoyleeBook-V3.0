using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JoyleeBook.Community.Api.DTOs.Requests;
using JoyleeBook.Community.Api.DTOs.Responses;
using JoyleeBook.Community.Api.Services.Interfaces;

namespace JoyleeBook.Community.Api.Controllers;

// API đánh giá: /api/ratings (Gateway route ratings => Community)
[Route("api/ratings")]
public class RatingsController : BaseApiController
{
    private readonly IRatingService _ratingService;

    public RatingsController(IRatingService ratingService)
    {
        _ratingService = ratingService;
    }
    // Công khai: thống kê đánh giá của truyện
    [HttpGet("series/{seriesId:guid}")]
    [ProducesResponseType(typeof(SeriesRatingSummaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> GetSeriesRatingSummary(Guid seriesId, CancellationToken cancellationToken)
    {
        var result = await _ratingService.GetSeriesRatingSummaryAsync(seriesId, cancellationToken);
        return HandleResult(result);
    }

    // Công khai: thống kê rút gọn nhiều truyện, ví dụ /api/ratings/series?ids=..&ids=..
    [HttpGet("series")]
    [ProducesResponseType(typeof(IReadOnlyList<SeriesRatingBriefResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> GetSeriesRatingBriefs([FromQuery] Guid[] ids, CancellationToken cancellationToken)
    {
        var result = await _ratingService.GetSeriesRatingBriefsAsync(ids, cancellationToken);
        return HandleResult(result);
    }

    // Cần đăng nhập: đánh giá của chính mình
    [HttpGet("series/{seriesId:guid}/my-rating")]
    [Authorize]
    [ProducesResponseType(typeof(RatingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetMyRating(Guid seriesId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _ratingService.GetUserRatingAsync(seriesId, userId, cancellationToken);
        return HandleResult(result);
    }

    // Cần đăng nhập: đánh giá (lần đầu tạo, lần sau cập nhật)
    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(RatingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> RateSeries([FromBody] RateSeriesRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _ratingService.RateSeriesAsync(request, userId, cancellationToken);
        return HandleResult(result);
    }

    // Cần đăng nhập: cập nhật điểm
    [HttpPut("series/{seriesId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(RatingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdateRating(
        Guid seriesId,
        [FromBody] UpdateRatingRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _ratingService.UpdateRatingAsync(seriesId, request, userId, cancellationToken);
        return HandleResult(result);
    }

    // Cần đăng nhập: xóa đánh giá của mình
    [HttpDelete("series/{seriesId:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteRating(Guid seriesId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _ratingService.DeleteRatingAsync(seriesId, userId, cancellationToken);
        return HandleResult(result);
    }
}
