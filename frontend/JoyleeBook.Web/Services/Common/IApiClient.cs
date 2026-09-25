using JoyleeBook.Web.Models.Common;

namespace JoyleeBook.Web.Services.Common;

public interface IApiClient
{
    Task<ApiResponse<T>> GetAsync<T>(string url, CancellationToken cancellationToken = default);
    Task<ApiResponse<T>> PostAsync<T>(string url, object payload);
    Task<ApiResponse<T>> PutAsync<T>(string url, object payload);
    Task<ApiResponse<bool>> DeleteAsync(string url);
}
