using System.Globalization;
using System.Text;

namespace JoyleeBook.Web.Shared.Models.Series;

public static class SeriesListing
{
    public const int PageSize = 12;

    public static List<SeriesResponse> Filter(
        IEnumerable<SeriesResponse> items,
        string? query,
        int? status,
        IReadOnlyCollection<Guid>? genreIds = null,
        bool matchAllGenres = false)
    {
        var term = Fold(query?.Trim() ?? string.Empty);
        var hasGenres = genreIds != null && genreIds.Count > 0;

        return items.Where(item =>
            (!status.HasValue || item.Status == status.Value)
            && (!hasGenres || (item.Genres != null && (matchAllGenres
                ? genreIds!.All(gid => item.Genres.Any(g => g.Id == gid))
                : genreIds!.Any(gid => item.Genres.Any(g => g.Id == gid)))))
            && (term.Length == 0
                || Fold(item.Title ?? string.Empty).Contains(term, StringComparison.Ordinal)
                || (item.Genres != null && item.Genres.Any(g => Fold(g.Name ?? string.Empty).Contains(term, StringComparison.Ordinal)))))
            .ToList();
    }

    public static List<SeriesResponse> Filter(
        IEnumerable<SeriesResponse> items,
        string? query,
        int? status,
        Guid? genreId)
    {
        return Filter(items, query, status, genreId.HasValue ? [genreId.Value] : null);
    }

    private static string Fold(string value) => new string(value.Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
        .Select(c => c is 'đ' or 'Đ' ? 'd' : char.ToLowerInvariant(c)).ToArray());
}
