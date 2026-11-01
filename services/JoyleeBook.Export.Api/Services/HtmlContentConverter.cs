using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using JoyleeBook.Export.Api.Models;
using JoyleeBook.Export.Api.Services.Interfaces;

namespace JoyleeBook.Export.Api.Services;

// Chuyển nội dung chương (HTML đã sanitize bởi Chapters: p, br, hr, h1-h3, b/strong, i/em, u, s/strike/del,
// blockquote, ol/ul/li, span, div, sub, sup) hoặc plain text (dữ liệu seed, ngăn đoạn bằng dòng trống)
// thành ContentBlock. Mọi attribute bị bỏ, trừ căn lề đọc từ style/class.
public sealed partial class HtmlContentConverter : IHtmlContentConverter
{
    private static readonly HashSet<string> BlockTags =
        ["p", "div", "h1", "h2", "h3", "h4", "h5", "h6", "ul", "ol", "blockquote", "hr", "li", "pre"];

    public IReadOnlyList<ContentBlock> Convert(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return [];
        }

        var normalized = content.Normalize(NormalizationForm.FormC);
        var parser = new HtmlParser();
        using var document = parser.ParseDocument(normalized);
        var body = document.Body;

        if (body is null || body.ChildElementCount == 0)
        {
            return ConvertPlainText(normalized);
        }

        var blocks = new List<ContentBlock>();
        var pending = new List<InlineRun>();
        ProcessChildren(body, blocks, pending, InlineStyle.None);
        FlushParagraph(blocks, pending, TextAlign.Start);
        return blocks;
    }

    private static IReadOnlyList<ContentBlock> ConvertPlainText(string text)
    {
        var blocks = new List<ContentBlock>();
        foreach (var paragraph in BlankLineRegex().Split(text))
        {
            var runs = new List<InlineRun>();
            var lines = paragraph.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                var line = CollapseWhitespace(lines[i].TrimEnd('\r')).Trim();
                if (line.Length == 0)
                {
                    continue;
                }

                if (runs.Count > 0)
                {
                    runs.Add(InlineRun.LineBreak);
                }

                runs.Add(new InlineRun(line, InlineStyle.None));
            }

            if (runs.Count > 0)
            {
                blocks.Add(new ParagraphBlock(runs));
            }
        }

        return blocks;
    }

    private static void ProcessChildren(INode parent, List<ContentBlock> blocks, List<InlineRun> pending, InlineStyle style)
    {
        foreach (var node in parent.ChildNodes)
        {
            ProcessNode(node, blocks, pending, style);
        }
    }

    private static void ProcessNode(INode node, List<ContentBlock> blocks, List<InlineRun> pending, InlineStyle style)
    {
        if (node is IText text)
        {
            AppendText(pending, text.Data, style);
            return;
        }

        if (node is not IElement element)
        {
            return;
        }

        var tag = element.LocalName.ToLowerInvariant();
        switch (tag)
        {
            case "br":
                pending.Add(InlineRun.LineBreak);
                return;
            case "hr":
                FlushParagraph(blocks, pending, TextAlign.Start);
                blocks.Add(new RuleBlock());
                return;
            case "p":
            case "pre":
                FlushParagraph(blocks, pending, TextAlign.Start);
                var paragraphRuns = new List<InlineRun>();
                CollectInlines(element, paragraphRuns, style);
                AddParagraph(blocks, paragraphRuns, ReadAlign(element));
                return;
            case "div":
                FlushParagraph(blocks, pending, TextAlign.Start);
                if (element.Children.Any(child => BlockTags.Contains(child.LocalName.ToLowerInvariant())))
                {
                    var inner = new List<InlineRun>();
                    ProcessChildren(element, blocks, inner, style);
                    FlushParagraph(blocks, inner, ReadAlign(element));
                }
                else
                {
                    var divRuns = new List<InlineRun>();
                    CollectInlines(element, divRuns, style);
                    AddParagraph(blocks, divRuns, ReadAlign(element));
                }
                return;
            case "h1":
            case "h2":
            case "h3":
            case "h4":
            case "h5":
            case "h6":
                FlushParagraph(blocks, pending, TextAlign.Start);
                var headingRuns = new List<InlineRun>();
                CollectInlines(element, headingRuns, style);
                var trimmedHeading = TrimRuns(headingRuns);
                if (trimmedHeading.Count > 0)
                {
                    var level = Math.Clamp(tag[1] - '0', 1, 3);
                    blocks.Add(new HeadingBlock(level, trimmedHeading, ReadAlign(element)));
                }
                return;
            case "ul":
            case "ol":
                FlushParagraph(blocks, pending, TextAlign.Start);
                var items = new List<IReadOnlyList<InlineRun>>();
                CollectListItems(element, items, style, depth: 0);
                if (items.Count > 0)
                {
                    blocks.Add(new ListBlock(tag == "ol", items));
                }
                return;
            case "blockquote":
                FlushParagraph(blocks, pending, TextAlign.Start);
                var quoteBlocks = new List<ContentBlock>();
                var quotePending = new List<InlineRun>();
                ProcessChildren(element, quoteBlocks, quotePending, style);
                FlushParagraph(quoteBlocks, quotePending, TextAlign.Start);
                var paragraphs = quoteBlocks
                    .Select(block => block switch
                    {
                        ParagraphBlock paragraph => paragraph,
                        HeadingBlock heading => new ParagraphBlock(heading.Runs, heading.Align),
                        ListBlock list => new ParagraphBlock(JoinListItems(list)),
                        QuoteBlock quote => new ParagraphBlock(quote.Paragraphs.SelectMany(p => p.Runs).ToList()),
                        _ => null
                    })
                    .Where(paragraph => paragraph is not null)
                    .Select(paragraph => paragraph!)
                    .ToList();
                if (paragraphs.Count > 0)
                {
                    blocks.Add(new QuoteBlock(paragraphs));
                }
                return;
            case "li":
                // li nằm ngoài ul/ol (HTML lỗi): coi như đoạn văn.
                FlushParagraph(blocks, pending, TextAlign.Start);
                var liRuns = new List<InlineRun>();
                CollectInlines(element, liRuns, style);
                AddParagraph(blocks, liRuns, TextAlign.Start);
                return;
            default:
                CollectInlines(element, pending, style);
                return;
        }
    }

    // Gom text/inline của một element; block con lồng trong inline (HTML lỗi) được ép thành text + xuống dòng.
    private static void CollectInlines(IElement element, List<InlineRun> runs, InlineStyle inherited)
    {
        var style = inherited | StyleOf(element.LocalName.ToLowerInvariant());
        foreach (var child in element.ChildNodes)
        {
            switch (child)
            {
                case IText text:
                    AppendText(runs, text.Data, style);
                    break;
                case IElement childElement:
                    var childTag = childElement.LocalName.ToLowerInvariant();
                    if (childTag == "br")
                    {
                        runs.Add(InlineRun.LineBreak);
                    }
                    else if (BlockTags.Contains(childTag))
                    {
                        if (runs.Count > 0 && !runs[^1].IsLineBreak)
                        {
                            runs.Add(InlineRun.LineBreak);
                        }

                        CollectInlines(childElement, runs, style);
                        runs.Add(InlineRun.LineBreak);
                    }
                    else
                    {
                        CollectInlines(childElement, runs, style);
                    }

                    break;
            }
        }
    }

    private static void CollectListItems(IElement list, List<IReadOnlyList<InlineRun>> items, InlineStyle style, int depth)
    {
        foreach (var child in list.Children)
        {
            var tag = child.LocalName.ToLowerInvariant();
            if (tag != "li")
            {
                if (tag is "ul" or "ol")
                {
                    CollectListItems(child, items, style, depth + 1);
                }

                continue;
            }

            var runs = new List<InlineRun>();
            if (depth > 0)
            {
                runs.Add(new InlineRun(new string('–', depth) + " ", InlineStyle.None));
            }

            foreach (var node in child.ChildNodes)
            {
                switch (node)
                {
                    case IText text:
                        AppendText(runs, text.Data, style);
                        break;
                    case IElement nested when nested.LocalName.ToLowerInvariant() is "ul" or "ol":
                        // Danh sách lồng: thêm sau mục hiện tại, phẳng hóa theo độ sâu.
                        break;
                    case IElement inline:
                        if (inline.LocalName.ToLowerInvariant() == "br")
                        {
                            runs.Add(InlineRun.LineBreak);
                        }
                        else
                        {
                            CollectInlines(inline, runs, style);
                        }

                        break;
                }
            }

            var trimmed = TrimRuns(runs);
            if (trimmed.Count > 0)
            {
                items.Add(trimmed);
            }

            foreach (var nested in child.Children.Where(n => n.LocalName.ToLowerInvariant() is "ul" or "ol"))
            {
                CollectListItems(nested, items, style, depth + 1);
            }
        }
    }

    private static IReadOnlyList<InlineRun> JoinListItems(ListBlock list)
    {
        var runs = new List<InlineRun>();
        foreach (var item in list.Items)
        {
            if (runs.Count > 0)
            {
                runs.Add(InlineRun.LineBreak);
            }

            runs.AddRange(item);
        }

        return runs;
    }

    private static InlineStyle StyleOf(string tag) => tag switch
    {
        "b" or "strong" => InlineStyle.Bold,
        "i" or "em" => InlineStyle.Italic,
        "u" => InlineStyle.Underline,
        "s" or "strike" or "del" => InlineStyle.Strike,
        "sub" => InlineStyle.Subscript,
        "sup" => InlineStyle.Superscript,
        _ => InlineStyle.None
    };

    private static TextAlign ReadAlign(IElement element)
    {
        var classes = element.GetAttribute("class") ?? string.Empty;
        if (classes.Contains("ql-align-center", StringComparison.OrdinalIgnoreCase))
        {
            return TextAlign.Center;
        }

        if (classes.Contains("ql-align-right", StringComparison.OrdinalIgnoreCase))
        {
            return TextAlign.End;
        }

        var style = element.GetAttribute("style");
        if (string.IsNullOrEmpty(style))
        {
            return TextAlign.Start;
        }

        var match = TextAlignRegex().Match(style);
        if (!match.Success)
        {
            return TextAlign.Start;
        }

        return match.Groups[1].Value.ToLowerInvariant() switch
        {
            "center" => TextAlign.Center,
            "right" or "end" => TextAlign.End,
            _ => TextAlign.Start
        };
    }

    private static void AppendText(List<InlineRun> runs, string data, InlineStyle style)
    {
        if (data.Length == 0)
        {
            return;
        }

        var collapsed = CollapseWhitespace(data);
        if (collapsed.Length == 0)
        {
            return;
        }

        // Tránh hai khoảng trắng liền nhau khi text node bắt đầu bằng space mà run trước đã kết thúc bằng space.
        if (collapsed == " " && (runs.Count == 0 || runs[^1].IsLineBreak || runs[^1].Text.EndsWith(' ')))
        {
            return;
        }

        if (runs.Count > 0 && runs[^1].Style == style && !runs[^1].IsLineBreak)
        {
            var previous = runs[^1];
            var merged = previous.Text.EndsWith(' ') && collapsed.StartsWith(' ')
                ? previous.Text + collapsed[1..]
                : previous.Text + collapsed;
            runs[^1] = previous with { Text = merged };
            return;
        }

        runs.Add(new InlineRun(collapsed, style));
    }

    private static string CollapseWhitespace(string text)
    {
        var builder = new StringBuilder(text.Length);
        var previousSpace = false;
        foreach (var character in text)
        {
            if (char.IsWhiteSpace(character) || character == ' ')
            {
                if (!previousSpace)
                {
                    builder.Append(' ');
                    previousSpace = true;
                }
            }
            else
            {
                builder.Append(character);
                previousSpace = false;
            }
        }

        return builder.ToString();
    }

    private static void FlushParagraph(List<ContentBlock> blocks, List<InlineRun> pending, TextAlign align)
    {
        if (pending.Count == 0)
        {
            return;
        }

        AddParagraph(blocks, pending, align);
        pending.Clear();
    }

    private static void AddParagraph(List<ContentBlock> blocks, List<InlineRun> runs, TextAlign align)
    {
        var trimmed = TrimRuns(runs);
        if (trimmed.Count > 0)
        {
            blocks.Add(new ParagraphBlock(trimmed, align));
        }
    }

    // Bỏ khoảng trắng và xuống dòng ở đầu/cuối, gộp xuống dòng liên tiếp, bỏ run rỗng.
    private static IReadOnlyList<InlineRun> TrimRuns(List<InlineRun> runs)
    {
        var result = new List<InlineRun>(runs.Count);
        foreach (var run in runs)
        {
            if (run.IsLineBreak)
            {
                if (result.Count > 0 && !result[^1].IsLineBreak)
                {
                    result.Add(InlineRun.LineBreak);
                }

                continue;
            }

            var text = result.Count == 0 || result[^1].IsLineBreak ? run.Text.TrimStart() : run.Text;
            if (text.Length > 0)
            {
                result.Add(run with { Text = text });
            }
        }

        while (result.Count > 0 && result[^1].IsLineBreak)
        {
            result.RemoveAt(result.Count - 1);
        }

        if (result.Count > 0)
        {
            var last = result[^1];
            var trimmedEnd = last.Text.TrimEnd();
            if (trimmedEnd.Length == 0)
            {
                result.RemoveAt(result.Count - 1);
            }
            else
            {
                result[^1] = last with { Text = trimmedEnd };
            }
        }

        // Cũng cắt khoảng trắng ngay trước mỗi xuống dòng.
        for (var i = 0; i < result.Count - 1; i++)
        {
            if (result[i + 1].IsLineBreak && !result[i].IsLineBreak)
            {
                result[i] = result[i] with { Text = result[i].Text.TrimEnd() };
            }
        }

        return result.Where(run => run.IsLineBreak || run.Text.Length > 0).ToList();
    }

    [GeneratedRegex(@"\r?\n[ \t]*\r?\n+")]
    private static partial Regex BlankLineRegex();

    [GeneratedRegex(@"text-align\s*:\s*([a-z]+)", RegexOptions.IgnoreCase)]
    private static partial Regex TextAlignRegex();
}
