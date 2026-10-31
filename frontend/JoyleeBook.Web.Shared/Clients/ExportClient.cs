using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Http;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Export;
using Microsoft.AspNetCore.Http;

namespace JoyleeBook.Web.Shared.Clients;

public sealed class ExportClient(IApiClient apiClient, IAppLocalizer text) : IExportClient
{
    public async Task<ApiResponse<ApiFile>> ExportSeriesAsync(
        Guid seriesId,
        ExportFormat format,
        IReadOnlyCollection<Guid>? chapterIds,
        CancellationToken cancellationToken = default)
    {
        var request = new ExportSeriesRequest(
            format == ExportFormat.Epub ? "epub" : "pdf",
            chapterIds is { Count: > 0 } ? chapterIds.ToList() : null);

        var response = await apiClient.PostForFileAsync($"/api/export/series/{seriesId}", request, cancellationToken);

        return response.StatusCode switch
        {
            StatusCodes.Status404NotFound => ApiResponse<ApiFile>.Fail(text["Export.NoChapters"], response.StatusCode),
            StatusCodes.Status422UnprocessableEntity => ApiResponse<ApiFile>.Fail(text["Export.SelectionChanged"], response.StatusCode),
            StatusCodes.Status503ServiceUnavailable => ApiResponse<ApiFile>.Fail(text["Export.Unavailable"], response.StatusCode),
            StatusCodes.Status504GatewayTimeout => ApiResponse<ApiFile>.Fail(text["Export.Timeout"], response.StatusCode),
            _ => response
        };
    }
}
