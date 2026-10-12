namespace JoyleeBook.MediaService.Api.Common;

public class Result<TValue>
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public TValue? Value { get; }
    public ResultError Error { get; }

    protected Result(TValue? value, bool isSuccess, ResultError error)
    {
        Value = value;
        IsSuccess = isSuccess;
        Error = error;
    }

    public static Result<TValue> Success(TValue value) => new(value, true, ResultError.None);
    public static Result<TValue> Failure(ResultError error) => new(default, false, error);
}
