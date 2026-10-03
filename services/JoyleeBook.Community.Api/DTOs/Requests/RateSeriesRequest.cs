using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Community.Api.DTOs.Requests;

public sealed record RateSeriesRequest(
    [Required(ErrorMessage = "SeriesId là bắt buộc.")]
    Guid SeriesId,

    [Range(1, 5, ErrorMessage = "Điểm đánh giá phải từ 1 đến 5 sao.")]
    int Score);
