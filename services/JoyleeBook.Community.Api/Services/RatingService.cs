using JoyleeBook.Community.Api.Common;
using JoyleeBook.Community.Api.DTOs.Requests;
using JoyleeBook.Community.Api.DTOs.Responses;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Repositories.Interfaces;
using JoyleeBook.Community.Api.Services.Interfaces;

namespace JoyleeBook.Community.Api.Services;

public class RatingService(IRatingRepository ratingRepository) : IRatingService
{
    public async Task<Result<RatingResponse>> RateStoryAsync(
        RateStoryRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (request.StoryId == Guid.Empty)
        {
            return Result<RatingResponse>.Failure(
                Error.Validation("Rating.InvalidStoryId", "Mã bộ truyện không hợp lệ."));
        }

        if (request.Score < 1 || request.Score > 5)
        {
            return Result<RatingResponse>.Failure(
                Error.Validation("Rating.InvalidScore", "Điểm đánh giá phải nằm trong khoảng từ 1 đến 5 sao."));
        }

        var existingRating = await ratingRepository.GetByUserAndStoryAsync(
            request.StoryId, userId, cancellationToken);

        var now = DateTime.UtcNow;

        if (existingRating != null)
        {
            existingRating.Score = request.Score;
            existingRating.UpdatedAt = now;
            ratingRepository.Update(existingRating);
            await ratingRepository.SaveChangesAsync(cancellationToken);

            return Result<RatingResponse>.Success(MapToResponse(existingRating));
        }

        var rating = new Rating
        {
            Id = Guid.NewGuid(),
            StoryId = request.StoryId,
            UserId = userId,
            Score = request.Score,
            CreatedAt = now,
            UpdatedAt = now
        };

        await ratingRepository.AddAsync(rating, cancellationToken);
        await ratingRepository.SaveChangesAsync(cancellationToken);

        return Result<RatingResponse>.Success(MapToResponse(rating));
    }

    public async Task<Result<RatingResponse>> UpdateRatingAsync(
        Guid storyId,
        UpdateRatingRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (storyId == Guid.Empty)
        {
            return Result<RatingResponse>.Failure(
                Error.Validation("Rating.InvalidStoryId", "Mã bộ truyện không hợp lệ."));
        }

        if (request.Score < 1 || request.Score > 5)
        {
            return Result<RatingResponse>.Failure(
                Error.Validation("Rating.InvalidScore", "Điểm đánh giá phải nằm trong khoảng từ 1 đến 5 sao."));
        }

        var rating = await ratingRepository.GetByUserAndStoryAsync(storyId, userId, cancellationToken);
        if (rating == null)
        {
            return Result<RatingResponse>.Failure(
                Error.NotFound("Rating.NotFound", "Bạn chưa từng đánh giá bộ truyện này."));
        }

        rating.Score = request.Score;
        rating.UpdatedAt = DateTime.UtcNow;

        ratingRepository.Update(rating);
        await ratingRepository.SaveChangesAsync(cancellationToken);

        return Result<RatingResponse>.Success(MapToResponse(rating));
    }

    public async Task<Result<RatingResponse>> GetUserRatingAsync(
        Guid storyId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var rating = await ratingRepository.GetByUserAndStoryAsync(storyId, userId, cancellationToken);
        if (rating == null)
        {
            return Result<RatingResponse>.Failure(
                Error.NotFound("Rating.NotFound", "Không tìm thấy đánh giá của bạn cho bộ truyện này."));
        }

        return Result<RatingResponse>.Success(MapToResponse(rating));
    }

    public async Task<Result<StoryRatingSummaryResponse>> GetStoryRatingSummaryAsync(
        Guid storyId,
        CancellationToken cancellationToken = default)
    {
        if (storyId == Guid.Empty)
        {
            return Result<StoryRatingSummaryResponse>.Failure(
                Error.Validation("Rating.InvalidStoryId", "Mã bộ truyện không hợp lệ."));
        }

        var summary = await ratingRepository.GetSummaryByStoryAsync(storyId, cancellationToken);
        return Result<StoryRatingSummaryResponse>.Success(summary);
    }

    public async Task<Result> DeleteRatingAsync(
        Guid storyId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var rating = await ratingRepository.GetByUserAndStoryAsync(storyId, userId, cancellationToken);
        if (rating == null)
        {
            return Result.Failure(
                Error.NotFound("Rating.NotFound", "Không tìm thấy đánh giá để xóa."));
        }

        ratingRepository.Delete(rating);
        await ratingRepository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private static RatingResponse MapToResponse(Rating r) =>
        new(r.Id, r.StoryId, r.UserId, r.Score, r.CreatedAt, r.UpdatedAt);
}
