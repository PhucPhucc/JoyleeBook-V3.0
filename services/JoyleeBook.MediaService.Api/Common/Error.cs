namespace JoyleeBook.MediaService.Api.Common;

public enum ErrorType
{
    Failure = 0,
    Validation = 1,
    NotFound = 2,
    Conflict = 3,
    Forbidden = 4,
    Unavailable = 5
}

public sealed record ResultError(string Code, string Description, ErrorType Type)
{
    public static readonly ResultError None = new(string.Empty, string.Empty, ErrorType.Failure);

    public static ResultError NotFound(string code, string description) =>
        new(code, description, ErrorType.NotFound);

    public static ResultError Validation(string code, string description) =>
        new(code, description, ErrorType.Validation);

    public static ResultError Failure(string code, string description) =>
        new(code, description, ErrorType.Failure);

    public static ResultError Unavailable(string code, string description) =>
        new(code, description, ErrorType.Unavailable);
}
