namespace JoyleeBook.Community.Api.DTOs.Responses;

// Thống kê rút gọn dùng khi tra cứu nhiều truyện một lần (Series API gọi cho Author Studio).
public sealed record SeriesRatingBriefResponse(
    Guid SeriesId,
    double AverageRating,
    int TotalRatings);
