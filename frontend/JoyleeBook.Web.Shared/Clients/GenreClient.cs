using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Genre;
using JoyleeBook.Web.Shared.Http;

namespace JoyleeBook.Web.Shared.Clients;

public class GenreClient : IGenreClient
{
    private readonly IApiClient _apiClient;

    public GenreClient(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<ApiResponse<List<GenreResponse>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _apiClient.GetAsync<List<GenreResponse>>("/api/genres", cancellationToken);
    }

    public async Task<ApiResponse<GenreResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _apiClient.GetAsync<GenreResponse>($"/api/genres/{id}", cancellationToken);
    }

    public async Task<ApiResponse<GenreResponse>> CreateAsync(CreateGenreRequest request, CancellationToken cancellationToken = default)
    {
        return await _apiClient.PostAsync<GenreResponse>("/api/genres", request, cancellationToken);
    }

    public async Task<ApiResponse<GenreResponse>> UpdateAsync(Guid id, UpdateGenreRequest request, CancellationToken cancellationToken = default)
    {
        return await _apiClient.PutAsync<GenreResponse>($"/api/genres/{id}", request, cancellationToken);
    }

    public async Task<ApiResponse<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _apiClient.DeleteAsync($"/api/genres/{id}", cancellationToken);
    }
}
