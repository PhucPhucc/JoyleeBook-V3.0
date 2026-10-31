using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Http;
using JoyleeBook.Web.Shared.Models.Analytics;
using JoyleeBook.Web.Shared.Models.Common;

namespace JoyleeBook.Web.Shared.Clients;

public sealed class AnalyticsClient(IApiClient apiClient) : IAnalyticsClient
{
    public Task<bool> TrackAsync(IReadOnlyList<InteractionEventRequest> events, CancellationToken cancellationToken = default) =>
        apiClient.PostInBackgroundAsync("/api/analytics/events", new TrackInteractionsRequest(events), cancellationToken);

    public Task<ApiResponse<InteractionSummaryResponse>> GetSummaryAsync(
        int days,
        int utcOffsetMinutes,
        CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<InteractionSummaryResponse>(
            $"/api/analytics/summary?days={days}&utcOffsetMinutes={utcOffsetMinutes}",
            cancellationToken);
}
