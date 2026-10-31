using JoyleeBook.Analytics.Api.Common;
using JoyleeBook.Analytics.Api.DTOs.Requests;
using JoyleeBook.Analytics.Api.DTOs.Responses;

namespace JoyleeBook.Analytics.Api.Services.Interfaces;

public interface IInteractionService
{
    /// <summary>Kiểm tra và đưa tương tác lên hàng đợi; việc ghi database do consumer làm sau.</summary>
    Task<Result<TrackInteractionsResponse>> TrackAsync(
        Guid? userId,
        TrackInteractionsRequest request,
        CancellationToken cancellationToken);

    Task<Result<InteractionSummaryResponse>> GetSummaryAsync(
        int days,
        int utcOffsetMinutes,
        CancellationToken cancellationToken);
}
