using JoyleeBook.Web.Shared.Localization;

namespace JoyleeBook.Public.Components.Shared;

// Thời gian tương đối ("8 phút trước", "Hôm qua") cho thẻ truyện, trang chủ và /series.
public static class RelativeTime
{
    public static string Ago(IAppLocalizer T, DateTime timestamp)
    {
        var elapsed = DateTime.UtcNow - AsUtc(timestamp);
        if (elapsed.TotalMinutes < 1) return T["Time.JustNow"];
        if (elapsed.TotalHours < 1) return T.Format("Time.MinutesAgo", (int)elapsed.TotalMinutes);
        if (elapsed.TotalDays < 1) return T.Format("Time.HoursAgo", (int)elapsed.TotalHours);
        if (elapsed.TotalDays < 2) return T["Time.Yesterday"];
        if (elapsed.TotalDays < 7) return T.Format("Time.DaysAgo", (int)elapsed.TotalDays);
        return AsUtc(timestamp).ToString("d");
    }

    // Chương/bộ truyện mới trong 72 giờ được đánh dấu chấm accent (Design-System §5.7).
    public static bool IsNew(DateTime timestamp) => DateTime.UtcNow - AsUtc(timestamp) <= TimeSpan.FromHours(72);

    private static DateTime AsUtc(DateTime timestamp) =>
        timestamp.Kind == DateTimeKind.Utc ? timestamp : DateTime.SpecifyKind(timestamp, DateTimeKind.Utc);
}
