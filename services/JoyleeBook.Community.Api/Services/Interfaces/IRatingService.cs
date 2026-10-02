using JoyleeBook.Community.Api.Common;
using JoyleeBook.Community.Api.DTOs.Requests;
using JoyleeBook.Community.Api.DTOs.Responses;

namespace JoyleeBook.Community.Api.Services.Interfaces;

public interface IRatingService
{
    Task<Result<RatingResponse>> RateStoryAsync(RateStoryRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<Result<RatingResponse>> UpdateRatingAsync(Guid storyId, UpdateRatingRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<Result<RatingResponse>> GetUserRatingAsync(Guid storyId, Guid userId, CancellationToken cancellationToken = default);
    Task<Result<StoryRatingSummaryResponse>> GetStoryRatingSummaryAsync(Guid storyId, CancellationToken cancellationToken = default);
    Task<Result> DeleteRatingAsync(Guid storyId, Guid userId, CancellationToken cancellationToken = default);
}
