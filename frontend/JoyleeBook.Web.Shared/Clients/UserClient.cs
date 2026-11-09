using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.User;
using JoyleeBook.Web.Shared.Http;

namespace JoyleeBook.Web.Shared.Clients;

public sealed class UserClient : IUserClient
{
    private readonly IApiClient _apiClient;

    public UserClient(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public Task<ApiResponse<UserStatsResponse>> GetStatsAsync(CancellationToken cancellationToken = default) =>
        _apiClient.GetAuthorizedAsync<UserStatsResponse>("/api/users/stats", cancellationToken);

    private static readonly HashSet<string> SortableFields = ["Username", "Role", "IsActive", "CreatedAtUtc"];

    public Task<ApiResponse<ODataPage<UserResponse>>> QueryAsync(
        UserQuery query,
        CancellationToken cancellationToken = default)
    {
        var filters = new List<string>();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            filters.Add($"contains(tolower(Username),'{ODataLiteral(query.Search.Trim().ToLowerInvariant())}')");
        }

        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            filters.Add($"Role eq '{ODataLiteral(query.Role)}'");
        }

        if (query.IsActive is { } isActive)
        {
            filters.Add($"IsActive eq {(isActive ? "true" : "false")}");
        }

        var options = new List<string> { "$count=true", $"$top={Math.Max(query.Top, 0)}" };
        if (query.Skip > 0)
        {
            options.Add($"$skip={query.Skip}");
        }

        if (filters.Count > 0)
        {
            options.Add("$filter=" + Uri.EscapeDataString(string.Join(" and ", filters)));
        }

        if (query.OrderBy is not null && SortableFields.Contains(query.OrderBy))
        {
            options.Add("$orderby=" + Uri.EscapeDataString(query.Descending ? $"{query.OrderBy} desc" : query.OrderBy));
        }

        return _apiClient.GetAuthorizedAsync<ODataPage<UserResponse>>(
            "/api/users/odata/Users?" + string.Join('&', options),
            cancellationToken);
    }

    // OData string literals escape a single quote by doubling it.
    private static string ODataLiteral(string value) => value.Replace("'", "''");

    public Task<ApiResponse<UserResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _apiClient.GetAuthorizedAsync<UserResponse>($"/api/users/{id}", cancellationToken);

    public Task<ApiResponse<IReadOnlyList<UserSummaryResponse>>> LookupAsync(IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        var query = string.Join("&", ids.Where(id => id != Guid.Empty).Distinct().Select(id => $"ids={id}"));
        return string.IsNullOrEmpty(query)
            ? Task.FromResult(ApiResponse<IReadOnlyList<UserSummaryResponse>>.Success([]))
            : _apiClient.GetAuthorizedAsync<IReadOnlyList<UserSummaryResponse>>($"/api/users/lookup?{query}", cancellationToken);
    }

    public Task<ApiResponse<UserResponse>> CreateAsync(
        CreateUserRequest request,
        CancellationToken cancellationToken = default) =>
        _apiClient.PostAsync<UserResponse>("/api/users", request, cancellationToken);

    public Task<ApiResponse<UserResponse>> UpdateAsync(
        Guid id,
        UpdateUserRequest request,
        CancellationToken cancellationToken = default) =>
        _apiClient.PutAsync<UserResponse>($"/api/users/{id}", request, cancellationToken);

    public Task<ApiResponse<UserResponse>> SetStatusAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default) =>
        _apiClient.PutAsync<UserResponse>(
            $"/api/users/{id}/status",
            new UpdateUserStatusRequest(isActive),
            cancellationToken);

    public Task<ApiResponse<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        _apiClient.DeleteAsync($"/api/users/{id}", cancellationToken);
}
