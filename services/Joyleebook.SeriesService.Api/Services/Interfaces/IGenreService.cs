using JoyleeBook.SeriesService.Api.Common;
using JoyleeBook.SeriesService.Api.DTOs.Requests;
using JoyleeBook.SeriesService.Api.DTOs.Responses;

namespace JoyleeBook.SeriesService.Api.Services.Interfaces;

public interface IGenreService
{
    Task<Result<IReadOnlyList<GenreResponse>>> GetAllAsync(CancellationToken cancellationToken);
    Task<Result<GenreResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Result<GenreResponse>> CreateAsync(CreateGenreRequest request, CancellationToken cancellationToken);
    Task<Result<GenreResponse>> UpdateAsync(Guid id, UpdateGenreRequest request, CancellationToken cancellationToken);
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
