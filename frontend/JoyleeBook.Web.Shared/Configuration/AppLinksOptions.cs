namespace JoyleeBook.Web.Shared.Configuration;

/// <summary>
/// Cấu hình <c>Apps</c>: URL trình duyệt mở được của từng app frontend, dùng cho link chéo giữa Public và Admin.
/// </summary>
public sealed class AppLinksOptions
{
    public const string SectionName = "Apps";

    public string PublicUrl { get; set; } = "http://localhost:5080";
    public string AdminUrl { get; set; } = "http://localhost:5082";

    public string Public(string path) => PublicUrl.TrimEnd('/') + path;
    public string Admin(string path) => AdminUrl.TrimEnd('/') + path;
}
