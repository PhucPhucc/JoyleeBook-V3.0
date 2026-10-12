using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Community.Api.DTOs.Requests;

public sealed record ReportCommentRequest(
    [Required(ErrorMessage = "Lý do báo cáo là bắt buộc.")]
    [StringLength(500, ErrorMessage = "Lý do báo cáo tối đa 500 ký tự.")]
    string Reason);
