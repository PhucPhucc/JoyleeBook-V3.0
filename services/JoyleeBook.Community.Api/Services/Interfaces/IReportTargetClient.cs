using JoyleeBook.Community.Api.Common;
using JoyleeBook.Community.Api.Entities;

namespace JoyleeBook.Community.Api.Services.Interfaces;

public sealed record ReportTarget(Guid Id, Guid StoryId, Guid AuthorId, string Title);

public interface IReportTargetClient
{
    Task<Result<ReportTarget>> GetAsync(ReportTargetType type, Guid id, CancellationToken cancellationToken);
}
