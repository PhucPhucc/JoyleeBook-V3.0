using System.IO.Compression;
using System.Text;
using System.Xml;
using JoyleeBook.Export.Api.Common;
using JoyleeBook.Export.Api.Models;
using JoyleeBook.Export.Api.Services.Interfaces;

namespace JoyleeBook.Export.Api.Services;

// Dựng EPUB 3 thủ công bằng ZipArchive + XmlWriter: mimetype không nén đứng đầu, container.xml,
// content.opf, nav.xhtml (+ toc.ncx cho reader cũ), style.css, trang bìa/tựa và một XHTML mỗi chương.
public sealed class EpubBookBuilder : IBookBuilder
{
    private const string XhtmlNamespace = "http://www.w3.org/1999/xhtml";
    private const string EpubNamespace = "http://www.idpf.org/2007/ops";
    private const string OpfNamespace = "http://www.idpf.org/2007/opf";
    private const string DcNamespace = "http://purl.org/dc/elements/1.1/";
    private const string NcxNamespace = "http://www.daisy.org/z3986/2005/ncx/";
    private const string ContainerNamespace = "urn:oasis:names:tc:opendocument:xmlns:container";
    private const string BrandName = "JoyleeBook";

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private const string StyleSheet = """
        body { font-family: Georgia, "Noto Serif", serif; line-height: 1.6; margin: 0 1em; }
        h1 { font-size: 1.5em; margin: 1.5em 0 1em; }
        h2 { font-size: 1.25em; margin: 1.2em 0 .6em; }
        h3 { font-size: 1.1em; margin: 1em 0 .5em; }
        p { margin: 0 0 .8em; text-indent: 1.2em; }
        p.center { text-align: center; text-indent: 0; }
        p.end { text-align: right; text-indent: 0; }
        blockquote { margin: .8em 1.2em; padding-left: .8em; border-left: 2px solid #999; font-style: italic; }
        blockquote p { text-indent: 0; }
        hr { border: 0; border-top: 1px solid #999; margin: 1.2em 2em; }
        .cover { text-align: center; margin: 0; padding: 0; }
        .cover img { max-width: 100%; max-height: 100%; }
        .title-page { text-align: center; margin-top: 3em; }
        .title-page h1 { font-size: 2em; }
        .title-page .meta { color: #555; margin: .3em 0; text-indent: 0; }
        .title-page .description { text-align: left; margin-top: 2em; text-indent: 0; }
        """;

    public ExportFormat Format => ExportFormat.Epub;

    public ExportedFile Build(BookSource source)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            // Entry đầu tiên bắt buộc là mimetype, không nén.
            WriteEntry(archive, "mimetype", "application/epub+zip", CompressionLevel.NoCompression);
            WriteXml(archive, "META-INF/container.xml", WriteContainer);
            WriteXml(archive, "OEBPS/content.opf", writer => WritePackage(writer, source));
            WriteXml(archive, "OEBPS/nav.xhtml", writer => WriteNav(writer, source));
            WriteXml(archive, "OEBPS/toc.ncx", writer => WriteNcx(writer, source));
            WriteEntry(archive, "OEBPS/style.css", StyleSheet, CompressionLevel.Optimal);

            if (source.Cover is not null)
            {
                // Phải đóng stream của entry trước khi tạo entry kế tiếp.
                var entry = archive.CreateEntry($"OEBPS/cover.{source.Cover.Extension}", CompressionLevel.NoCompression);
                using (var coverStream = entry.Open())
                {
                    coverStream.Write(source.Cover.Content);
                }

                WriteXml(archive, "OEBPS/cover.xhtml", writer => WriteCoverPage(writer, source));
            }

            WriteXml(archive, "OEBPS/title.xhtml", writer => WriteTitlePage(writer, source));

            for (var i = 0; i < source.Chapters.Count; i++)
            {
                var chapter = source.Chapters[i];
                WriteXml(archive, $"OEBPS/{ChapterFile(i)}", writer => WriteChapter(writer, chapter));
            }
        }

        return new ExportedFile(stream.ToArray(), "application/epub+zip", $"{FileNameSlug.Create(source.Series.Title)}.epub");
    }

    private static string ChapterFile(int index) => $"chapter-{index + 1:D4}.xhtml";

    private static string ChapterId(int index) => $"chapter-{index + 1:D4}";

    private static string ChapterHeading(BookChapter chapter) => chapter.Heading;

    private static void WriteEntry(ZipArchive archive, string path, string content, CompressionLevel level)
    {
        var entry = archive.CreateEntry(path, level);
        using var entryStream = entry.Open();
        var bytes = Utf8NoBom.GetBytes(content);
        entryStream.Write(bytes);
    }

    private static void WriteXml(ZipArchive archive, string path, Action<XmlWriter> write)
    {
        var entry = archive.CreateEntry(path, CompressionLevel.Optimal);
        using var entryStream = entry.Open();
        using var writer = XmlWriter.Create(entryStream, new XmlWriterSettings
        {
            Encoding = Utf8NoBom,
            // Không thụt lề: khoảng trắng do indent sẽ lọt vào nội dung mixed-content của <p>.
            Indent = false,
            OmitXmlDeclaration = false,
            CloseOutput = false
        });
        writer.WriteStartDocument();
        write(writer);
        writer.WriteEndDocument();
    }

    private static void WriteContainer(XmlWriter writer)
    {
        writer.WriteStartElement("container", ContainerNamespace);
        writer.WriteAttributeString("version", "1.0");
        writer.WriteStartElement("rootfiles", ContainerNamespace);
        writer.WriteStartElement("rootfile", ContainerNamespace);
        writer.WriteAttributeString("full-path", "OEBPS/content.opf");
        writer.WriteAttributeString("media-type", "application/oebps-package+xml");
        writer.WriteEndElement();
        writer.WriteEndElement();
        writer.WriteEndElement();
    }

    private static void WritePackage(XmlWriter writer, BookSource source)
    {
        writer.WriteStartElement("package", OpfNamespace);
        writer.WriteAttributeString("version", "3.0");
        writer.WriteAttributeString("unique-identifier", "pub-id");
        writer.WriteAttributeString("xml", "lang", null, "vi");

        writer.WriteStartElement("metadata", OpfNamespace);
        writer.WriteAttributeString("xmlns", "dc", null, DcNamespace);
        writer.WriteStartElement("dc", "identifier", DcNamespace);
        writer.WriteAttributeString("id", "pub-id");
        writer.WriteString($"urn:uuid:{source.Series.Id}");
        writer.WriteEndElement();
        writer.WriteElementString("dc", "title", DcNamespace, source.Series.Title);
        writer.WriteElementString("dc", "language", DcNamespace, "vi");
        writer.WriteElementString("dc", "publisher", DcNamespace, BrandName);
        if (!string.IsNullOrWhiteSpace(source.Series.Description))
        {
            writer.WriteElementString("dc", "description", DcNamespace, source.Series.Description);
        }

        foreach (var genre in source.Series.Genres)
        {
            writer.WriteElementString("dc", "subject", DcNamespace, genre);
        }

        writer.WriteStartElement("meta", OpfNamespace);
        writer.WriteAttributeString("property", "dcterms:modified");
        writer.WriteString(source.ExportedAtUtc.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"));
        writer.WriteEndElement();

        if (source.Cover is not null)
        {
            writer.WriteStartElement("meta", OpfNamespace);
            writer.WriteAttributeString("name", "cover");
            writer.WriteAttributeString("content", "cover-image");
            writer.WriteEndElement();
        }

        writer.WriteEndElement(); // metadata

        writer.WriteStartElement("manifest", OpfNamespace);
        WriteItem(writer, "nav", "nav.xhtml", "application/xhtml+xml", "nav");
        WriteItem(writer, "ncx", "toc.ncx", "application/x-dtbncx+xml");
        WriteItem(writer, "css", "style.css", "text/css");
        if (source.Cover is not null)
        {
            WriteItem(writer, "cover-image", $"cover.{source.Cover.Extension}", source.Cover.MediaType, "cover-image");
            WriteItem(writer, "cover", "cover.xhtml", "application/xhtml+xml");
        }

        WriteItem(writer, "title", "title.xhtml", "application/xhtml+xml");
        for (var i = 0; i < source.Chapters.Count; i++)
        {
            WriteItem(writer, ChapterId(i), ChapterFile(i), "application/xhtml+xml");
        }

        writer.WriteEndElement(); // manifest

        writer.WriteStartElement("spine", OpfNamespace);
        writer.WriteAttributeString("toc", "ncx");
        if (source.Cover is not null)
        {
            WriteItemRef(writer, "cover");
        }

        WriteItemRef(writer, "title");
        for (var i = 0; i < source.Chapters.Count; i++)
        {
            WriteItemRef(writer, ChapterId(i));
        }

        writer.WriteEndElement(); // spine
        writer.WriteEndElement(); // package
    }

    private static void WriteItem(XmlWriter writer, string id, string href, string mediaType, string? properties = null)
    {
        writer.WriteStartElement("item", OpfNamespace);
        writer.WriteAttributeString("id", id);
        writer.WriteAttributeString("href", href);
        writer.WriteAttributeString("media-type", mediaType);
        if (properties is not null)
        {
            writer.WriteAttributeString("properties", properties);
        }

        writer.WriteEndElement();
    }

    private static void WriteItemRef(XmlWriter writer, string idref)
    {
        writer.WriteStartElement("itemref", OpfNamespace);
        writer.WriteAttributeString("idref", idref);
        writer.WriteEndElement();
    }

    private static void WriteNav(XmlWriter writer, BookSource source)
    {
        BeginXhtml(writer, "Mục lục");
        writer.WriteStartElement("nav", XhtmlNamespace);
        writer.WriteAttributeString("epub", "type", EpubNamespace, "toc");
        writer.WriteAttributeString("id", "toc");
        writer.WriteElementString("h1", XhtmlNamespace, "Mục lục");
        writer.WriteStartElement("ol", XhtmlNamespace);
        for (var i = 0; i < source.Chapters.Count; i++)
        {
            writer.WriteStartElement("li", XhtmlNamespace);
            writer.WriteStartElement("a", XhtmlNamespace);
            writer.WriteAttributeString("href", ChapterFile(i));
            writer.WriteString(ChapterHeading(source.Chapters[i]));
            writer.WriteEndElement();
            writer.WriteEndElement();
        }

        writer.WriteEndElement(); // ol
        writer.WriteEndElement(); // nav
        EndXhtml(writer);
    }

    private static void WriteNcx(XmlWriter writer, BookSource source)
    {
        writer.WriteStartElement("ncx", NcxNamespace);
        writer.WriteAttributeString("version", "2005-1");
        writer.WriteStartElement("head", NcxNamespace);
        WriteNcxMeta(writer, "dtb:uid", $"urn:uuid:{source.Series.Id}");
        WriteNcxMeta(writer, "dtb:depth", "1");
        WriteNcxMeta(writer, "dtb:totalPageCount", "0");
        WriteNcxMeta(writer, "dtb:maxPageNumber", "0");
        writer.WriteEndElement();
        writer.WriteStartElement("docTitle", NcxNamespace);
        writer.WriteElementString("text", NcxNamespace, source.Series.Title);
        writer.WriteEndElement();
        writer.WriteStartElement("navMap", NcxNamespace);
        for (var i = 0; i < source.Chapters.Count; i++)
        {
            writer.WriteStartElement("navPoint", NcxNamespace);
            writer.WriteAttributeString("id", $"navpoint-{i + 1}");
            writer.WriteAttributeString("playOrder", (i + 1).ToString());
            writer.WriteStartElement("navLabel", NcxNamespace);
            writer.WriteElementString("text", NcxNamespace, ChapterHeading(source.Chapters[i]));
            writer.WriteEndElement();
            writer.WriteStartElement("content", NcxNamespace);
            writer.WriteAttributeString("src", ChapterFile(i));
            writer.WriteEndElement();
            writer.WriteEndElement();
        }

        writer.WriteEndElement(); // navMap
        writer.WriteEndElement(); // ncx
    }

    private static void WriteNcxMeta(XmlWriter writer, string name, string content)
    {
        writer.WriteStartElement("meta", NcxNamespace);
        writer.WriteAttributeString("name", name);
        writer.WriteAttributeString("content", content);
        writer.WriteEndElement();
    }

    private static void WriteCoverPage(XmlWriter writer, BookSource source)
    {
        BeginXhtml(writer, source.Series.Title);
        writer.WriteStartElement("section", XhtmlNamespace);
        writer.WriteAttributeString("epub", "type", EpubNamespace, "cover");
        writer.WriteAttributeString("class", "cover");
        writer.WriteStartElement("img", XhtmlNamespace);
        writer.WriteAttributeString("src", $"cover.{source.Cover!.Extension}");
        writer.WriteAttributeString("alt", source.Series.Title);
        writer.WriteEndElement();
        writer.WriteEndElement();
        EndXhtml(writer);
    }

    private static void WriteTitlePage(XmlWriter writer, BookSource source)
    {
        BeginXhtml(writer, source.Series.Title);
        writer.WriteStartElement("section", XhtmlNamespace);
        writer.WriteAttributeString("epub", "type", EpubNamespace, "titlepage");
        writer.WriteAttributeString("class", "title-page");
        writer.WriteElementString("h1", XhtmlNamespace, source.Series.Title);
        if (source.Series.Genres.Count > 0)
        {
            WriteParagraph(writer, string.Join(" · ", source.Series.Genres), "meta");
        }

        WriteParagraph(writer, source.Series.StatusLabel, "meta");
        WriteParagraph(writer, $"Xuất từ {BrandName} · {source.Chapters.Count} chương · {source.ExportedAtUtc:dd/MM/yyyy}", "meta");

        if (!string.IsNullOrWhiteSpace(source.Series.Description))
        {
            writer.WriteStartElement("div", XhtmlNamespace);
            writer.WriteAttributeString("class", "description");
            foreach (var paragraph in source.Series.Description.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var text = paragraph.Trim();
                if (text.Length > 0)
                {
                    WriteParagraph(writer, text);
                }
            }

            writer.WriteEndElement();
        }

        writer.WriteEndElement(); // section
        EndXhtml(writer);
    }

    private static void WriteParagraph(XmlWriter writer, string text, string? cssClass = null)
    {
        writer.WriteStartElement("p", XhtmlNamespace);
        if (cssClass is not null)
        {
            writer.WriteAttributeString("class", cssClass);
        }

        writer.WriteString(text);
        writer.WriteEndElement();
    }

    private static void WriteChapter(XmlWriter writer, BookChapter chapter)
    {
        BeginXhtml(writer, ChapterHeading(chapter));
        writer.WriteStartElement("section", XhtmlNamespace);
        writer.WriteAttributeString("epub", "type", EpubNamespace, "chapter");
        writer.WriteElementString("h1", XhtmlNamespace, ChapterHeading(chapter));

        foreach (var block in chapter.Blocks)
        {
            WriteBlock(writer, block);
        }

        writer.WriteEndElement(); // section
        EndXhtml(writer);
    }

    private static void WriteBlock(XmlWriter writer, ContentBlock block)
    {
        switch (block)
        {
            case ParagraphBlock paragraph:
                WriteRunsElement(writer, "p", paragraph.Runs, paragraph.Align);
                break;
            case HeadingBlock heading:
                // h1 dành cho tiêu đề chương; heading trong nội dung lùi một cấp.
                WriteRunsElement(writer, $"h{Math.Clamp(heading.Level + 1, 2, 4)}", heading.Runs, heading.Align);
                break;
            case ListBlock list:
                writer.WriteStartElement(list.Ordered ? "ol" : "ul", XhtmlNamespace);
                foreach (var item in list.Items)
                {
                    WriteRunsElement(writer, "li", item, TextAlign.Start);
                }

                writer.WriteEndElement();
                break;
            case QuoteBlock quote:
                writer.WriteStartElement("blockquote", XhtmlNamespace);
                foreach (var paragraph in quote.Paragraphs)
                {
                    WriteRunsElement(writer, "p", paragraph.Runs, paragraph.Align);
                }

                writer.WriteEndElement();
                break;
            case RuleBlock:
                writer.WriteStartElement("hr", XhtmlNamespace);
                writer.WriteEndElement();
                break;
        }
    }

    private static void WriteRunsElement(XmlWriter writer, string tag, IReadOnlyList<InlineRun> runs, TextAlign align)
    {
        writer.WriteStartElement(tag, XhtmlNamespace);
        if (align == TextAlign.Center)
        {
            writer.WriteAttributeString("class", "center");
        }
        else if (align == TextAlign.End)
        {
            writer.WriteAttributeString("class", "end");
        }

        foreach (var run in runs)
        {
            if (run.IsLineBreak)
            {
                writer.WriteStartElement("br", XhtmlNamespace);
                writer.WriteEndElement();
                continue;
            }

            var wrappers = new List<string>(4);
            if (run.Style.HasFlag(InlineStyle.Bold)) wrappers.Add("strong");
            if (run.Style.HasFlag(InlineStyle.Italic)) wrappers.Add("em");
            if (run.Style.HasFlag(InlineStyle.Underline)) wrappers.Add("u");
            if (run.Style.HasFlag(InlineStyle.Strike)) wrappers.Add("s");
            if (run.Style.HasFlag(InlineStyle.Subscript)) wrappers.Add("sub");
            if (run.Style.HasFlag(InlineStyle.Superscript)) wrappers.Add("sup");

            foreach (var wrapper in wrappers)
            {
                writer.WriteStartElement(wrapper, XhtmlNamespace);
            }

            writer.WriteString(run.Text);

            for (var i = 0; i < wrappers.Count; i++)
            {
                writer.WriteEndElement();
            }
        }

        writer.WriteEndElement();
    }

    private static void BeginXhtml(XmlWriter writer, string title)
    {
        writer.WriteDocType("html", null, null, null);
        writer.WriteStartElement("html", XhtmlNamespace);
        writer.WriteAttributeString("xmlns", "epub", null, EpubNamespace);
        writer.WriteAttributeString("xml", "lang", null, "vi");
        writer.WriteStartElement("head", XhtmlNamespace);
        writer.WriteElementString("title", XhtmlNamespace, title);
        writer.WriteStartElement("link", XhtmlNamespace);
        writer.WriteAttributeString("rel", "stylesheet");
        writer.WriteAttributeString("type", "text/css");
        writer.WriteAttributeString("href", "style.css");
        writer.WriteEndElement();
        writer.WriteEndElement(); // head
        writer.WriteStartElement("body", XhtmlNamespace);
    }

    private static void EndXhtml(XmlWriter writer)
    {
        writer.WriteEndElement(); // body
        writer.WriteEndElement(); // html
    }
}
