namespace JoyleeBook.SeriesService.Api.Common;

public class Result<TValue>
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public TValue? Value { get; }
    public Error Error { get; }

    protected Result(TValue? value, bool isSuccess, Error error)
    {
        if (isSuccess && error != Error.None)
            throw new InvalidOperationException("Thành công không thể chứa lỗi.");
        if (!isSuccess && error == Error.None)
            throw new InvalidOperationException("Thất bại phải có thông tin lỗi.");

        Value = value;
        IsSuccess = isSuccess;
        Error = error;
    }

    public static Result<TValue> Success(TValue value) => new(value, true, Error.None);
    public static Result<TValue> Failure(Error error) => new(default, false, error);
}

public class Result : Result<object>
{
    protected Result(bool isSuccess, Error error) : base(null, isSuccess, error) { }

    public static Result Success() => new(true, Error.None);
    public new static Result Failure(Error error) => new(false, error);
}
