using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using JoyleeBook.Web.Interfaces;
using JoyleeBook.Web.Models.Common;
using MudBlazor;

namespace JoyleeBook.Web.Services.Common;

public sealed class ApiClient(
    HttpClient httpClient,
    ISnackbar snackbar,
    IAuthSessionStore sessionStore,
    IAppLocalizer text) : IApiClient
{
    public async Task<ApiResponse<T>> GetAsync<T>(string url, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await httpClient.GetAsync(url, cancellationToken);
            return await ReadResponseAsync<T>(response, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (OperationCanceledException) { return ApiResponse<T>.Fail(text["Api.Timeout"], 504); }
        catch (HttpRequestException) { return HandleConnectionError<T>(); }
        catch (JsonException) { return ApiResponse<T>.Fail(text["Api.InvalidResponse"], 502); }
    }

    public async Task<ApiResponse<T>> GetAuthorizedAsync<T>(
        string url,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var session = await sessionStore.GetAsync(cancellationToken);
            if (session is null || session.ExpiresAtUtc <= DateTimeOffset.UtcNow)
            {
                return ApiResponse<T>.Fail(text["Api.AuthenticationRequired"], 401);
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
            using var response = await httpClient.SendAsync(request, cancellationToken);
            return await ReadResponseAsync<T>(response, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (OperationCanceledException) { return ApiResponse<T>.Fail(text["Api.Timeout"], 504); }
        catch (HttpRequestException) { return HandleConnectionError<T>(); }
        catch (JsonException) { return ApiResponse<T>.Fail(text["Api.InvalidResponse"], 502); }
    }

    public async Task<ApiResponse<T>> PostAsync<T>(string url, object payload, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            await AttachAuthorizationHeaderAsync(request, cancellationToken);
            request.Content = JsonContent.Create(payload);
            using var response = await httpClient.SendAsync(request, cancellationToken);
            return await ReadResponseAsync<T>(response, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (OperationCanceledException) { return ApiResponse<T>.Fail("Máy chủ phản hồi quá lâu. Vui lòng thử lại.", 504); }
        catch (HttpRequestException) { return HandleConnectionError<T>(); }
        catch (JsonException)
        {
            if (typeof(T) == typeof(bool))
            {
                return ApiResponse<T>.Success((T)(object)true, 200);
            }
            return ApiResponse<T>.Fail("Phản hồi từ máy chủ không hợp lệ.", 502);
        }
    }

    public async Task<ApiResponse<bool>> PostNoContentAsync(
        string url,
        string bearerToken,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
            using var response = await httpClient.SendAsync(request, cancellationToken);

            return response.IsSuccessStatusCode
                ? ApiResponse<bool>.Success(true, (int)response.StatusCode)
                : await ReadErrorAsync<bool>(response, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return HandleConnectionError<bool>();
        }
    }

    public async Task<ApiResponse<T>> PutAsync<T>(string url, object payload, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Put, url);
            await AttachAuthorizationHeaderAsync(request, cancellationToken);
            request.Content = JsonContent.Create(payload);
            using var response = await httpClient.SendAsync(request, cancellationToken);
            return await ReadResponseAsync<T>(response, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (OperationCanceledException) { return ApiResponse<T>.Fail("Máy chủ phản hồi quá lâu. Vui lòng thử lại.", 504); }
        catch (HttpRequestException) { return HandleConnectionError<T>(); }
        catch (JsonException)
        {
            if (typeof(T) == typeof(bool))
            {
                return ApiResponse<T>.Success((T)(object)true, 200);
            }
            return ApiResponse<T>.Fail("Phản hồi từ máy chủ không hợp lệ.", 502);
        }
    }

    public async Task<ApiResponse<bool>> PutNoContentAsync(
        string url,
        object payload,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Put, url);
            await AttachAuthorizationHeaderAsync(request, cancellationToken);
            request.Content = JsonContent.Create(payload);
            using var response = await httpClient.SendAsync(request, cancellationToken);
            return response.IsSuccessStatusCode
                ? ApiResponse<bool>.Success(true, (int)response.StatusCode)
                : await ReadErrorAsync<bool>(response, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return HandleConnectionError<bool>();
        }
    }

    public async Task<ApiResponse<bool>> DeleteAsync(string url, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Delete, url);
            await AttachAuthorizationHeaderAsync(request, cancellationToken);
            using var response = await httpClient.SendAsync(request, cancellationToken);
            return response.IsSuccessStatusCode
                ? ApiResponse<bool>.Success(true, (int)response.StatusCode)
                : await ReadErrorAsync<bool>(response, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return HandleConnectionError<bool>();
        }
    }

    private async Task AttachAuthorizationHeaderAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var session = await sessionStore.GetAsync(cancellationToken);
        if (session is not null && session.ExpiresAtUtc > DateTimeOffset.UtcNow)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        }
    }

    private async Task<ApiResponse<T>> ReadResponseAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (!response.IsSuccessStatusCode)
        {
            return await ReadErrorAsync<T>(response, cancellationToken);
        }

        if (response.StatusCode == HttpStatusCode.NoContent || response.Content.Headers.ContentLength == 0)
        {
            if (typeof(T) == typeof(bool))
            {
                return ApiResponse<T>.Success((T)(object)true, (int)response.StatusCode);
            }

            return ApiResponse<T>.Success(default!, (int)response.StatusCode);
        }

        try
        {
            var data = await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
            if (data is null)
            {
                if (typeof(T) == typeof(bool))
                {
                    return ApiResponse<T>.Success((T)(object)true, (int)response.StatusCode);
                }

                return ApiResponse<T>.Fail("Phản hồi từ máy chủ không hợp lệ.", (int)response.StatusCode);
            }

            return ApiResponse<T>.Success(data, (int)response.StatusCode);
        }
        catch (JsonException)
        {
            if (typeof(T) == typeof(bool))
            {
                return ApiResponse<T>.Success((T)(object)true, (int)response.StatusCode);
            }

            return ApiResponse<T>.Fail("Phản hồi từ máy chủ không hợp lệ.", (int)response.StatusCode);
        }
    }

    private async Task<ApiResponse<T>> ReadErrorAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var message = ErrorMessage((int)response.StatusCode);

        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            if ((int)response.StatusCode < 500 && document.RootElement.TryGetProperty("detail", out var detail)
                && detail.ValueKind == JsonValueKind.String)
                message = detail.GetString() ?? message;
            if (document.RootElement.TryGetProperty("message", out var messageElement))
            {
                message = messageElement.GetString() ?? message;
            }
        }
        catch (JsonException)
        {
            // API không trả JSON theo hợp đồng; giữ thông báo an toàn cho người dùng.
        }

        if ((int)response.StatusCode >= 500)
        {
            snackbar.Add(text["Api.ServerBusy"], Severity.Error);
        }

        return ApiResponse<T>.Fail(message, (int)response.StatusCode);
    }

    private string ErrorMessage(int statusCode) => statusCode switch
    {
        400 or 422 => text["Api.ValidationError"],
        401 => text["Api.AuthenticationRequired"],
        403 => text["Api.Forbidden"],
        404 => text["Api.NotFound"],
        409 => text["Api.Conflict"],
        _ => text["Api.Unavailable"]
    };

    private ApiResponse<T> HandleConnectionError<T>()
    {
        var message = text["Api.ConnectionError"];
        snackbar.Add(message, Severity.Error);
        return ApiResponse<T>.Fail(message, 503);
    }

    public async Task<ApiResponse<T>> PostMultipartAsync<T>(string url, MultipartFormDataContent content, CancellationToken cancellationToken = default)
    {
       try
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        await AttachAuthorizationHeaderAsync(request, cancellationToken);
        request.Content = content;
        using var response = await httpClient.SendAsync(request, cancellationToken);
        return await ReadResponseAsync<T>(response, cancellationToken);
    }
    catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
    {
        return HandleConnectionError<T>();
    }
    }
}
