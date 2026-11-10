using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using JoyleeBook.Web.Shared.Auth;
using JoyleeBook.Web.Shared.Models.Common;
using MudBlazor;

namespace JoyleeBook.Web.Shared.Http;

/// <summary>Typed HttpClient tới Gateway; tạo trong scope của circuit nên đọc được phiên hiện tại để gắn token.</summary>
public sealed class ApiClient : IApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ISnackbar _snackbar;
    private readonly UserSession _session;
    private readonly IAppLocalizer _text;

    public ApiClient(
        HttpClient httpClient,
        ISnackbar snackbar,
        UserSession session,
        IAppLocalizer text)
    {
        _httpClient = httpClient;
        _snackbar = snackbar;
        _session = session;
        _text = text;
    }
    public async Task<ApiResponse<T>> GetAsync<T>(string url, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync(url, cancellationToken);
            return await ReadResponseAsync<T>(response, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (OperationCanceledException) { return ApiResponse<T>.Fail(_text["Api.Timeout"], 504); }
        catch (HttpRequestException) { return HandleConnectionError<T>(); }
        catch (JsonException) { return ApiResponse<T>.Fail(_text["Api.InvalidResponse"], 502); }
    }

    public async Task<ApiResponse<T>> GetAuthorizedAsync<T>(
        string url,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (await _session.GetAccessTokenAsync(cancellationToken: cancellationToken) is null)
            {
                return ApiResponse<T>.Fail(_text["Api.AuthenticationRequired"], 401);
            }

            using var response = await SendWithAuthorizationAsync(
                () => new HttpRequestMessage(HttpMethod.Get, url),
                cancellationToken);
            return await ReadResponseAsync<T>(response, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (OperationCanceledException) { return ApiResponse<T>.Fail(_text["Api.Timeout"], 504); }
        catch (HttpRequestException) { return HandleConnectionError<T>(); }
        catch (JsonException) { return ApiResponse<T>.Fail(_text["Api.InvalidResponse"], 502); }
    }

    public async Task<ApiResponse<T>> PostAsync<T>(string url, object payload, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await SendWithAuthorizationAsync(
                () => new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(payload) },
                cancellationToken);
            return await ReadResponseAsync<T>(response, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (OperationCanceledException) { return ApiResponse<T>.Fail(_text["Api.Timeout"], 504); }
        catch (HttpRequestException) { return HandleConnectionError<T>(); }
        catch (JsonException) { return ApiResponse<T>.Fail(_text["Api.InvalidResponse"], 502); }
    }

    public async Task<bool> PostInBackgroundAsync(string url, object payload, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await SendWithAuthorizationAsync(
                () => new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(payload) },
                cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            return false;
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
            using var response = await _httpClient.SendAsync(request, cancellationToken);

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
            using var response = await SendWithAuthorizationAsync(
                () => new HttpRequestMessage(HttpMethod.Put, url) { Content = JsonContent.Create(payload) },
                cancellationToken);
            return await ReadResponseAsync<T>(response, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (OperationCanceledException) { return ApiResponse<T>.Fail(_text["Api.Timeout"], 504); }
        catch (HttpRequestException) { return HandleConnectionError<T>(); }
        catch (JsonException) { return ApiResponse<T>.Fail(_text["Api.InvalidResponse"], 502); }
    }

    public async Task<ApiResponse<bool>> PutNoContentAsync(
        string url,
        object payload,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await SendWithAuthorizationAsync(
                () => new HttpRequestMessage(HttpMethod.Put, url) { Content = JsonContent.Create(payload) },
                cancellationToken);
            return response.IsSuccessStatusCode
                ? ApiResponse<bool>.Success(true, (int)response.StatusCode)
                : await ReadErrorAsync<bool>(response, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return HandleConnectionError<bool>();
        }
    }

    public async Task<ApiResponse<T>> PatchAsync<T>(
        string url,
        object? payload = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await SendWithAuthorizationAsync(
                () => new HttpRequestMessage(HttpMethod.Patch, url)
                {
                    Content = payload is null ? null : JsonContent.Create(payload)
                },
                cancellationToken);
            return await ReadResponseAsync<T>(response, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (OperationCanceledException) { return ApiResponse<T>.Fail(_text["Api.Timeout"], 504); }
        catch (HttpRequestException) { return HandleConnectionError<T>(); }
        catch (JsonException) { return ApiResponse<T>.Fail(_text["Api.InvalidResponse"], 502); }
    }

    public async Task<ApiResponse<bool>> DeleteAsync(string url, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await SendWithAuthorizationAsync(
                () => new HttpRequestMessage(HttpMethod.Delete, url),
                cancellationToken);
            return response.IsSuccessStatusCode
                ? ApiResponse<bool>.Success(true, (int)response.StatusCode)
                : await ReadErrorAsync<bool>(response, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return HandleConnectionError<bool>();
        }
    }

    private async Task<HttpResponseMessage> SendWithAuthorizationAsync(
        Func<HttpRequestMessage> createRequest,
        CancellationToken cancellationToken,
        bool retryOnUnauthorized = true)
    {
        var accessToken = await _session.GetAccessTokenAsync(cancellationToken: cancellationToken);
        var response = await SendAsync(createRequest, accessToken, cancellationToken);
        if (!retryOnUnauthorized || accessToken is null || response.StatusCode != HttpStatusCode.Unauthorized)
        {
            return response;
        }

        // Access token có thể vừa bị thu hồi hoặc lệch đồng hồ: làm mới một lần rồi gửi lại.
        var refreshed = await _session.GetAccessTokenAsync(forceRefresh: true, cancellationToken);
        if (refreshed is null || refreshed.Value == accessToken.Value)
        {
            return response;
        }

        response.Dispose();
        return await SendAsync(createRequest, refreshed, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendAsync(
        Func<HttpRequestMessage> createRequest,
        SessionAccessToken? accessToken,
        CancellationToken cancellationToken)
    {
        using var request = createRequest();
        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
        }

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    private async Task<ApiResponse<T>> ReadResponseAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (!response.IsSuccessStatusCode)
        {
            return await ReadErrorAsync<T>(response, cancellationToken);
        }

        // Endpoint không trả nội dung phải gọi qua các method *NoContentAsync.
        var data = await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
        return data is null
            ? ApiResponse<T>.Fail(_text["Api.InvalidResponse"], (int)response.StatusCode)
            : ApiResponse<T>.Success(data, (int)response.StatusCode);
    }

    private async Task<ApiResponse<T>> ReadErrorAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var message = ErrorMessage((int)response.StatusCode);
        string? errorCode = null;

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
            if (document.RootElement.TryGetProperty("errorCode", out var errorCodeElement)
                && errorCodeElement.ValueKind == JsonValueKind.String)
            {
                errorCode = errorCodeElement.GetString();
            }
        }
        catch (JsonException)
        {
            // API không trả JSON theo hợp đồng; giữ thông báo an toàn cho người dùng.
        }

        if ((int)response.StatusCode >= 500)
        {
            _snackbar.Add(_text["Api.ServerBusy"], Severity.Error);
        }

        var failure = ApiResponse<T>.Fail(message, (int)response.StatusCode);
        failure.ErrorCode = errorCode;
        return failure;
    }

    private string ErrorMessage(int statusCode) => statusCode switch
    {
        400 or 422 => _text["Api.ValidationError"],
        401 => _text["Api.AuthenticationRequired"],
        403 => _text["Api.Forbidden"],
        404 => _text["Api.NotFound"],
        409 => _text["Api.Conflict"],
        _ => _text["Api.Unavailable"]
    };

    private ApiResponse<T> HandleConnectionError<T>()
    {
        var message = _text["Api.ConnectionError"];
        _snackbar.Add(message, Severity.Error);
        return ApiResponse<T>.Fail(message, 503);
    }

    public async Task<ApiResponse<ApiFile>> PostForFileAsync(string url, object payload, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await SendWithAuthorizationAsync(
                () => new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(payload) },
                cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return await ReadErrorAsync<ApiFile>(response, cancellationToken);
            }

            var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
            var disposition = response.Content.Headers.ContentDisposition;
            var fileName = (disposition?.FileNameStar ?? disposition?.FileName)?.Trim('"');
            return ApiResponse<ApiFile>.Success(
                new ApiFile(bytes, contentType, string.IsNullOrWhiteSpace(fileName) ? "download" : fileName),
                (int)response.StatusCode);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (OperationCanceledException) { return ApiResponse<ApiFile>.Fail(_text["Api.Timeout"], 504); }
        catch (HttpRequestException) { return HandleConnectionError<ApiFile>(); }
    }

    public async Task<ApiResponse<T>> PostMultipartAsync<T>(string url, MultipartFormDataContent content, CancellationToken cancellationToken = default)
    {
       try
    {
        // Multipart content chỉ đọc được một lần nên không gửi lại sau khi làm mới token.
        using var response = await SendWithAuthorizationAsync(
            () => new HttpRequestMessage(HttpMethod.Post, url) { Content = content },
            cancellationToken,
            retryOnUnauthorized: false);
        return await ReadResponseAsync<T>(response, cancellationToken);
    }
    catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
    {
        return HandleConnectionError<T>();
    }
    }

    public async Task<ApiResponse<T>> PutMultipartAsync<T>(string url, MultipartFormDataContent content, CancellationToken cancellationToken = default)
    {
        try
        {
            // Multipart content chỉ đọc được một lần nên không gửi lại sau khi làm mới token.
            using var response = await SendWithAuthorizationAsync(
                () => new HttpRequestMessage(HttpMethod.Put, url) { Content = content },
                cancellationToken,
                retryOnUnauthorized: false);
            return await ReadResponseAsync<T>(response, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return HandleConnectionError<T>();
        }
    }
}
