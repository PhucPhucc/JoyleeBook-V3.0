using JoyleeBook.Export.Api.Models;

namespace JoyleeBook.Export.Api.Services.Interfaces;

public interface IBookBuilder
{
    ExportFormat Format { get; }
    ExportedFile Build(BookSource source);
}
