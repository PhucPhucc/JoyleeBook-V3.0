using AutoMapper;
using JoyleeBook.SeriesService.Api.Common;
using JoyleeBook.SeriesService.Api.DTOs.Requests;
using JoyleeBook.SeriesService.Api.DTOs.Responses;
using JoyleeBook.SeriesService.Api.Repositories.Interfaces;
using JoyleeBook.SeriesService.Api.Services.Interfaces;
using Joyleebook.SeriesService.Api.Entities;
using JoyleeBook.SeriesService.Api.Entities;

namespace JoyleeBook.SeriesService.Api.Services;

public class SeriesService : ISeriesService
{
    private readonly ISeriesRepository _seriesRepository;
    private readonly IGenreRepository _genreRepository;
    private readonly IMapper _mapper;
    private readonly ILogger<SeriesService> _logger;

    public SeriesService(
        ISeriesRepository seriesRepository,
        IGenreRepository genreRepository,
        IMapper mapper,
        ILogger<SeriesService> logger)
    {
        _seriesRepository = seriesRepository;
        _genreRepository = genreRepository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<SeriesResponse>>> GetAllAsync(
        bool includeUnpublished,
        CancellationToken cancellationToken)
    {
        var list = await _seriesRepository.GetAllAsync(!includeUnpublished, cancellationToken);
        var result = _mapper.Map<IReadOnlyList<SeriesResponse>>(list);
        return Result<IReadOnlyList<SeriesResponse>>.Success(result);
    }

    public async Task<Result<IReadOnlyList<SeriesResponse>>> GetByAuthorIdAsync(Guid authorId, CancellationToken cancellationToken)
    {
        var list = await _seriesRepository.GetByAuthorIdAsync(authorId, cancellationToken);
        var result = _mapper.Map<IReadOnlyList<SeriesResponse>>(list);
        return Result<IReadOnlyList<SeriesResponse>>.Success(result);
    }

    public async Task<Result<SeriesResponse>> GetVisibleByIdAsync(
        Guid id,
        Guid? currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken)
    {
        var series = await _seriesRepository.GetByIdAsync(id, cancellationToken);

        if (series is null)
        {
            return Result<SeriesResponse>.Failure(
                Error.NotFound("SERIES_NOT_FOUND", $"Không tìm thấy Series với Id '{id}'."));
        }

        if (!series.IsPublish && !canManageAll && series.AuthorId != currentUserId)
        {
            return Result<SeriesResponse>.Failure(
                Error.NotFound("SERIES_NOT_FOUND", $"Không tìm thấy Series với Id '{id}'."));
        }

        return Result<SeriesResponse>.Success(_mapper.Map<SeriesResponse>(series));
    }

    public async Task<Result<SeriesResponse>> GetMySeriesDetailAsync(Guid id, Guid authorId, CancellationToken cancellationToken)
    {
        var series = await _seriesRepository.GetByIdAsync(id, cancellationToken);

        if (series is null)
        {
            return Result<SeriesResponse>.Failure(
                Error.NotFound("SERIES_NOT_FOUND", $"Không tìm thấy Series với Id '{id}'."));
        }

        if (series.AuthorId != authorId)
        {
            return Result<SeriesResponse>.Failure(
                Error.Forbidden("SERIES_FORBIDDEN", "Bạn không có quyền truy cập Series này."));
        }

        return Result<SeriesResponse>.Success(_mapper.Map<SeriesResponse>(series));
    }

    public async Task<Result<SeriesResponse>> CreateAsync(CreateSeriesRequest request, CancellationToken cancellationToken)
    {
        if (request.GenreIds is { Count: > 0 })
        {
            var validGenreIds = await _genreRepository.GetExistingIdsAsync(request.GenreIds, cancellationToken);
            if (validGenreIds.Count != request.GenreIds.Distinct().Count())
            {
                return Result<SeriesResponse>.Failure(
                    Error.Validation("INVALID_GENRES", "Một hoặc nhiều thể loại không tồn tại hoặc đã bị xóa."));
            }
        }

        var series = _mapper.Map<Series>(request);

        if (request.GenreIds is { Count: > 0 })
        {
            series.SeriesGenres = request.GenreIds.Distinct()
                .Select(gid => new SeriesGenre { SeriesId = series.Id, GenreId = gid })
                .ToList();
        }

        await _seriesRepository.CreateAsync(series, cancellationToken);

        _logger.LogInformation("Tạo Series thành công: {SeriesId} - {Title}", series.Id, series.Title);

        var created = await _seriesRepository.GetByIdAsync(series.Id, cancellationToken);
        return Result<SeriesResponse>.Success(_mapper.Map<SeriesResponse>(created ?? series));
    }

    public async Task<Result<SeriesResponse>> UpdateAsync(
        Guid id,
        UpdateSeriesRequest request,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken)
    {
        var series = await _seriesRepository.GetByIdAsync(id, cancellationToken);

        if (series is null)
        {
            return Result<SeriesResponse>.Failure(
                Error.NotFound("SERIES_NOT_FOUND", $"Không tìm thấy Series với Id '{id}'."));
        }

        if (!canManageAll && series.AuthorId != currentUserId)
        {
            return Result<SeriesResponse>.Failure(
                Error.Forbidden("SERIES_FORBIDDEN", "Bạn không có quyền chỉnh sửa Series này."));
        }

        if (request.GenreIds is { Count: > 0 })
        {
            var validGenreIds = await _genreRepository.GetExistingIdsAsync(request.GenreIds, cancellationToken);
            if (validGenreIds.Count != request.GenreIds.Distinct().Count())
            {
                return Result<SeriesResponse>.Failure(
                    Error.Validation("INVALID_GENRES", "Một hoặc nhiều thể loại không tồn tại hoặc đã bị xóa."));
            }
        }

        _mapper.Map(request, series);

        await _seriesRepository.UpdateAsync(series, request.GenreIds, cancellationToken);

        _logger.LogInformation("Cập nhật Series thành công: {SeriesId}", id);

        var updated = await _seriesRepository.GetByIdAsync(id, cancellationToken);
        return Result<SeriesResponse>.Success(_mapper.Map<SeriesResponse>(updated ?? series));
    }

    public async Task<Result> DeleteAsync(
        Guid id,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken)
    {
        var series = await _seriesRepository.GetByIdAsync(id, cancellationToken);

        if (series is null)
        {
            return Result.Failure(
                Error.NotFound("SERIES_NOT_FOUND", $"Không tìm thấy Series với Id '{id}'."));
        }

        if (!canManageAll && series.AuthorId != currentUserId)
        {
            return Result.Failure(
                Error.Forbidden("SERIES_FORBIDDEN", "Bạn không có quyền xóa Series này."));
        }

        await _seriesRepository.DeleteAsync(series, cancellationToken);

        _logger.LogInformation("Xóa Series (soft delete) thành công: {SeriesId}", id);

        return Result.Success();
    }

    public async Task<Result<SeriesStatisticsResponse>> GetStatisticsAsync(string? period, CancellationToken cancellationToken)
    {
        var fromDate = ParsePeriod(period);
        var stats = await _seriesRepository.GetStatisticsAsync(fromDate, cancellationToken);
        return Result<SeriesStatisticsResponse>.Success(stats);
    }

    private static DateTime? ParsePeriod(string? period) =>
        period?.ToLowerInvariant() switch
        {
            "today" => DateTime.UtcNow.Date,
            "7d" => DateTime.UtcNow.AddDays(-7),
            "30d" => DateTime.UtcNow.AddDays(-30),
            "90d" => DateTime.UtcNow.AddDays(-90),
            _ => null
        };
}
