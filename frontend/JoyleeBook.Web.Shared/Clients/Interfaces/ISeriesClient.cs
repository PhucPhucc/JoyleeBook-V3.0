using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Series;

namespace JoyleeBook.Web.Shared.Clients.Interfaces;

public interface ISeriesClient
{
    Task<ApiResponse<List<SeriesResponse>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ApiResponse<List<SeriesResponse>>> GetAllManagedAsync(CancellationToken cancellationToken = default);
    Task<ApiResponse<List<SeriesResponse>>> GetMySeriesAsync(Guid authorId, CancellationToken cancellationToken = default);
    Task<ApiResponse<SeriesResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResponse<SeriesResponse>> GetManagedByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResponse<SeriesResponse>> GetMySeriesDetailAsync(Guid id, Guid authorId, CancellationToken cancellationToken = default);
    Task<ApiResponse<SeriesResponse>> CreateAsync(CreateSeriesRequest request);
    Task<ApiResponse<SeriesResponse>> UpdateAsync(Guid id, UpdateSeriesRequest request);
    Task<ApiResponse<bool>> DeleteAsync(Guid id);
}
