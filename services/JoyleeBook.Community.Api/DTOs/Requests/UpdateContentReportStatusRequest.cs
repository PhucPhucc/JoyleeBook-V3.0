using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Community.Api.DTOs.Requests;

/// <summary><see cref="Status"/> là "Resolved" hoặc "Dismissed".</summary>
public sealed record UpdateContentReportStatusRequest(
    [Required] string Status,
    [StringLength(500)] string? Note);
