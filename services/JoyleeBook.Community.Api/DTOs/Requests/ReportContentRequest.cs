using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Community.Api.DTOs.Requests;

public sealed record ReportContentRequest(
    [Required, StringLength(500)] string Reason);
