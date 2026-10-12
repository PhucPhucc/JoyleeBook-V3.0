namespace JoyleeBook.Community.Api.Common;

public class Result
{
    protected Result(bool isSuccess, Error? error)
    {
        if (isSuccess && error != null)
        {
            throw new InvalidOperationException("Thành công không được chứa lỗi.");
        }

        if (!isSuccess && error == null)
        {
            throw new InvalidOperationException("Thất bại bắt buộc phải có lỗi.");
        }

        IsSuccess = isSuccess;
        Error = error ?? Error.Failure("None", string.Empty);
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error Error { get; }

    public static Result Success() => new(true, null);
    public static Result Failure(Error error) => new(false, error);
}

public class Result<T> : Result
{
    private readonly T? _value;

    protected internal Result(T? value, bool isSuccess, Error? error)
        : base(isSuccess, error)
    {
        _value = value;
    }

    public T Value => IsSuccess && _value is not null
        ? _value
        : throw new InvalidOperationException("Không thể truy cập giá trị của một kết quả thất bại.");

    public static Result<T> Success(T value) => new(value, true, null);
    public static new Result<T> Failure(Error error) => new(default, false, error);

    public static implicit operator Result<T>(T value) => Success(value);
    public static implicit operator Result<T>(Error error) => Failure(error);
}
