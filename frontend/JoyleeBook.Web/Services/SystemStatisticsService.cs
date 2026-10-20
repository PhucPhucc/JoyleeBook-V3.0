using JoyleeBook.Web.Interfaces;
using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Services.Common;

namespace JoyleeBook.Web.Services;

public sealed class SystemStatisticsService(IApiClient apiClient) : ISystemStatisticsService
{
    public Task<ApiResponse<SystemUserStatistics>> GetUserStatisticsAsync(string? period, CancellationToken cancellationToken = default)
    {
        var url = string.IsNullOrWhiteSpace(period) || period == "all"
            ? "/api/users/statistics"
            : $"/api/users/statistics?period={Uri.EscapeDataString(period)}";
        return apiClient.GetAuthorizedAsync<SystemUserStatistics>(url, cancellationToken);
    }

    public Task<ApiResponse<SystemSeriesStatistics>> GetSeriesStatisticsAsync(string? period, CancellationToken cancellationToken = default)
    {
        var url = string.IsNullOrWhiteSpace(period) || period == "all"
            ? "/api/series/statistics"
            : $"/api/series/statistics?period={Uri.EscapeDataString(period)}";
        return apiClient.GetAuthorizedAsync<SystemSeriesStatistics>(url, cancellationToken);
    }

    public Task<ApiResponse<SystemChapterStatistics>> GetChapterStatisticsAsync(string? period, CancellationToken cancellationToken = default)
    {
        var url = string.IsNullOrWhiteSpace(period) || period == "all"
            ? "/api/chapters/statistics"
            : $"/api/chapters/statistics?period={Uri.EscapeDataString(period)}";
        return apiClient.GetAuthorizedAsync<SystemChapterStatistics>(url, cancellationToken);
    }

    public Task<ApiResponse<SystemReadingStatistics>> GetReadingStatisticsAsync(string? period, CancellationToken cancellationToken = default)
    {
        var url = string.IsNullOrWhiteSpace(period) || period == "all"
            ? "/api/library/statistics"
            : $"/api/library/statistics?period={Uri.EscapeDataString(period)}";
        return apiClient.GetAuthorizedAsync<SystemReadingStatistics>(url, cancellationToken);
    }
}
