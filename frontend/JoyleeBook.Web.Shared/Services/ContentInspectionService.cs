using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using JoyleeBook.Web.Shared.Localization;
using JoyleeBook.Web.Shared.Models.Chapter;

namespace JoyleeBook.Web.Shared.Services;

public sealed partial class ContentInspectionService : IContentInspectionService
{
    private readonly IAppLocalizer _localizer;

    public ContentInspectionService(IAppLocalizer localizer)
    {
        _localizer = localizer;
    }

    private static readonly Regex HtmlTagSplitRegex = new("(<[^>]+>)", RegexOptions.Compiled);

    private static readonly Regex UrlRegex = new(
        @"(https?:\/\/[^\s]+|www\.[^\s]+|[a-zA-Z0-9.\-]+\.(?:com|net|org|vn|xyz|top|bet|vip|club|link|cc)[^\s]*)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Danh sách từ khóa phân loại
    private static readonly (string Pattern, SensitiveCategory Category)[] SensitiveRules =
    [
        // 1. Thô tục / Chửi thề
        (@"\b(đ[ụiị]|đ[eẹ] m[eẹ]|đ[eẹ] m[aá]|vcl|đ[iị]t|l[ồò]n|bu[ồò]i|c[ặa]c|dcm|đcm|đm|vkl|đ[eẹ]o|ch[oó] đ[eẻ]|m[eẹ] ki[eế]p|bitch|fuck|shit|asshole)\b", SensitiveCategory.Profanity),

        // 2. Nội dung 18+ / Khiêu dâm
        (@"\b(d[aâ]m [oô]|lo[aạ]n lu[aâ]n|th[uủ] d[aâ]m|hi[eế]p d[aâ]m|[aấ]u d[aâ]m|l[aà]m t[iì]nh|khi[eê]u d[aâ]m|quan h[eệ] t[iì]nh d[uụ]c|porn|hentai|nsfw|b[aắ]n tinh|d[uụ]c v[oọ]ng t[iì]nh d[uụ]c)\b", SensitiveCategory.Adult),

        // 3. Bạo lực / Kích động thù hận
        (@"\b(gi[eế]t ng[uư][oờ]i|t[uự] t[uử]|kh[uủ]ng b[oố]|ch[eé]m gi[eế]t|th[aả]m s[aá]t|ch[eế]t ti[eệ]t)\b", SensitiveCategory.Violence),

        // 4. Quảng cáo / Lừa đảo / Cờ bạc
        (@"\b(c[aá] c[uư][oợ]c|t[aà]i x[iỉ]u|l[oô] đ[eề]|kubet|bet88|n[aạ]p th[eẻ] c[aà]o|hack acc|cho vay ti[eề]n|li[eê]n h[eệ] zalo|telegram link)\b", SensitiveCategory.ScamOrAds)
    ];

    public ChapterAnalysisResult Analyze(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return new ChapterAnalysisResult(
                WordCount: 0,
                CharacterCount: 0,
                EstimatedReadingMinutes: 0,
                LengthStatus: ContentLengthStatus.TooShort,
                RiskLevel: ModerationRiskLevel.Warning,
                SensitiveMatches: Array.Empty<SensitiveWordMatch>(),
                ExternalLinks: Array.Empty<string>(),
                FormattedContentHtml: string.Empty,
                HighlightedContentHtml: string.Empty
            );
        }

        var raw = content.Trim();
        var isHtml = ChapterContentHelper.LooksLikeHtml(raw);
        var text = ChapterContentHelper.ToPlainText(raw).Trim();
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var wordCount = words.Length;
        var charCount = text.Length;
        var readingMinutes = Math.Max(1, (int)Math.Ceiling(wordCount / 250.0));

        var lengthStatus = wordCount switch
        {
            < 100 => ContentLengthStatus.TooShort,
            > 20000 => ContentLengthStatus.VeryLong,
            _ => ContentLengthStatus.Normal
        };

        // Tìm liên kết ngoài
        var externalLinks = UrlRegex.Matches(text)
            .Select(m => m.Value)
            .Distinct()
            .ToList();

        // Tìm các từ nhạy cảm
        var matchesDict = new Dictionary<string, (SensitiveCategory Category, List<int> Positions)>(StringComparer.OrdinalIgnoreCase);

        // Lưu thông tin vị trí xuất hiện trong văn bản gốc
        var allFoundRanges = new List<(int Start, int Length, SensitiveCategory Category, string Word)>();

        foreach (var (pattern, category) in SensitiveRules)
        {
            var regex = new Regex(pattern, RegexOptions.IgnoreCase);
            var regexMatches = regex.Matches(text);

            foreach (Match match in regexMatches)
            {
                allFoundRanges.Add((match.Index, match.Length, category, match.Value));

                if (!matchesDict.TryGetValue(match.Value, out var entry))
                {
                    entry = (category, new List<int>());
                    matchesDict[match.Value] = entry;
                }
                entry.Positions.Add(match.Index);
            }
        }

        var sensitiveMatches = matchesDict
            .Select(kv => new SensitiveWordMatch(
                Word: kv.Key,
                Category: kv.Value.Category,
                Count: kv.Value.Positions.Count,
                Positions: kv.Value.Positions
            ))
            .OrderByDescending(m => m.Count)
            .ToList();

        // Đánh giá RiskLevel
        var totalSensitiveCount = sensitiveMatches.Sum(m => m.Count);
        var hasSevereCategory = sensitiveMatches.Any(m => m.Category is SensitiveCategory.Adult or SensitiveCategory.Violence);

        var riskLevel = ModerationRiskLevel.Safe;
        if (totalSensitiveCount >= 5 || hasSevereCategory || externalLinks.Count >= 2)
        {
            riskLevel = ModerationRiskLevel.High;
        }
        else if (totalSensitiveCount > 0 || externalLinks.Count > 0 || lengthStatus == ContentLengthStatus.TooShort)
        {
            riskLevel = ModerationRiskLevel.Warning;
        }

        // Tạo Formatted HTML (không highlight)
        var formattedHtml = ChapterContentHelper.ToDisplayHtml(raw);

        // Tạo Highlighted HTML (có nhúng thẻ mark và id để scroll)
        var highlightedHtml = isHtml
            ? BuildHighlightedHtmlForHtml(raw)
            : BuildHighlightedHtml(text, allFoundRanges);

        return new ChapterAnalysisResult(
            WordCount: wordCount,
            CharacterCount: charCount,
            EstimatedReadingMinutes: readingMinutes,
            LengthStatus: lengthStatus,
            RiskLevel: riskLevel,
            SensitiveMatches: sensitiveMatches,
            ExternalLinks: externalLinks,
            FormattedContentHtml: formattedHtml,
            HighlightedContentHtml: highlightedHtml
        );
    }

    private string BuildHighlightedHtml(string text, List<(int Start, int Length, SensitiveCategory Category, string Word)> ranges)
    {
        if (ranges.Count == 0)
        {
            return WebUtility.HtmlEncode(text)
                .Replace("\r\n", "<br/>")
                .Replace("\n", "<br/>");
        }

        // Sắp xếp các đoạn match theo thứ tự xuất hiện, loại trừ đè nhau (overlap)
        var sortedRanges = ranges
            .OrderBy(r => r.Start)
            .ThenByDescending(r => r.Length)
            .ToList();

        var nonOverlapping = new List<(int Start, int Length, SensitiveCategory Category, string Word)>();
        var lastEnd = 0;

        foreach (var r in sortedRanges)
        {
            if (r.Start >= lastEnd)
            {
                nonOverlapping.Add(r);
                lastEnd = r.Start + r.Length;
            }
        }

        var sb = new StringBuilder();
        var currentIndex = 0;
        var issueIndex = 1;

        foreach (var range in nonOverlapping)
        {
            // Đoạn chữ trước từ match
            if (range.Start > currentIndex)
            {
                var before = text.Substring(currentIndex, range.Start - currentIndex);
                sb.Append(WebUtility.HtmlEncode(before));
            }

            // Đoạn chữ từ match
            var matchedText = text.Substring(range.Start, range.Length);
            var categoryClass = range.Category.ToString().ToLowerInvariant();
            var categoryLabel = CategoryLabel(range.Category);

            sb.Append($"<mark class=\"jl-issue-mark jl-issue--{categoryClass}\" id=\"mod-issue-{issueIndex}\" data-issue-index=\"{issueIndex}\" title=\"{categoryLabel}\">");
            sb.Append(WebUtility.HtmlEncode(matchedText));
            sb.Append("</mark>");

            issueIndex++;
            currentIndex = range.Start + range.Length;
        }

        // Đoạn chữ còn lại sau match cuối
        if (currentIndex < text.Length)
        {
            var remaining = text.Substring(currentIndex);
            sb.Append(WebUtility.HtmlEncode(remaining));
        }

        return sb.ToString()
            .Replace("\r\n", "<br/>")
            .Replace("\n", "<br/>");
    }

    private string BuildHighlightedHtmlForHtml(string html)
    {
        var parts = HtmlTagSplitRegex.Split(html);
        var sb = new StringBuilder();
        var issueIndex = 1;

        foreach (var part in parts)
        {
            if (string.IsNullOrEmpty(part))
            {
                continue;
            }

            if (part.StartsWith('<') && part.EndsWith('>'))
            {
                sb.Append(part);
                continue;
            }

            sb.Append(HighlightHtmlTextNode(part, ref issueIndex));
        }

        return sb.ToString();
    }

    private string HighlightHtmlTextNode(string text, ref int issueIndex)
    {
        var ranges = new List<(int Start, int Length, SensitiveCategory Category, string Word)>();

        foreach (var (pattern, category) in SensitiveRules)
        {
            foreach (Match match in Regex.Matches(text, pattern, RegexOptions.IgnoreCase))
            {
                ranges.Add((match.Index, match.Length, category, match.Value));
            }
        }

        if (ranges.Count == 0)
        {
            return text;
        }

        var sortedRanges = ranges
            .OrderBy(r => r.Start)
            .ThenByDescending(r => r.Length)
            .ToList();

        var nonOverlapping = new List<(int Start, int Length, SensitiveCategory Category, string Word)>();
        var lastEnd = 0;

        foreach (var range in sortedRanges)
        {
            if (range.Start >= lastEnd)
            {
                nonOverlapping.Add(range);
                lastEnd = range.Start + range.Length;
            }
        }

        var sb = new StringBuilder();
        var currentIndex = 0;

        foreach (var range in nonOverlapping)
        {
            if (range.Start > currentIndex)
            {
                sb.Append(text.Substring(currentIndex, range.Start - currentIndex));
            }

            var matchedText = text.Substring(range.Start, range.Length);
            var categoryClass = range.Category.ToString().ToLowerInvariant();
            var categoryLabel = WebUtility.HtmlEncode(CategoryLabel(range.Category));

            sb.Append($"<mark class=\"jl-issue-mark jl-issue--{categoryClass}\" id=\"mod-issue-{issueIndex}\" data-issue-index=\"{issueIndex}\" title=\"{categoryLabel}\">");
            sb.Append(matchedText);
            sb.Append("</mark>");

            issueIndex++;
            currentIndex = range.Start + range.Length;
        }

        if (currentIndex < text.Length)
        {
            sb.Append(text.Substring(currentIndex));
        }

        return sb.ToString();
    }

    private string CategoryLabel(SensitiveCategory category) => category switch
    {
        SensitiveCategory.Profanity => _localizer["Admin.Moderation.Category.Profanity"],
        SensitiveCategory.Adult => _localizer["Admin.Moderation.Category.Adult"],
        SensitiveCategory.Violence => _localizer["Admin.Moderation.Category.Violence"],
        SensitiveCategory.ScamOrAds => _localizer["Admin.Moderation.Category.ScamOrAds"],
        _ => _localizer["Admin.Moderation.Category.Sensitive"]
    };
}
