using System.Net;
using System.Text.RegularExpressions;

namespace JoyleeBook.Web.Shared.Models.Chapter;

public static class ChapterContentHelper
{
    private static readonly Regex TagRegex = new("<[^>]+>", RegexOptions.Compiled);

    public static bool LooksLikeHtml(string? content) =>
        !string.IsNullOrWhiteSpace(content) &&
        (content.Contains("<p>") || content.Contains("<p ") ||
         content.Contains("<div>") || content.Contains("<div ") ||
         content.Contains("<h1") || content.Contains("<h2") ||
         content.Contains("<h3") || content.Contains("<br") ||
         content.Contains("<span"));

    public static string ToPlainText(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return string.Empty;
        }

        return LooksLikeHtml(content)
            ? WebUtility.HtmlDecode(TagRegex.Replace(content, " "))
            : content;
    }

    public static string ToDisplayHtml(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return string.Empty;
        }

        return LooksLikeHtml(content)
            ? content
            : WebUtility.HtmlEncode(content).Replace("\r\n", "<br/>").Replace("\n", "<br/>");
    }
}
