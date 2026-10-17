namespace JoyleeBook.Chapters.Api.Services.Interfaces;

public interface IChapterHtmlSanitizer
{
    /// <summary>
    /// Sanitizes HTML content using Ganss.XSS.HtmlSanitizer with a strict whitelist of safe formatting tags and styles.
    /// </summary>
    string Sanitize(string? html);

    /// <summary>
    /// Extracts plain text from the HTML string by stripping tags.
    /// </summary>
    string StripHtmlToPlainText(string? html);

    /// <summary>
    /// Counts words in the HTML content.
    /// </summary>
    int GetWordCount(string? html);

    /// <summary>
    /// Gets the character count of plain text in the HTML content.
    /// </summary>
    int GetPlainTextCharacterCount(string? html);
}
