using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Http;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Statistics;

namespace JoyleeBook.Web.Shared.Clients;

public sealed class SystemStatisticsClient : ISystemStatisticsClient
{
    private readonly IApiClient _apiClient;

    public SystemStatisticsClient(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public Task<ApiResponse<SystemUserStatistics>> GetUserStatisticsAsync(string? period, CancellationToken cancellationToken = default) =>
        _apiClient.GetAuthorizedAsync<SystemUserStatistics>(StatisticsUrl("/api/users/statistics", period), cancellationToken);

    public Task<ApiResponse<SystemSeriesStatistics>> GetSeriesStatisticsAsync(string? period, CancellationToken cancellationToken = default) =>
        _apiClient.GetAuthorizedAsync<SystemSeriesStatistics>(StatisticsUrl("/api/series/statistics", period), cancellationToken);

    public Task<ApiResponse<SystemChapterStatistics>> GetChapterStatisticsAsync(string? period, CancellationToken cancellationToken = default) =>
        _apiClient.GetAuthorizedAsync<SystemChapterStatistics>(StatisticsUrl("/api/chapters/statistics", period), cancellationToken);

    public Task<ApiResponse<SystemReadingStatistics>> GetReadingStatisticsAsync(string? period, CancellationToken cancellationToken = default) =>
        _apiClient.GetAuthorizedAsync<SystemReadingStatistics>(StatisticsUrl("/api/library/statistics", period), cancellationToken);

    private static string StatisticsUrl(string path, string? period) =>
        string.IsNullOrWhiteSpace(period) || period == "all"
            ? path
            : $"{path}?period={Uri.EscapeDataString(period)}";
}
