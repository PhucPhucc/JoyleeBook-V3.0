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

    public async Task<ApiResponse<T>> GetAsync<T>(string url)
    {
        try
        {
            var response = await _httpClient.GetAsync(url);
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

    public async Task<ApiResponse<T>> PostAsync<T>(string url, object payload)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync(url, payload);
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
            var response = await _httpClient.PutAsJsonAsync(url, payload);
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
            var response = await _httpClient.DeleteAsync(url);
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

    private async Task<ApiResponse<T>> HandleErrorResponse<T>(HttpResponseMessage response)
    {
        // Try to read error message from response body if possible, otherwise use reason phrase
        string errorMessage = response.ReasonPhrase ?? "Unknown error occurred";
        try
        {
            var content = await response.Content.ReadAsStringAsync();
            if (!string.IsNullOrWhiteSpace(content))
            {
                errorMessage = content; // Can be parsed further if API returns standard error format
            }
        }
        catch { }

        _snackbar.Add($"Lỗi [{(int)response.StatusCode}]: Cú pháp hoặc Server từ chối.", Severity.Error);
        return ApiResponse<T>.Fail(errorMessage, (int)response.StatusCode);
    }

    private ApiResponse<T> HandleException<T>(Exception ex)
    {
        Console.WriteLine($"API Client Error: {ex}");
        _snackbar.Add("Lỗi kết nối tới Server. Vui lòng kiểm tra lại mạng hoặc thử lại sau.", Severity.Error);
        return ApiResponse<T>.Fail(ex.Message, 500);
    }
}
