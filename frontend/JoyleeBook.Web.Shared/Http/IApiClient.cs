using JoyleeBook.Web.Shared.Models.Common;

namespace JoyleeBook.Web.Shared.Http;

public interface IApiClient
{
    Task<ApiResponse<T>> GetAsync<T>(string url, CancellationToken cancellationToken = default);
    Task<ApiResponse<T>> GetAuthorizedAsync<T>(string url, CancellationToken cancellationToken = default);
    Task<ApiResponse<T>> PostAsync<T>(string url, object payload, CancellationToken cancellationToken = default);
    // POST cho tác vụ nền (ví dụ ghi nhận tương tác): không hiện snackbar, không ném lỗi mạng; chỉ trả thành công hay không.
    Task<bool> PostInBackgroundAsync(string url, object payload, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> PostNoContentAsync(string url, string bearerToken, CancellationToken cancellationToken = default);
    Task<ApiResponse<T>> PutAsync<T>(string url, object payload, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> PutNoContentAsync(string url, object payload, CancellationToken cancellationToken = default);
    Task<ApiResponse<T>> PatchAsync<T>(string url, object? payload = null, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> DeleteAsync(string url, CancellationToken cancellationToken = default);
    Task<ApiResponse<T>> PostMultipartAsync<T>(string url, MultipartFormDataContent content, CancellationToken cancellationToken = default);
    Task<ApiResponse<T>> PutMultipartAsync<T>(string url, MultipartFormDataContent content, CancellationToken cancellationToken = default);
    // POST JSON và nhận file nhị phân (ví dụ xuất PDF/EPUB); lỗi vẫn đọc theo ProblemDetails.
    Task<ApiResponse<ApiFile>> PostForFileAsync(string url, object payload, CancellationToken cancellationToken = default);
}
