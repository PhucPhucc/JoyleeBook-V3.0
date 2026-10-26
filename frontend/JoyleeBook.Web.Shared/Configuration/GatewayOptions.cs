namespace JoyleeBook.Web.Shared.Configuration;

/// <summary>Cấu hình <c>Gateway</c>: URL mà server Blazor gọi (Docker: <c>http://gateway:8080</c>).</summary>
public sealed class GatewayOptions
{
    public const string SectionName = "Gateway";

    public Uri BaseUrl { get; set; } = new("http://localhost:5081");
}
