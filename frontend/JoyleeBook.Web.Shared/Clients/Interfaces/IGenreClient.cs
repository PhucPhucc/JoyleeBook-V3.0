using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Genre;

namespace JoyleeBook.Web.Shared.Clients.Interfaces;

public interface IGenreClient
{
    Task<ApiResponse<List<GenreResponse>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ApiResponse<GenreResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResponse<GenreResponse>> CreateAsync(CreateGenreRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<GenreResponse>> UpdateAsync(Guid id, UpdateGenreRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
