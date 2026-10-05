namespace JoyleeBook.Community.Api.Common;

public enum ErrorType
{
    Failure,
    NotFound,
    Validation,
    Conflict,
    Forbidden,
    Unavailable
}

public sealed record Error(string Code, string Description, ErrorType Type)
{
    public static Error Unavailable(string code, string description) =>
        new(code, description, ErrorType.Unavailable);

    public static Error Failure(string code, string description) =>
        new(code, description, ErrorType.Failure);

    public static Error NotFound(string code, string description) =>
        new(code, description, ErrorType.NotFound);

    public static Error Validation(string code, string description) =>
        new(code, description, ErrorType.Validation);

    public static Error Conflict(string code, string description) =>
        new(code, description, ErrorType.Conflict);

    public static Error Forbidden(string code, string description) =>
        new(code, description, ErrorType.Forbidden);
}
