using Microsoft.AspNetCore.Components.Forms;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Series;

namespace JoyleeBook.Web.Shared.Clients.Interfaces;

public interface ISeriesClient
{
    Task<ApiResponse<List<SeriesResponse>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ApiResponse<List<SeriesResponse>>> GetAllManagedAsync(CancellationToken cancellationToken = default);
    Task<ApiResponse<List<SeriesResponse>>> GetMySeriesAsync(Guid authorId, CancellationToken cancellationToken = default);
    Task<ApiResponse<SeriesResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    /// <summary>Gợi ý truyện tương tự theo vector, tự fallback theo thể loại (US-64).</summary>
    Task<ApiResponse<SimilarSeriesListResponse>> GetSimilarAsync(Guid id, int limit = 6, CancellationToken cancellationToken = default);
    /// <summary>Tìm truyện bằng câu mô tả tự nhiên (US-65).</summary>
    Task<ApiResponse<SemanticSearchResponse>> SemanticSearchAsync(string query, int limit = 12, Guid? genreId = null, CancellationToken cancellationToken = default);
    /// <summary>Tra cứu nhiều Series đã xuất bản theo Id (tối đa giới hạn của Series API); Id không tồn tại bị bỏ qua.</summary>
    Task<ApiResponse<List<SeriesResponse>>> LookupPublishedAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
    Task<ApiResponse<SeriesResponse>> GetManagedByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResponse<SeriesResponse>> GetMySeriesDetailAsync(Guid id, Guid authorId, CancellationToken cancellationToken = default);
    Task<ApiResponse<SeriesResponse>> CreateAsync(CreateSeriesRequest request, IBrowserFile? coverFile = null, CancellationToken cancellationToken = default);
    Task<ApiResponse<SeriesResponse>> UpdateAsync(Guid id, UpdateSeriesRequest request, IBrowserFile? coverFile = null, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> DeleteAsync(Guid id);
}
