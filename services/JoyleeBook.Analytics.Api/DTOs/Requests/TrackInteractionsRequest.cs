using JoyleeBook.Analytics.Api.Entities;

namespace JoyleeBook.Analytics.Api.DTOs.Requests;

/// <summary>Một lô tương tác do frontend gom lại; tối đa <c>MaxEvents</c> sự kiện mỗi request.</summary>
public sealed record TrackInteractionsRequest(IReadOnlyList<TrackInteractionItem>? Events);

/// <param name="Type">Read hoặc Click.</param>
/// <param name="Target">Định danh thành phần được tương tác: chữ thường, số, dấu gạch ngang, tối đa 64 ký tự.</param>
/// <param name="OccurredAtUtc">Thời điểm phía frontend ghi nhận; thiếu hoặc lệch quá xa thì dùng thời điểm API nhận.</param>
public sealed record TrackInteractionItem(
    InteractionType? Type,
    string? Target,
    Guid? SeriesId,
    Guid? ChapterId,
    DateTime? OccurredAtUtc);
