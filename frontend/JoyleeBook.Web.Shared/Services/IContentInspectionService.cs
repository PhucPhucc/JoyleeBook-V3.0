using JoyleeBook.Web.Shared.Models.Chapter;

namespace JoyleeBook.Web.Shared.Services;

public interface IContentInspectionService
{
    /// <summary>
    /// Phân tích nội dung văn bản của chương: thống kê từ, phát hiện từ cấm, link lạ và đánh giá mức độ rủi ro.
    /// </summary>
    ChapterAnalysisResult Analyze(string? content);
}
