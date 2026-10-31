using JoyleeBook.Export.Api.Common;
using JoyleeBook.Export.Api.DTOs.Requests;
using JoyleeBook.Export.Api.Models;

namespace JoyleeBook.Export.Api.Services.Interfaces;

public interface ISeriesExportService
{
    Task<Result<ExportedFile>> ExportAsync(Guid seriesId, ExportSeriesRequest request, CancellationToken cancellationToken = default);
}
