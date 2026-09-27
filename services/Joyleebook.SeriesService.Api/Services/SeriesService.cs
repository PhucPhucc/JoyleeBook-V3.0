using AutoMapper;
using JoyleeBook.SeriesService.Api.Common;
using JoyleeBook.SeriesService.Api.DTOs.Requests;
using JoyleeBook.SeriesService.Api.DTOs.Responses;
using JoyleeBook.SeriesService.Api.Repositories.Interfaces;
using JoyleeBook.SeriesService.Api.Services.Interfaces;
using Joyleebook.SeriesService.Api.Entities;

namespace JoyleeBook.SeriesService.Api.Services;

public class SeriesService : ISeriesService
{
    private readonly ISeriesRepository _seriesRepository;
    private readonly IMapper _mapper;
    private readonly ILogger<SeriesService> _logger;

    public SeriesService(
        ISeriesRepository seriesRepository,
        IMapper mapper,
        ILogger<SeriesService> logger)
    {
        _seriesRepository = seriesRepository;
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
        var series = _mapper.Map<Series>(request);

        await _seriesRepository.CreateAsync(series, cancellationToken);

        _logger.LogInformation("Tạo Series thành công: {SeriesId} - {Title}", series.Id, series.Title);

        return Result<SeriesResponse>.Success(_mapper.Map<SeriesResponse>(series));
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

        _mapper.Map(request, series);

        await _seriesRepository.UpdateAsync(series, cancellationToken);

        _logger.LogInformation("Cập nhật Series thành công: {SeriesId}", id);

        return Result<SeriesResponse>.Success(_mapper.Map<SeriesResponse>(series));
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
}
