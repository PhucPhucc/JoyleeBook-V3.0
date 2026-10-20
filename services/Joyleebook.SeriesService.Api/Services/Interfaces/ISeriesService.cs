using JoyleeBook.SeriesService.Api.Common;
using JoyleeBook.SeriesService.Api.DTOs.Requests;
using JoyleeBook.SeriesService.Api.DTOs.Responses;

namespace JoyleeBook.SeriesService.Api.Services.Interfaces;

public interface ISeriesService
{
    Task<Result<IReadOnlyList<SeriesResponse>>> GetAllAsync(bool includeUnpublished, CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<SeriesResponse>>> GetByAuthorIdAsync(Guid authorId, CancellationToken cancellationToken);
    Task<Result<SeriesResponse>> GetVisibleByIdAsync(
        Guid id,
        Guid? currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken);
    Task<Result<SeriesResponse>> GetMySeriesDetailAsync(Guid id, Guid authorId, CancellationToken cancellationToken);
    Task<Result<SeriesResponse>> CreateAsync(CreateSeriesRequest request, CancellationToken cancellationToken);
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
    Task<Result<SeriesStatisticsResponse>> GetStatisticsAsync(string? period, CancellationToken cancellationToken);
}
