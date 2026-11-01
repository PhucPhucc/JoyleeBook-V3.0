using JoyleeBook.Web.Shared.Models.Genre;
using JoyleeBook.Web.Shared.Models.Series;

namespace JoyleeBook.Public.ViewModels;

// Series công khai kèm số liệu lấy theo lô (đánh giá, số chương); null khi nguồn tương ứng lỗi.
public sealed record SeriesOverview(SeriesResponse Series, double? AverageRating, int RatingCount, int? ChapterCount)
{
    // Số lượt đánh giá "ảo" kéo điểm về trung bình chung, để truyện 1 lượt 5★ không vượt truyện nhiều lượt.
    private const double RatingPrior = 5;

    public bool HasRating => RatingCount > 0 && AverageRating is > 0;

    // Thể loại có truyện, nhiều truyện nhất đứng trước; dùng cho Filter Chip.
    public static List<GenreResponse> Genres(IEnumerable<SeriesOverview> items) => items
        .SelectMany(item => item.Series.Genres.DistinctBy(genre => genre.Id))
        .GroupBy(genre => genre.Id)
        .OrderByDescending(group => group.Count())
        .ThenBy(group => group.First().Name, StringComparer.CurrentCulture)
        .Select(group => group.First())
        .ToList();

    // Xếp theo điểm Bayes; truyện chưa có đánh giá xếp sau theo thời gian cập nhật và không có hạng.
    public static IEnumerable<(SeriesOverview Item, int? Rank)> RankByRating(IEnumerable<SeriesOverview> items)
    {
        var list = items.ToList();
        var rated = list.Where(item => item.HasRating).ToList();
        var mean = rated.Count > 0 ? rated.Average(item => item.AverageRating!.Value) : 0;
        var ranked = rated
            .OrderByDescending(item => (item.RatingCount * item.AverageRating!.Value + RatingPrior * mean) / (item.RatingCount + RatingPrior))
            .ThenByDescending(item => item.RatingCount)
            .Select((item, index) => (item, (int?)index + 1));
        var unrated = list.Where(item => !item.HasRating)
            .OrderByDescending(item => item.Series.UpdatedAt)
            .Select(item => (item, (int?)null));
        return ranked.Concat(unrated);
    }
}
