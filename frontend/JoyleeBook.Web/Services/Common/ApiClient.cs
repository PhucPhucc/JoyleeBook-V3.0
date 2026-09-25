using System.Net.Http.Json;
using JoyleeBook.Web.Models.Common;
using MudBlazor;

namespace JoyleeBook.Web.Services.Common;

public class ApiClient : IApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ISnackbar _snackbar;

    public ApiClient(HttpClient httpClient, ISnackbar snackbar)
    {
        _httpClient = httpClient;
        _snackbar = snackbar;
    }

    public async Task<ApiResponse<T>> GetAsync<T>(string url, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync(url, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
                return data is null
                    ? ApiResponse<T>.Fail("Phản hồi không có dữ liệu hợp lệ.", 502)
                    : ApiResponse<T>.Success(data, (int)response.StatusCode);
            }
            // GET pages render a single contextual error state, including an expected 404.
            return ApiResponse<T>.Fail(ErrorMessage((int)response.StatusCode), (int)response.StatusCode);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (OperationCanceledException) { return ApiResponse<T>.Fail("Máy chủ phản hồi quá lâu. Vui lòng thử lại.", 504); }
        catch (HttpRequestException) { return ApiResponse<T>.Fail("Không kết nối được máy chủ. Vui lòng thử lại.", 503); }
        catch (System.Text.Json.JsonException) { return ApiResponse<T>.Fail("Phản hồi từ máy chủ không hợp lệ.", 502); }
    }

    public async Task<ApiResponse<T>> PostAsync<T>(string url, object payload)
    {
        try
        {
            using var response = await _httpClient.PostAsJsonAsync(url, payload);
            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<T>();
                return ApiResponse<T>.Success(data!, (int)response.StatusCode);
            }

            return await HandleErrorResponse<T>(response);
        }
        catch (Exception ex)
        {
            return HandleException<T>(ex);
        }
    }

    public async Task<ApiResponse<T>> PutAsync<T>(string url, object payload)
    {
        try
        {
            using var response = await _httpClient.PutAsJsonAsync(url, payload);
            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<T>();
                return ApiResponse<T>.Success(data!, (int)response.StatusCode);
            }

            return await HandleErrorResponse<T>(response);
        }
        catch (Exception ex)
        {
            return HandleException<T>(ex);
        }
    }

    public async Task<ApiResponse<bool>> DeleteAsync(string url)
    {
        try
        {
            using var response = await _httpClient.DeleteAsync(url);
            if (response.IsSuccessStatusCode)
            {
                return ApiResponse<bool>.Success(true, (int)response.StatusCode);
            }

            var errorResponse = await HandleErrorResponse<bool>(response);
            errorResponse.Data = false;
            return errorResponse;
        }
        catch (Exception ex)
        {
            var errorResponse = HandleException<bool>(ex);
            errorResponse.Data = false;
            return errorResponse;
        }
    }

    private static string ErrorMessage(int statusCode) => statusCode switch
    {
        400 or 422 => "Dữ liệu chưa hợp lệ. Vui lòng kiểm tra lại thông tin.",
        401 => "Bạn cần đăng nhập để thực hiện thao tác này.",
        403 => "Bạn không có quyền truy cập dữ liệu này.",
        404 => "Dữ liệu không tồn tại hoặc đã được xóa.",
        409 => "Dữ liệu đã thay đổi. Vui lòng tải lại và thử lại.",
        _ => "Máy chủ tạm thời không sẵn sàng. Vui lòng thử lại."
    };

    private Task<ApiResponse<T>> HandleErrorResponse<T>(HttpResponseMessage response)
    {
        var message = ErrorMessage((int)response.StatusCode);
        _snackbar.Add(message, Severity.Error);
        return Task.FromResult(ApiResponse<T>.Fail(message, (int)response.StatusCode));
    }

    private ApiResponse<T> HandleException<T>(Exception ex)
    {
        const string message = "Không thể hoàn tất yêu cầu. Vui lòng thử lại.";
        _snackbar.Add(message, Severity.Error);
        return ApiResponse<T>.Fail(message, 503);
    }
}
