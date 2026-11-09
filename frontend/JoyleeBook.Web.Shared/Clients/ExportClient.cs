using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Http;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Export;
using Microsoft.AspNetCore.Http;

namespace JoyleeBook.Web.Shared.Clients;

public sealed class ExportClient : IExportClient
{
    private readonly IApiClient _apiClient;
    private readonly IAppLocalizer _text;

    public ExportClient(IApiClient apiClient, IAppLocalizer text)
    {
        _apiClient = apiClient;
        _text = text;
    }

    public async Task<ApiResponse<ApiFile>> ExportSeriesAsync(
        Guid seriesId,
        ExportFormat format,
        IReadOnlyCollection<Guid>? chapterIds,
        CancellationToken cancellationToken = default)
    {
        var request = new ExportSeriesRequest(
            format == ExportFormat.Epub ? "epub" : "pdf",
            chapterIds is { Count: > 0 } ? chapterIds.ToList() : null);

        var response = await _apiClient.PostForFileAsync($"/api/export/series/{seriesId}", request, cancellationToken);

        return response.StatusCode switch
        {
            StatusCodes.Status404NotFound => ApiResponse<ApiFile>.Fail(_text["Export.NoChapters"], response.StatusCode),
            StatusCodes.Status422UnprocessableEntity => ApiResponse<ApiFile>.Fail(_text["Export.SelectionChanged"], response.StatusCode),
            StatusCodes.Status503ServiceUnavailable => ApiResponse<ApiFile>.Fail(_text["Export.Unavailable"], response.StatusCode),
            StatusCodes.Status504GatewayTimeout => ApiResponse<ApiFile>.Fail(_text["Export.Timeout"], response.StatusCode),
            _ => response
        };
    }
}
