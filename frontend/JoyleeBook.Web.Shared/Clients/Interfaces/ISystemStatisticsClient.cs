using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Statistics;

namespace JoyleeBook.Web.Shared.Clients.Interfaces;

/// <summary>Thống kê toàn hệ thống cho Admin; <c>period</c> null hoặc "all" là toàn bộ thời gian.</summary>
public interface ISystemStatisticsClient
{
    Task<ApiResponse<SystemUserStatistics>> GetUserStatisticsAsync(string? period, CancellationToken cancellationToken = default);
    Task<ApiResponse<SystemSeriesStatistics>> GetSeriesStatisticsAsync(string? period, CancellationToken cancellationToken = default);
    Task<ApiResponse<SystemChapterStatistics>> GetChapterStatisticsAsync(string? period, CancellationToken cancellationToken = default);
    Task<ApiResponse<SystemReadingStatistics>> GetReadingStatisticsAsync(string? period, CancellationToken cancellationToken = default);
}
