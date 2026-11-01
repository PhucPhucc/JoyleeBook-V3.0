namespace JoyleeBook.Export.Api.Models;

public sealed record ExportedFile(byte[] Content, string ContentType, string FileName);
