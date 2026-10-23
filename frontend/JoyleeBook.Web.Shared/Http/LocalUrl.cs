namespace JoyleeBook.Web.Shared.Http;

public static class LocalUrl
{
    // Cùng điều kiện với LocalRedirect: chặn "//", "/\" và ký tự điều khiển để không ném lỗi 500.
    public static bool IsLocal(string? url) =>
        url is { Length: > 0 }
        && url[0] == '/'
        && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'))
        && !url.Any(char.IsControl);

    public static string OrDefault(string? url, string fallback) => IsLocal(url) ? url! : fallback;
}
