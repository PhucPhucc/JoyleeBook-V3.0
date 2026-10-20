using JoyleeBook.Web.Shared.Models.Common;

namespace JoyleeBook.Public.Services.Common;

public interface IApiClient
{
    Task<ApiResponse<T>> GetAsync<T>(string url, CancellationToken cancellationToken = default);
    Task<ApiResponse<T>> GetAuthorizedAsync<T>(string url, CancellationToken cancellationToken = default);
    Task<ApiResponse<T>> PostAsync<T>(string url, object payload, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> PostNoContentAsync(string url, string bearerToken, CancellationToken cancellationToken = default);
    Task<ApiResponse<T>> PutAsync<T>(string url, object payload, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> PutNoContentAsync(string url, object payload, CancellationToken cancellationToken = default);
    Task<ApiResponse<T>> PatchAsync<T>(string url, object? payload = null, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> DeleteAsync(string url, CancellationToken cancellationToken = default);
    Task<ApiResponse<T>> PostMultipartAsync<T>(string url, MultipartFormDataContent content, CancellationToken cancellationToken = default);
}
