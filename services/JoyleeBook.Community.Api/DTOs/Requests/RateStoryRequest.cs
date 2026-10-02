using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Community.Api.DTOs.Requests;

public sealed record RateStoryRequest(
    [Required(ErrorMessage = "StoryId là bắt buộc.")]
    Guid StoryId,

    [Range(1, 5, ErrorMessage = "Điểm đánh giá phải từ 1 đến 5 sao.")]
    int Score);
