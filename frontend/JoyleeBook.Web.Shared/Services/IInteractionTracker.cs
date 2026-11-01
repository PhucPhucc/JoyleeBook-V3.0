namespace JoyleeBook.Web.Shared.Services;

/// <summary>
/// Ghi nhận lượt đọc/lượt click mà không làm thao tác của người dùng phải chờ: chỉ xếp hàng trong bộ nhớ của circuit,
/// việc gửi tới Analytics chạy nền. Lỗi gửi bị bỏ qua.
/// </summary>
public interface IInteractionTracker
{
    void TrackRead(Guid seriesId, Guid chapterId);

    /// <param name="target">Chữ thường, số, dấu gạch ngang (tối đa 64 ký tự); giá trị khác bị bỏ qua.</param>
    void TrackClick(string target, Guid? seriesId = null, Guid? chapterId = null);
}
