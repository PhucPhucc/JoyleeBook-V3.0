using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Options;

namespace JoyleeBook.Web.Shared.Configuration;

/// <summary>
/// Giao diện cung cấp URL trình duyệt của từng app frontend, dùng cho link chéo giữa Public và Admin.
/// </summary>
public interface IAppLinks
{
    string PublicUrl { get; }
    string AdminUrl { get; }
    string Public(string path);
    string Admin(string path);

    /// <summary>
    /// Cho phép gọi <c>Apps.Value.Public(...)</c> tương thích ngược với <see cref="IOptions{T}"/>.
    /// </summary>
    IAppLinks Value => this;
}

/// <summary>
/// Cấu hình <c>Apps</c>: URL cấu hình của từng app frontend.
/// </summary>
public sealed class AppLinksOptions : IAppLinks
{
    public const string SectionName = "Apps";
    public const string DefaultPublicUrl = "http://localhost:5080";
    public const string DefaultAdminUrl = "http://localhost:5082";

    public string PublicUrl { get; set; } = DefaultPublicUrl;
    public string AdminUrl { get; set; } = DefaultAdminUrl;

    public IAppLinks Value => this;

    public string Public(string path) => Normalize(PublicUrl, path);
    public string Admin(string path) => Normalize(AdminUrl, path);

    internal static string Normalize(string baseUrl, string path)
    {
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            return string.IsNullOrEmpty(path) ? "/" : (path.StartsWith('/') ? path : "/" + path);
        }

        path = string.IsNullOrEmpty(path) ? string.Empty : (path.StartsWith('/') ? path : "/" + path);
        return baseUrl.TrimEnd('/') + path;
    }
}

/// <summary>
/// Triển khai <see cref="IAppLinks"/> với khả năng tự động suy luận domain tương ứng
/// khi chạy trên subdomain (ví dụ: joyleebook.duckdns.org &lt;-&gt; admin.joyleebook.duckdns.org).
/// </summary>
public sealed class AppLinks : IAppLinks
{
    private readonly AppLinksOptions _options;
    private readonly NavigationManager? _navigation;

    public AppLinks(IOptions<AppLinksOptions> options, NavigationManager? navigation = null)
    {
        _options = options.Value;
        _navigation = navigation;
    }

    public string PublicUrl => Resolve(_options.PublicUrl, isAdmin: false);
    public string AdminUrl => Resolve(_options.AdminUrl, isAdmin: true);

    public IAppLinks Value => this;

    public string Public(string path) => AppLinksOptions.Normalize(PublicUrl, path);
    public string Admin(string path) => AppLinksOptions.Normalize(AdminUrl, path);

    private string Resolve(string configuredUrl, bool isAdmin)
    {
        // 1. Cấu hình tuyệt đối trỏ domain ngoài (không phải localhost) là nguồn sự thật.
        if (HasExplicitNonLocalhostUrl(configuredUrl))
        {
            return configuredUrl.TrimEnd('/');
        }

        // 2. Không có cấu hình dùng được: suy ra domain còn lại từ domain đang truy cập.
        //    Đây là trường hợp deploy thiếu Apps__PublicUrl/Apps__AdminUrl; nếu trả về
        //    đường dẫn tương đối thì link chéo sẽ trỏ nhầm sang app hiện tại và 404.
        if (_navigation is not null
            && Uri.TryCreate(_navigation.BaseUri, UriKind.Absolute, out var currentUri)
            && !IsLocalhostOrLoopback(currentUri.Host))
        {
            return ResolveSiblingOrigin(currentUri, isAdmin);
        }

        // 3. Dev/localhost hoặc không có NavigationManager: dùng cấu hình tuyệt đối nếu hợp lệ,
        //    cuối cùng là mặc định; không bao giờ trả về đường dẫn tương đối cho link chéo.
        if (Uri.TryCreate(configuredUrl, UriKind.Absolute, out _))
        {
            return configuredUrl.TrimEnd('/');
        }

        return isAdmin ? AppLinksOptions.DefaultAdminUrl : AppLinksOptions.DefaultPublicUrl;
    }

    private static string ResolveSiblingOrigin(Uri currentUri, bool isAdmin)
    {
        var host = currentUri.Host;

        if (isAdmin)
        {
            // Host là IP thì không có subdomain để thêm, chỉ đổi port bên dưới.
            if (!IPAddress.TryParse(host, out _) && !host.StartsWith("admin.", StringComparison.OrdinalIgnoreCase))
            {
                host = "admin." + host;
            }
        }
        else if (host.StartsWith("admin.", StringComparison.OrdinalIgnoreCase))
        {
            host = host["admin.".Length..];
        }

        var builder = new UriBuilder(currentUri)
        {
            Host = host,
            Path = string.Empty,
            Query = string.Empty,
            Fragment = string.Empty
        };

        // App chạy local bằng hai port cố định: đổi port khi suy ra app còn lại.
        if (isAdmin && currentUri.Port == 5080)
        {
            builder.Port = 5082;
        }
        else if (!isAdmin && currentUri.Port == 5082)
        {
            builder.Port = 5080;
        }

        return builder.Uri.GetLeftPart(UriPartial.Authority);
    }

    private static bool IsLocalhostOrLoopback(string host)
    {
        if (string.IsNullOrWhiteSpace(host)) return true;
        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase)) return true;
        return IPAddress.TryParse(host, out var ip) && IPAddress.IsLoopback(ip);
    }

    private static bool HasExplicitNonLocalhostUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;
        return !IsLocalhostOrLoopback(uri.Host);
    }
}
