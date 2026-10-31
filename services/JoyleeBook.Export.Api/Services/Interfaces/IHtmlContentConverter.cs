using JoyleeBook.Export.Api.Models;

namespace JoyleeBook.Export.Api.Services.Interfaces;

public interface IHtmlContentConverter
{
    IReadOnlyList<ContentBlock> Convert(string? content);
}
