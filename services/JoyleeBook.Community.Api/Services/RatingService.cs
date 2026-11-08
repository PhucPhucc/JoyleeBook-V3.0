using JoyleeBook.Community.Api.Common;
using JoyleeBook.Community.Api.DTOs.Requests;
using JoyleeBook.Community.Api.DTOs.Responses;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Repositories.Interfaces;
using JoyleeBook.Community.Api.Services.Interfaces;

using JoyleeBook.Community.Api.Services.Notifications;
using JoyleeBook.Community.Api.Services.Notifications.Interfaces;

namespace JoyleeBook.Community.Api.Services;

// Service: chứa nghiệp vụ đánh giá (validate, quyết định tạo mới hay cập nhật)
public class RatingService : IRatingService
{
    private readonly IRatingRepository _ratingRepository;
    private readonly IReportTargetClient _targetClient;
    private readonly ICommunityNotificationQueue _notificationQueue;

    public RatingService(
        IRatingRepository ratingRepository,
        IReportTargetClient targetClient,
        ICommunityNotificationQueue notificationQueue)
    {
        _ratingRepository = ratingRepository;
        _targetClient = targetClient;
        _notificationQueue = notificationQueue;
    }
    private const int MaxBriefSeriesIds = 100;

    // US-35: đánh giá truyện
    public async Task<Result<RatingResponse>> RateSeriesAsync(
        RateSeriesRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (request.SeriesId == Guid.Empty)
        {
            return Result<RatingResponse>.Failure(
                Error.Validation("Rating.InvalidSeriesId", "Mã bộ truyện không hợp lệ."));
        }

        // Chặn điểm ngoài 1-5 (phòng trường hợp bỏ qua validate ở DTO)
        if (request.Score < 1 || request.Score > 5)
        {
            return Result<RatingResponse>.Failure(
                Error.Validation("Rating.InvalidScore", "Điểm đánh giá phải nằm trong khoảng từ 1 đến 5 sao."));
        }

        var existingRating = await _ratingRepository.GetByUserAndSeriesAsync(
            request.SeriesId, userId, cancellationToken);

        var now = DateTime.UtcNow;

        // Đã từng đánh giá => cập nhật điểm (US-36), không tạo bản ghi trùng
        if (existingRating != null)
        {
            existingRating.Score = request.Score;
            existingRating.UpdatedAt = now;
            _ratingRepository.Update(existingRating);
            await _ratingRepository.SaveChangesAsync(cancellationToken);

            return Result<RatingResponse>.Success(MapToResponse(existingRating));
        }

        // Chưa có => tạo mới
        var rating = new Rating
        {
            Id = Guid.NewGuid(),
            SeriesId = request.SeriesId,
            UserId = userId,
            Score = request.Score,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _ratingRepository.AddAsync(rating, cancellationToken);
        await _ratingRepository.SaveChangesAsync(cancellationToken);

        NotifyAuthor(request.SeriesId, userId, request.Score);

        return Result<RatingResponse>.Success(MapToResponse(rating));
    }

    private void NotifyAuthor(Guid seriesId, Guid voterUserId, int score)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                var target = await _targetClient.GetAsync(ReportTargetType.Series, seriesId, CancellationToken.None);
                if (target.IsSuccess && target.Value.AuthorId != Guid.Empty && target.Value.AuthorId != voterUserId)
                {
                    _notificationQueue.TryEnqueue(new CommunityNotificationPayload(
                        target.Value.AuthorId,
                        0, // System
                        "⭐ Tác phẩm của bạn có đánh giá mới!",
                        $"Độc giả vừa đánh giá {score} sao cho tác phẩm \"{target.Value.Title}\" của bạn.",
                        $"/series/{seriesId}"));
                }
            }
            catch
            {
                // Best effort
            }
        });
    }

    // US-36: cập nhật điểm; chưa từng đánh giá => 404
    public async Task<Result<RatingResponse>> UpdateRatingAsync(
        Guid seriesId,
        UpdateRatingRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (seriesId == Guid.Empty)
        {
            return Result<RatingResponse>.Failure(
                Error.Validation("Rating.InvalidSeriesId", "Mã bộ truyện không hợp lệ."));
        }

        if (request.Score < 1 || request.Score > 5)
        {
            return Result<RatingResponse>.Failure(
                Error.Validation("Rating.InvalidScore", "Điểm đánh giá phải nằm trong khoảng từ 1 đến 5 sao."));
        }

        var rating = await _ratingRepository.GetByUserAndSeriesAsync(seriesId, userId, cancellationToken);
        if (rating == null)
        {
            return Result<RatingResponse>.Failure(
                Error.NotFound("Rating.NotFound", "Bạn chưa từng đánh giá bộ truyện này."));
        }

        rating.Score = request.Score;
        rating.UpdatedAt = DateTime.UtcNow;

        _ratingRepository.Update(rating);
        await _ratingRepository.SaveChangesAsync(cancellationToken);

        return Result<RatingResponse>.Success(MapToResponse(rating));
    }

    // Lấy đánh giá của chính user hiện tại
    public async Task<Result<RatingResponse>> GetUserRatingAsync(
        Guid seriesId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var rating = await _ratingRepository.GetByUserAndSeriesAsync(seriesId, userId, cancellationToken);
        if (rating == null)
        {
            return Result<RatingResponse>.Failure(
                Error.NotFound("Rating.NotFound", "Không tìm thấy đánh giá của bạn cho bộ truyện này."));
        }

        return Result<RatingResponse>.Success(MapToResponse(rating));
    }

    // Thống kê công khai: trung bình, tổng lượt, phân bố sao
    public async Task<Result<SeriesRatingSummaryResponse>> GetSeriesRatingSummaryAsync(
        Guid seriesId,
        CancellationToken cancellationToken = default)
    {
        if (seriesId == Guid.Empty)
        {
            return Result<SeriesRatingSummaryResponse>.Failure(
                Error.Validation("Rating.InvalidSeriesId", "Mã bộ truyện không hợp lệ."));
        }

        var summary = await _ratingRepository.GetSummaryBySeriesAsync(seriesId, cancellationToken);
        return Result<SeriesRatingSummaryResponse>.Success(summary);
    }

    // Thống kê công khai cho nhiều truyện (tối đa 100); truyện chưa có đánh giá trả 0
    public async Task<Result<IReadOnlyList<SeriesRatingBriefResponse>>> GetSeriesRatingBriefsAsync(
        IReadOnlyCollection<Guid> seriesIds,
        CancellationToken cancellationToken = default)
    {
        var ids = seriesIds.Where(id => id != Guid.Empty).Distinct().ToList();
        if (ids.Count is 0 or > MaxBriefSeriesIds)
        {
            return Result<IReadOnlyList<SeriesRatingBriefResponse>>.Failure(
                Error.Validation("Rating.InvalidSeriesIds", $"Cần từ 1 đến {MaxBriefSeriesIds} mã bộ truyện."));
        }

        var briefs = (await _ratingRepository.GetBriefsBySeriesAsync(ids, cancellationToken))
            .ToDictionary(brief => brief.SeriesId);
        IReadOnlyList<SeriesRatingBriefResponse> responses = ids
            .Select(id => briefs.GetValueOrDefault(id) ?? new SeriesRatingBriefResponse(id, 0.0, 0))
            .ToList();

        return Result<IReadOnlyList<SeriesRatingBriefResponse>>.Success(responses);
    }

    // Xóa đánh giá của chính mình
    public async Task<Result> DeleteRatingAsync(
        Guid seriesId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var rating = await _ratingRepository.GetByUserAndSeriesAsync(seriesId, userId, cancellationToken);
        if (rating == null)
        {
            return Result.Failure(
                Error.NotFound("Rating.NotFound", "Không tìm thấy đánh giá để xóa."));
        }

        _ratingRepository.Delete(rating);
        await _ratingRepository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    // Entity => DTO (không trả entity ra ngoài API)
    private static RatingResponse MapToResponse(Rating r) =>
        new(r.Id, r.SeriesId, r.UserId, r.Score, r.CreatedAt, r.UpdatedAt);
}
