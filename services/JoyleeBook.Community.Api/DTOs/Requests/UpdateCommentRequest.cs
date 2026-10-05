using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Community.Api.DTOs.Requests;

public sealed record UpdateCommentRequest(
    [Required(ErrorMessage = "Nội dung bình luận là bắt buộc.")]
    [StringLength(1000, ErrorMessage = "Bình luận tối đa 1000 ký tự.")]
    string Content);
