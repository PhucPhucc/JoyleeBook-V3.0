using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Community.Api.DTOs.Requests;

public sealed record CreateCommentRequest(
    [Required(ErrorMessage = "SeriesId là bắt buộc.")]
    Guid SeriesId,

    [Required(ErrorMessage = "ChapterId là bắt buộc.")]
    Guid ChapterId,

    [Required(ErrorMessage = "Nội dung bình luận là bắt buộc.")]
    [StringLength(1000, ErrorMessage = "Bình luận tối đa 1000 ký tự.")]
    string Content);
