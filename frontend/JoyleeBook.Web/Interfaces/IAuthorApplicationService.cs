using JoyleeBook.Web.Models.AuthorApplication;
using JoyleeBook.Web.Models.Common;

namespace JoyleeBook.Web.Interfaces;

public interface IAuthorApplicationService
{
    /// <summary>Phát ra sau khi một đơn được duyệt hoặc từ chối để cập nhật số đơn chờ.</summary>
    event Action? Changed;

    Task<ApiResponse<List<AuthorApplicationResponse>>> GetAllAsync(
        string? status,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<PendingCountResponse>> GetPendingCountAsync(CancellationToken cancellationToken = default);

    Task<ApiResponse<AuthorApplicationResponse>> ApproveAsync(
        Guid id,
        ReviewAuthorApplicationRequest request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AuthorApplicationResponse>> RejectAsync(
        Guid id,
        ReviewAuthorApplicationRequest request,
        CancellationToken cancellationToken = default);
}
