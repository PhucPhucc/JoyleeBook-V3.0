using JoyleeBook.Web.Shared.Models.Analytics;
using JoyleeBook.Web.Shared.Models.Common;

namespace JoyleeBook.Web.Shared.Clients.Interfaces;

public interface IAnalyticsClient
{
    /// <summary>Gửi một lô tương tác; không hiện lỗi cho người dùng. Trả false khi Gateway/Analytics không nhận.</summary>
    Task<bool> TrackAsync(IReadOnlyList<InteractionEventRequest> events, CancellationToken cancellationToken = default);

    /// <summary>Thống kê tương tác cho Admin trong <paramref name="days"/> ngày gần nhất theo múi giờ của người xem.</summary>
    Task<ApiResponse<InteractionSummaryResponse>> GetSummaryAsync(
        int days,
        int utcOffsetMinutes,
        CancellationToken cancellationToken = default);
}
