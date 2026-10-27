namespace JoyleeBook.Web.Shared.Models.Chapter;

public enum ModerationRiskLevel
{
    Safe,
    Warning,
    High
}

public enum ContentLengthStatus
{
    TooShort,
    Normal,
    VeryLong
}

public enum SensitiveCategory
{
    Profanity,    // Ngôn từ thô tục, chửi thề
    Adult,        // Nội dung khiêu dâm, 18+ thô thiển
    Violence,     // Bạo lực, thù ghét
    ScamOrAds     // Lừa đảo, quảng cáo, cờ bạc
}

public sealed record SensitiveWordMatch(
    string Word,
    SensitiveCategory Category,
    int Count,
    IReadOnlyList<int> Positions
);

public sealed record ChapterAnalysisResult(
    int WordCount,
    int CharacterCount,
    int EstimatedReadingMinutes,
    ContentLengthStatus LengthStatus,
    ModerationRiskLevel RiskLevel,
    IReadOnlyList<SensitiveWordMatch> SensitiveMatches,
    IReadOnlyList<string> ExternalLinks,
    string FormattedContentHtml,
    string HighlightedContentHtml
)
{
    public int TotalSensitiveCount => SensitiveMatches.Sum(m => m.Count);
    public bool HasIssues => TotalSensitiveCount > 0 || ExternalLinks.Count > 0 || LengthStatus == ContentLengthStatus.TooShort;
}
