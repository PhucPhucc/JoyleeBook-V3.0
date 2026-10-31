using System.Globalization;
using JoyleeBook.Export.Api.Common;
using JoyleeBook.Export.Api.Models;
using JoyleeBook.Export.Api.Services.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace JoyleeBook.Export.Api.Services;

// Dựng PDF bằng QuestPDF: trang bìa, mục lục có số trang, mỗi chương một section với header/footer.
public sealed class PdfBookBuilder : IBookBuilder
{
    public const string FontFamily = "Noto Serif";
    private const string BrandName = "JoyleeBook";
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("vi-VN");

    public ExportFormat Format => ExportFormat.Pdf;

    public ExportedFile Build(BookSource source)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                ConfigurePage(page);
                page.Content().Element(content => ComposeCover(content, source));
            });

            container.Page(page =>
            {
                ConfigurePage(page);
                page.Header().PaddingBottom(8).Text(source.Series.Title)
                    .FontSize(9).FontColor(Colors.Grey.Darken1);
                page.Footer().AlignCenter().Text(text =>
                {
                    text.DefaultTextStyle(style => style.FontSize(9).FontColor(Colors.Grey.Darken1));
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
                page.Content().Column(column =>
                {
                    ComposeTableOfContents(column, source);
                    foreach (var chapter in source.Chapters)
                    {
                        column.Item().PageBreak();
                        column.Item().Section(SectionName(chapter)).Column(chapterColumn => ComposeChapter(chapterColumn, chapter));
                    }
                });
            });
        }).WithMetadata(new DocumentMetadata
        {
            Title = source.Series.Title,
            Author = BrandName,
            Creator = BrandName,
            Producer = BrandName,
            Subject = source.Series.Description,
            CreationDate = source.ExportedAtUtc,
            ModifiedDate = source.ExportedAtUtc
        });

        using var stream = new MemoryStream();
        document.GeneratePdf(stream);
        return new ExportedFile(stream.ToArray(), "application/pdf", $"{FileNameSlug.Create(source.Series.Title)}.pdf");
    }

    private static void ConfigurePage(PageDescriptor page)
    {
        page.Size(PageSizes.A4);
        page.Margin(2, Unit.Centimetre);
        page.DefaultTextStyle(style => style.FontFamily(FontFamily).FontSize(11).LineHeight(1.45f));
    }

    private static void ComposeCover(IContainer container, BookSource source)
    {
        container.Column(column =>
        {
            column.Spacing(12);

            if (source.Cover is not null)
            {
                column.Item().AlignCenter().MaxHeight(340).Image(source.Cover.Content).FitArea();
            }

            column.Item().PaddingTop(16).Text(source.Series.Title).FontSize(26).Bold();

            if (source.Series.Genres.Count > 0)
            {
                column.Item().Text(string.Join(" · ", source.Series.Genres)).FontSize(11).FontColor(Colors.Grey.Darken2);
            }

            column.Item().Text(source.Series.StatusLabel).FontSize(11).FontColor(Colors.Grey.Darken2);

            if (!string.IsNullOrWhiteSpace(source.Series.Description))
            {
                column.Item().PaddingTop(8).Column(description =>
                {
                    description.Spacing(6);
                    foreach (var paragraph in source.Series.Description.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                    {
                        var text = paragraph.Trim();
                        if (text.Length > 0)
                        {
                            description.Item().Text(text).FontSize(11);
                        }
                    }
                });
            }

            column.Item().PaddingTop(24).Text(text =>
            {
                text.DefaultTextStyle(style => style.FontSize(9).FontColor(Colors.Grey.Darken1));
                text.Span($"Xuất từ {BrandName} · {source.Chapters.Count} chương · ");
                text.Span(source.ExportedAtUtc.ToString("dd/MM/yyyy", Culture));
            });
        });
    }

    private static void ComposeTableOfContents(ColumnDescriptor column, BookSource source)
    {
        column.Item().PaddingBottom(12).Text("Mục lục").FontSize(20).Bold();
        foreach (var chapter in source.Chapters)
        {
            var name = SectionName(chapter);
            column.Item().PaddingVertical(2).Row(row =>
            {
                row.RelativeItem().SectionLink(name).Text(ChapterHeading(chapter));
                row.ConstantItem(40).AlignRight().SectionLink(name).Text(text => text.BeginPageNumberOfSection(name));
            });
        }
    }

    private static void ComposeChapter(ColumnDescriptor column, BookChapter chapter)
    {
        column.Spacing(8);
        column.Item().PaddingBottom(8).Text(ChapterHeading(chapter)).FontSize(17).Bold();

        if (chapter.Blocks.Count == 0)
        {
            column.Item().Text("(Chương không có nội dung)").Italic().FontColor(Colors.Grey.Darken1);
            return;
        }

        foreach (var block in chapter.Blocks)
        {
            switch (block)
            {
                case ParagraphBlock paragraph:
                    column.Item().Text(text => WriteRuns(text, paragraph.Runs, paragraph.Align, InlineStyle.None));
                    break;
                case HeadingBlock heading:
                    var size = heading.Level switch { 1 => 16f, 2 => 14f, _ => 12.5f };
                    column.Item().PaddingTop(6).Text(text =>
                    {
                        text.DefaultTextStyle(style => style.FontSize(size).Bold());
                        WriteRuns(text, heading.Runs, heading.Align, InlineStyle.None);
                    });
                    break;
                case ListBlock list:
                    column.Item().PaddingLeft(6).Column(listColumn =>
                    {
                        listColumn.Spacing(2);
                        for (var i = 0; i < list.Items.Count; i++)
                        {
                            var marker = list.Ordered ? $"{i + 1}." : "•";
                            var item = list.Items[i];
                            listColumn.Item().Row(row =>
                            {
                                row.ConstantItem(22).Text(marker);
                                row.RelativeItem().Text(text => WriteRuns(text, item, TextAlign.Start, InlineStyle.None));
                            });
                        }
                    });
                    break;
                case QuoteBlock quote:
                    column.Item()
                        .BorderLeft(2).BorderColor(Colors.Grey.Lighten1)
                        .PaddingLeft(10).PaddingVertical(2)
                        .Column(quoteColumn =>
                        {
                            quoteColumn.Spacing(6);
                            foreach (var paragraph in quote.Paragraphs)
                            {
                                quoteColumn.Item().Text(text => WriteRuns(text, paragraph.Runs, paragraph.Align, InlineStyle.Italic));
                            }
                        });
                    break;
                case RuleBlock:
                    column.Item().PaddingVertical(6).LineHorizontal(0.75f).LineColor(Colors.Grey.Lighten1);
                    break;
            }
        }
    }

    private static void WriteRuns(TextDescriptor text, IReadOnlyList<InlineRun> runs, TextAlign align, InlineStyle baseStyle)
    {
        switch (align)
        {
            case TextAlign.Center:
                text.AlignCenter();
                break;
            case TextAlign.End:
                text.AlignRight();
                break;
        }

        foreach (var run in runs)
        {
            if (run.IsLineBreak)
            {
                text.Span("\n");
                continue;
            }

            var span = text.Span(run.Text);
            var style = run.Style | baseStyle;
            if (style.HasFlag(InlineStyle.Bold)) span.Bold();
            if (style.HasFlag(InlineStyle.Italic)) span.Italic();
            if (style.HasFlag(InlineStyle.Underline)) span.Underline();
            if (style.HasFlag(InlineStyle.Strike)) span.Strikethrough();
            if (style.HasFlag(InlineStyle.Subscript)) span.Subscript();
            if (style.HasFlag(InlineStyle.Superscript)) span.Superscript();
        }
    }

    private static string ChapterHeading(BookChapter chapter) => chapter.Heading;

    private static string SectionName(BookChapter chapter) => $"chapter-{chapter.Id:N}";
}
