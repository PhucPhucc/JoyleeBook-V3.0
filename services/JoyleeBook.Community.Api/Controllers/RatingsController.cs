using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JoyleeBook.Community.Api.DTOs.Requests;
using JoyleeBook.Community.Api.DTOs.Responses;
using JoyleeBook.Community.Api.Services.Interfaces;

namespace JoyleeBook.Community.Api.Controllers;

// API đánh giá: /api/ratings (Gateway route ratings => Community)
[Route("api/ratings")]
public class RatingsController(IRatingService ratingService) : BaseApiController
{
    // Công khai: thống kê đánh giá của truyện
    [HttpGet("story/{storyId:guid}")]
    [ProducesResponseType(typeof(StoryRatingSummaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> GetStoryRatingSummary(Guid storyId, CancellationToken cancellationToken)
    {
        var result = await ratingService.GetStoryRatingSummaryAsync(storyId, cancellationToken);
        return HandleResult(result);
    }

    // Cần đăng nhập: đánh giá của chính mình
    [HttpGet("story/{storyId:guid}/my-rating")]
    [Authorize]
    [ProducesResponseType(typeof(RatingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetMyRating(Guid storyId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await ratingService.GetUserRatingAsync(storyId, userId, cancellationToken);
        return HandleResult(result);
    }

    // Cần đăng nhập: đánh giá (lần đầu tạo, lần sau cập nhật)
    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(RatingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> RateStory([FromBody] RateStoryRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await ratingService.RateStoryAsync(request, userId, cancellationToken);
        return HandleResult(result);
    }

    // Cần đăng nhập: cập nhật điểm
    [HttpPut("story/{storyId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(RatingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdateRating(
        Guid storyId,
        [FromBody] UpdateRatingRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await ratingService.UpdateRatingAsync(storyId, request, userId, cancellationToken);
        return HandleResult(result);
    }

    // Cần đăng nhập: xóa đánh giá của mình
    [HttpDelete("story/{storyId:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteRating(Guid storyId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await ratingService.DeleteRatingAsync(storyId, userId, cancellationToken);
        return HandleResult(result);
    }
}
