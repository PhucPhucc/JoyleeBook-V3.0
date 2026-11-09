using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Series;
using JoyleeBook.Web.Shared.Http;
using JoyleeBook.Web.Shared.Clients.Interfaces;

namespace JoyleeBook.Web.Shared.Clients;

public class SeriesClient : ISeriesClient
{
    private readonly IApiClient _apiClient;

    public SeriesClient(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<ApiResponse<List<SeriesResponse>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _apiClient.GetAsync<List<SeriesResponse>>("/api/series", cancellationToken);
    }

    public async Task<ApiResponse<List<SeriesResponse>>> GetAllManagedAsync(
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.GetAuthorizedAsync<List<SeriesResponse>>("/api/series", cancellationToken);
    }

    public async Task<ApiResponse<List<SeriesResponse>>> GetMySeriesAsync(
        Guid authorId,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.GetAuthorizedAsync<List<SeriesResponse>>(
            $"/api/series/author/{authorId}",
            cancellationToken);
    }

    public async Task<ApiResponse<SeriesResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _apiClient.GetAsync<SeriesResponse>($"/api/series/{id}", cancellationToken);
    }

    public async Task<ApiResponse<SimilarSeriesListResponse>> GetSimilarAsync(
        Guid id,
        int limit = 6,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.GetAsync<SimilarSeriesListResponse>(
            $"/api/series/{id}/similar?limit={limit}",
            cancellationToken);
    }

    public async Task<ApiResponse<SemanticSearchResponse>> SemanticSearchAsync(
        string query,
        int limit = 12,
        Guid? genreId = null,
        CancellationToken cancellationToken = default)
    {
        var url = $"/api/series/semantic-search?q={Uri.EscapeDataString(query)}&limit={limit}";
        if (genreId is { } genre)
        {
            url += $"&genreId={genre}";
        }

        return await _apiClient.GetAsync<SemanticSearchResponse>(url, cancellationToken);
    }

    public async Task<ApiResponse<List<SeriesResponse>>> LookupPublishedAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        var query = string.Join("&", ids.Select(id => $"ids={id}"));
        return await _apiClient.GetAsync<List<SeriesResponse>>($"/api/series/lookup?{query}", cancellationToken);
    }

    public async Task<ApiResponse<SeriesResponse>> GetManagedByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.GetAuthorizedAsync<SeriesResponse>($"/api/series/{id}", cancellationToken);
    }

    public async Task<ApiResponse<SeriesResponse>> GetMySeriesDetailAsync(
        Guid id,
        Guid authorId,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.GetAuthorizedAsync<SeriesResponse>(
            $"/api/series/{id}/author/{authorId}",
            cancellationToken);
    }

    public async Task<ApiResponse<SeriesResponse>> CreateAsync(CreateSeriesRequest request)
    {
        return await _apiClient.PostAsync<SeriesResponse>("/api/series", request);
    }

    public async Task<ApiResponse<SeriesResponse>> UpdateAsync(Guid id, UpdateSeriesRequest request)
    {
        return await _apiClient.PutAsync<SeriesResponse>($"/api/series/{id}", request);
    }

    public async Task<ApiResponse<bool>> DeleteAsync(Guid id)
    {
        return await _apiClient.DeleteAsync($"/api/series/{id}");
    }
}
