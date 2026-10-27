using AngleSharp.Html.Parser;
using Ganss.Xss;
using JoyleeBook.Chapters.Api.Services.Interfaces;

namespace JoyleeBook.Chapters.Api.Services;

public sealed class ChapterHtmlSanitizer : IChapterHtmlSanitizer
{
    private readonly HtmlSanitizer _sanitizer;
    private static readonly HtmlParser _htmlParser = new();

    public ChapterHtmlSanitizer()
    {
        _sanitizer = new HtmlSanitizer();

        // 1. Strict whitelist of safe HTML tags
        _sanitizer.AllowedTags.Clear();
        var allowedTags = new[]
        {
            "p", "br", "hr",
            "h1", "h2", "h3",
            "b", "strong", "i", "em", "u", "s", "strike", "del",
            "blockquote",
            "ol", "ul", "li",
            "span", "div", "sub", "sup"
        };
        foreach (var tag in allowedTags)
        {
            _sanitizer.AllowedTags.Add(tag);
        }

        // 2. Strict whitelist of safe attributes
        _sanitizer.AllowedAttributes.Clear();
        _sanitizer.AllowedAttributes.Add("class");
        _sanitizer.AllowedAttributes.Add("style");

        // 3. Strict whitelist of safe CSS properties for formatting
        _sanitizer.AllowedCssProperties.Clear();
        _sanitizer.AllowedCssProperties.Add("color");
        _sanitizer.AllowedCssProperties.Add("background-color");
        _sanitizer.AllowedCssProperties.Add("text-align");
        _sanitizer.AllowedCssProperties.Add("font-size");
        _sanitizer.AllowedCssProperties.Add("font-family");

        // 4. Disallow any dangerous URL schemes
        _sanitizer.AllowedSchemes.Clear();
        _sanitizer.AllowedSchemes.Add("http");
        _sanitizer.AllowedSchemes.Add("https");
    }

    public string Sanitize(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return string.Empty;
        }

        return _sanitizer.Sanitize(html).Trim();
    }

    public string StripHtmlToPlainText(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return string.Empty;
        }

        try
        {
            var document = _htmlParser.ParseDocument(html);
            return document.Body?.TextContent?.Trim() ?? string.Empty;
        }
        catch
        {
            // Fallback: strip tags using basic character removal
            return System.Text.RegularExpressions.Regex.Replace(html, "<.*?>", string.Empty).Trim();
        }
    }

    public int GetPlainTextCharacterCount(string? html)
    {
        var text = StripHtmlToPlainText(html);
        return text.Length;
    }

    public int GetWordCount(string? html)
    {
        var text = StripHtmlToPlainText(html);
        if (string.IsNullOrWhiteSpace(text))
        {
            return 0;
        }

        return text.Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length;
    }
}
