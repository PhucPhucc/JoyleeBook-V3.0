namespace JoyleeBook.Export.Api.Models;

// Mô hình trung gian độc lập định dạng: HTML đã sanitize của chương được chuyển thành các block này,
// rồi mỗi builder (PDF/EPUB) tự render; builder không bao giờ chèn HTML gốc vào file xuất.

public enum TextAlign
{
    Start,
    Center,
    End
}

[Flags]
public enum InlineStyle
{
    None = 0,
    Bold = 1,
    Italic = 2,
    Underline = 4,
    Strike = 8,
    Subscript = 16,
    Superscript = 32
}

public sealed record InlineRun(string Text, InlineStyle Style)
{
    public static readonly InlineRun LineBreak = new("\n", InlineStyle.None);
    public bool IsLineBreak => ReferenceEquals(this, LineBreak) || Text == "\n";
}

public abstract record ContentBlock;

public sealed record ParagraphBlock(IReadOnlyList<InlineRun> Runs, TextAlign Align = TextAlign.Start) : ContentBlock;

// Level 1..3 tương ứng h1..h3 trong nội dung chương (tiêu đề chương do builder tự thêm).
public sealed record HeadingBlock(int Level, IReadOnlyList<InlineRun> Runs, TextAlign Align = TextAlign.Start) : ContentBlock;

public sealed record ListBlock(bool Ordered, IReadOnlyList<IReadOnlyList<InlineRun>> Items) : ContentBlock;

public sealed record QuoteBlock(IReadOnlyList<ParagraphBlock> Paragraphs) : ContentBlock;

public sealed record RuleBlock : ContentBlock;
