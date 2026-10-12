using AutoMapper;
using JoyleeBook.SeriesService.Api.Common;
using JoyleeBook.SeriesService.Api.DTOs.Requests;
using JoyleeBook.SeriesService.Api.DTOs.Responses;
using JoyleeBook.SeriesService.Api.Entities;
using JoyleeBook.SeriesService.Api.Repositories.Interfaces;
using JoyleeBook.SeriesService.Api.Services.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.SeriesService.Api.Services;

public class GenreService : IGenreService
{
    private readonly IGenreRepository _genreRepository;
    private readonly IMapper _mapper;
    private readonly ILogger<GenreService> _logger;

    public GenreService(
        IGenreRepository genreRepository,
        IMapper mapper,
        ILogger<GenreService> logger)
    {
        _genreRepository = genreRepository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<GenreResponse>>> GetAllAsync(CancellationToken cancellationToken)
    {
        var list = await _genreRepository.GetAllAsync(cancellationToken);
        var result = _mapper.Map<IReadOnlyList<GenreResponse>>(list);
        return Result<IReadOnlyList<GenreResponse>>.Success(result);
    }

    public async Task<Result<GenreResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var genre = await _genreRepository.GetByIdAsync(id, cancellationToken);
        if (genre is null)
        {
            return Result<GenreResponse>.Failure(
                Error.NotFound("GENRE_NOT_FOUND", $"Không tìm thấy thể loại với Id '{id}'."));
        }

        return Result<GenreResponse>.Success(_mapper.Map<GenreResponse>(genre));
    }

    public async Task<Result<GenreResponse>> CreateAsync(CreateGenreRequest request, CancellationToken cancellationToken)
    {
        var trimmedName = request.Name.Trim();

        if (await _genreRepository.ExistsByNameAsync(trimmedName, null, cancellationToken))
        {
            return Result<GenreResponse>.Failure(
                Error.Conflict("GENRE_NAME_EXISTS", $"Thể loại có tên '{trimmedName}' đã tồn tại."));
        }

        var genre = _mapper.Map<Genre>(request);
        genre.Name = trimmedName;

        try
        {
            await _genreRepository.CreateAsync(genre, cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            _logger.LogWarning("Tên thể loại đã tồn tại khi tạo đồng thời: {Name}", trimmedName);
            return Result<GenreResponse>.Failure(GenreNameExists(trimmedName));
        }

        _logger.LogInformation("Tạo Thể loại thành công: {GenreId} - {Name}", genre.Id, genre.Name);

        return Result<GenreResponse>.Success(_mapper.Map<GenreResponse>(genre));
    }

    public async Task<Result<GenreResponse>> UpdateAsync(Guid id, UpdateGenreRequest request, CancellationToken cancellationToken)
    {
        var genre = await _genreRepository.GetByIdAsync(id, cancellationToken);
        if (genre is null)
        {
            return Result<GenreResponse>.Failure(
                Error.NotFound("GENRE_NOT_FOUND", $"Không tìm thấy thể loại với Id '{id}'."));
        }

        var trimmedName = request.Name.Trim();

        if (await _genreRepository.ExistsByNameAsync(trimmedName, id, cancellationToken))
        {
            return Result<GenreResponse>.Failure(
                Error.Conflict("GENRE_NAME_EXISTS", $"Thể loại có tên '{trimmedName}' đã tồn tại."));
        }

        _mapper.Map(request, genre);
        genre.Name = trimmedName;

        try
        {
            await _genreRepository.UpdateAsync(genre, cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            _logger.LogWarning("Tên thể loại đã tồn tại khi cập nhật đồng thời: {Name}", trimmedName);
            return Result<GenreResponse>.Failure(GenreNameExists(trimmedName));
        }

        _logger.LogInformation("Cập nhật Thể loại thành công: {GenreId} - {Name}", id, genre.Name);

        return Result<GenreResponse>.Success(_mapper.Map<GenreResponse>(genre));
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var genre = await _genreRepository.GetByIdAsync(id, cancellationToken);
        if (genre is null)
        {
            return Result.Failure(
                Error.NotFound("GENRE_NOT_FOUND", $"Không tìm thấy thể loại với Id '{id}'."));
        }

        await _genreRepository.DeleteAsync(genre, cancellationToken);
        _logger.LogInformation("Xóa Thể loại (soft delete) thành công: {GenreId}", id);

        return Result.Success();
    }

    private static Error GenreNameExists(string name) =>
        Error.Conflict("GENRE_NAME_EXISTS", $"Thể loại có tên '{name}' đã tồn tại.");

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };
}
