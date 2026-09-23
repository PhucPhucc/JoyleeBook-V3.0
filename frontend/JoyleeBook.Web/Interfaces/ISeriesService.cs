using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Models.Series;

namespace JoyleeBook.Web.Interfaces;

public interface ISeriesService
{
    Task<ApiResponse<List<SeriesResponse>>> GetAllAsync();
    Task<ApiResponse<SeriesResponse>> GetByIdAsync(Guid id);
    Task<ApiResponse<SeriesResponse>> CreateAsync(CreateSeriesRequest request);
    Task<ApiResponse<SeriesResponse>> UpdateAsync(Guid id, UpdateSeriesRequest request);
    Task<ApiResponse<bool>> DeleteAsync(Guid id);
}
