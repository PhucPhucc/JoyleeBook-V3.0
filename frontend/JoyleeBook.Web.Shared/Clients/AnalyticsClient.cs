using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Http;
using JoyleeBook.Web.Shared.Models.Analytics;
using JoyleeBook.Web.Shared.Models.Common;

namespace JoyleeBook.Web.Shared.Clients;

public sealed class AnalyticsClient : IAnalyticsClient
{
    private readonly IApiClient _apiClient;

    public AnalyticsClient(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public Task<bool> TrackAsync(IReadOnlyList<InteractionEventRequest> events, CancellationToken cancellationToken = default) =>
        _apiClient.PostInBackgroundAsync("/api/analytics/events", new TrackInteractionsRequest(events), cancellationToken);

    public Task<ApiResponse<InteractionSummaryResponse>> GetSummaryAsync(
        int days,
        int utcOffsetMinutes,
        CancellationToken cancellationToken = default) =>
        _apiClient.GetAuthorizedAsync<InteractionSummaryResponse>(
            $"/api/analytics/summary?days={days}&utcOffsetMinutes={utcOffsetMinutes}",
            cancellationToken);
}
