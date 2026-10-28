using JoyleeBook.Export.Api.Models;

namespace JoyleeBook.Export.Api.Services.Interfaces;

public interface ICoverImageFetcher
{
    // Trả null khi không có URL, URL không hợp lệ, ảnh quá lớn/sai định dạng hoặc tải lỗi; export vẫn tiếp tục không bìa.
    Task<BookCover?> FetchAsync(string? coverImageUrl, CancellationToken cancellationToken = default);
}
