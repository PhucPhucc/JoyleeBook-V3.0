using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Export;

namespace JoyleeBook.Web.Shared.Clients.Interfaces;

public interface IExportClient
{
    // chapterIds null/rỗng = xuất mọi chương đã xuất bản.
    Task<ApiResponse<ApiFile>> ExportSeriesAsync(
        Guid seriesId,
        ExportFormat format,
        IReadOnlyCollection<Guid>? chapterIds,
        CancellationToken cancellationToken = default);
}
