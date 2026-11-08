using JoyleeBook.Community.Api.Authentication;
using JoyleeBook.Community.Api.Common;
using JoyleeBook.Community.Api.Entities;
using JoyleeBook.Community.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace JoyleeBook.Community.Api.Services;

// Gọi trực tiếp Series/Chapters bằng khóa nội bộ; Gateway không proxy prefix "internal/".
public sealed class ReportContentClient : IReportContentClient
{
    private readonly IHttpClientFactory _clients;
    private readonly GatewayTrustOptions _trustOptions;
    private readonly ILogger<ReportContentClient> _logger;

    public ReportContentClient(
        IHttpClientFactory clients,
        IOptions<GatewayTrustOptions> trustOptions,
        ILogger<ReportContentClient> logger)
    {
        _clients = clients;
        _trustOptions = trustOptions.Value;
        _logger = logger;
    }
    public async Task<Result> HideAsync(ReportTargetType type, Guid targetId, CancellationToken cancellationToken)
    {
        try
        {
            if (type == ReportTargetType.Series)
            {
                var series = await SendAsync("report-series", $"internal/series/{targetId}/hide", cancellationToken);
                if (!series) return Unavailable();

                // Ẩn series nhưng vẫn phải khóa chapter để link chương trực tiếp không còn truy cập được.
                var chapters = await SendAsync("report-chapters", $"internal/chapters/series/{targetId}/hide", cancellationToken);
                return chapters ? Result.Success() : Unavailable();
            }

            var chapter = await SendAsync("report-chapters", $"internal/chapters/{targetId}/hide", cancellationToken);
            return chapter ? Result.Success() : Unavailable();
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Unavailable();
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(exception, "Không gọi được dịch vụ nội dung để ẩn target {TargetType}/{TargetId}", type, targetId);
            return Unavailable();
        }
    }

    private async Task<bool> SendAsync(string clientName, string path, CancellationToken cancellationToken)
    {
        using var client = _clients.CreateClient(clientName);
        using var request = new HttpRequestMessage(HttpMethod.Put, path);
        request.Headers.Add(GatewayHeaderAuthenticationHandler.HeaderGatewayKey, _trustOptions.Key);
        request.Headers.Add("X-Service-Name", "community");

        using var response = await client.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            return true;
        }

        _logger.LogWarning("Dịch vụ nội dung trả {StatusCode} khi gọi {Path}", (int)response.StatusCode, path);
        return false;
    }

    private static Result Unavailable() => Result.Failure(
        Error.Unavailable("Report.ContentUnavailable", "Không thể ẩn nội dung bị báo cáo. Vui lòng thử lại sau."));
}
