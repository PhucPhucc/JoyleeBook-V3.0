namespace JoyleeBook.Web.Shared.Models.Common;

public class ApiResponse<T>
{
    public T? Data { get; set; }
    public bool IsSuccess { get; set; }
    public int StatusCode { get; set; }
    public string? ErrorMessage { get; set; }
    // Mã lỗi nghiệp vụ trong ProblemDetails (extension "errorCode"), để trang chọn thông báo đã dịch.
    public string? ErrorCode { get; set; }

    public static ApiResponse<T> Success(T data, int statusCode = 200)
    {
        return new ApiResponse<T>
        {
            Data = data,
            IsSuccess = true,
            StatusCode = statusCode
        };
    }

    public static ApiResponse<T> Fail(string errorMessage, int statusCode = 500)
    {
        return new ApiResponse<T>
        {
            IsSuccess = false,
            StatusCode = statusCode,
            ErrorMessage = errorMessage
        };
    }
}
