using JoyleeBook.SeriesService.Api.Common;
using JoyleeBook.SeriesService.Api.DTOs.Requests;
using JoyleeBook.SeriesService.Api.DTOs.Responses;

namespace JoyleeBook.SeriesService.Api.Services.Interfaces;

public interface ISeriesService
{
    Task<Result<IReadOnlyList<SeriesResponse>>> GetAllAsync(bool includeUnpublished, CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<SeriesResponse>>> GetByAuthorIdAsync(
        Guid authorId,
        SeriesViewer viewer,
        CancellationToken cancellationToken);
    Task<Result<SeriesResponse>> GetVisibleByIdAsync(
        Guid id,
        Guid? currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken);
    Task<Result<SimilarSeriesListResponse>> GetSimilarAsync(
        Guid id,
        int limit,
        Guid? currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken);
    Task<Result<SemanticSearchResponse>> SemanticSearchAsync(
        string? query,
        int limit,
        Guid? genreId,
        CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<SeriesResponse>>> GetPublishedByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken);
    Task<Result<SeriesResponse>> GetMySeriesDetailAsync(
        Guid id,
        Guid authorId,
        SeriesViewer viewer,
        CancellationToken cancellationToken);
    Task<Result<SeriesResponse>> CreateAsync(CreateSeriesRequest request, Guid authorId, CancellationToken cancellationToken);
    Task<Result<SeriesResponse>> UpdateAsync(
        Guid id,
        UpdateSeriesRequest request,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken);
    Task<Result> DeleteAsync(
        Guid id,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken);
    Task<Result> HideForViolationAsync(Guid id, CancellationToken cancellationToken);
    Task<Result<SeriesStatisticsResponse>> GetStatisticsAsync(string? period, CancellationToken cancellationToken);
}

// Người gọi đã được Gateway xác minh; dùng để chuyển tiếp danh tính khi gọi Chapters API.
public sealed record SeriesViewer(Guid UserId, string Role);
