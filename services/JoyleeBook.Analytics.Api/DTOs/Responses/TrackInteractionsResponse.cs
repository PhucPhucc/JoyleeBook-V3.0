namespace JoyleeBook.Analytics.Api.DTOs.Responses;

/// <summary>Số sự kiện đã được broker xác nhận vào queue; chưa có nghĩa là đã ghi database.</summary>
public sealed record TrackInteractionsResponse(int Accepted);
