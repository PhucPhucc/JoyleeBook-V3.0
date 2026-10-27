using System.Globalization;
using System.Text;

namespace JoyleeBook.Web.Shared.Models.Series;

public static class SeriesListing
{
    public const int PageSize = 12;

    public static List<SeriesResponse> Filter(IEnumerable<SeriesResponse> items, string? query, int? status, Guid? genreId = null)
    {
        var term = Fold(query?.Trim() ?? string.Empty);
        return items.Where(item => (!status.HasValue || item.Status == status.Value)
                && (!genreId.HasValue || (item.Genres != null && item.Genres.Any(g => g.Id == genreId.Value)))
                && (term.Length == 0
                    || Fold(item.Title ?? string.Empty).Contains(term, StringComparison.Ordinal)
                    || (item.Genres != null && item.Genres.Any(g => Fold(g.Name ?? string.Empty).Contains(term, StringComparison.Ordinal)))))
            .ToList();
    }

    private static string Fold(string value) => new string(value.Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
        .Select(c => c is 'đ' or 'Đ' ? 'd' : char.ToLowerInvariant(c)).ToArray());
}
