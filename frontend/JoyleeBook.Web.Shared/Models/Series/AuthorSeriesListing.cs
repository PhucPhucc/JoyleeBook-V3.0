namespace JoyleeBook.Web.Shared.Models.Series;

public static class AuthorSeriesListing
{
    public const int PageSize = 6;

    public static List<SeriesResponse> Apply(
        IEnumerable<SeriesResponse> items,
        string? query,
        int filterIndex,
        string sort)
    {
        IEnumerable<SeriesResponse> result = SeriesListing.Filter(items, query, null);
        result = filterIndex switch
        {
            1 => result.Where(item => item.Status == 1),
            2 => result.Where(item => item.Status == 0),
            3 => result.Where(item => !item.IsPublish),
            _ => result
        };

        result = sort switch
        {
            "updated-asc" => result.OrderBy(item => item.UpdatedAt),
            "title" => result.OrderBy(item => item.Title, StringComparer.CurrentCultureIgnoreCase),
            _ => result.OrderByDescending(item => item.UpdatedAt)
        };

        return result.ToList();
    }
}
