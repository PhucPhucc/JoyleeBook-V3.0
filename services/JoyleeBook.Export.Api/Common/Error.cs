namespace JoyleeBook.Export.Api.Common;

public enum ErrorType
{
    Failure = 0,
    Validation = 1,
    NotFound = 2,
    Conflict = 3,
    Forbidden = 4,
    Unavailable = 5,
    Unprocessable = 6
}

public sealed record ResultError(string Code, string Description, ErrorType Type)
{
    public static readonly ResultError None = new(string.Empty, string.Empty, ErrorType.Failure);

    public static ResultError NotFound(string code, string description) =>
        new(code, description, ErrorType.NotFound);

    public static ResultError Validation(string code, string description) =>
        new(code, description, ErrorType.Validation);

    public static ResultError Unprocessable(string code, string description) =>
        new(code, description, ErrorType.Unprocessable);

    public static ResultError Failure(string code, string description) =>
        new(code, description, ErrorType.Failure);

    public static ResultError Unavailable(string code, string description) =>
        new(code, description, ErrorType.Unavailable);
}
