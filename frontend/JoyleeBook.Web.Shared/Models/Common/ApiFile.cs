namespace JoyleeBook.Web.Shared.Models.Common;

// File nhị phân nhận từ API (PDF/EPUB...). FileName lấy từ Content-Disposition, nếu thiếu dùng tên dự phòng.
public sealed record ApiFile(byte[] Content, string ContentType, string FileName);
