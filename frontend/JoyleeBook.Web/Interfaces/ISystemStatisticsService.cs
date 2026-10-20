using JoyleeBook.Web.Models.Common;

namespace JoyleeBook.Web.Interfaces;

public interface ISystemStatisticsService
{
    Task<ApiResponse<SystemUserStatistics>> GetUserStatisticsAsync(string? period, CancellationToken cancellationToken = default);
    Task<ApiResponse<SystemSeriesStatistics>> GetSeriesStatisticsAsync(string? period, CancellationToken cancellationToken = default);
    Task<ApiResponse<SystemChapterStatistics>> GetChapterStatisticsAsync(string? period, CancellationToken cancellationToken = default);
    Task<ApiResponse<SystemReadingStatistics>> GetReadingStatisticsAsync(string? period, CancellationToken cancellationToken = default);
}
