using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Models.Series;

namespace JoyleeBook.Web.Interfaces;

public interface ISeriesService
{
    Task<ApiResponse<List<SeriesResponse>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ApiResponse<SeriesResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResponse<SeriesResponse>> CreateAsync(CreateSeriesRequest request);
    Task<ApiResponse<SeriesResponse>> UpdateAsync(Guid id, UpdateSeriesRequest request);
    Task<ApiResponse<bool>> DeleteAsync(Guid id);
}
