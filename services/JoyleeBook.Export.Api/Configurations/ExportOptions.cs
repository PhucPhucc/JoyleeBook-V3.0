namespace JoyleeBook.Export.Api.Configurations;

public sealed class ExportOptions
{
    public const string SectionName = "Export";

    // Khớp với giới hạn MaxExportChapters của Chapters API.
    public int MaxChapters { get; set; } = 300;
    public long CoverMaxBytes { get; set; } = 5 * 1024 * 1024;
    public int CoverTimeoutSeconds { get; set; } = 5;

    // Rỗng = cho phép mọi host http/https; khuyến nghị giới hạn về host Cloudinary khi deploy.
    public string[] CoverAllowedHosts { get; set; } = [];
}
