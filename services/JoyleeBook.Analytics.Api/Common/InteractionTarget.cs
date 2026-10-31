using System.Text.RegularExpressions;

namespace JoyleeBook.Analytics.Api.Common;

/// <summary>
/// Quy tắc chung cho <c>Target</c> ở cả API nhận lẫn consumer: chữ thường, số, dấu gạch ngang, dài tối đa
/// <see cref="MaxLength"/> ký tự (bằng độ dài cột trong database).
/// </summary>
public static partial class InteractionTarget
{
    public const int MaxLength = 64;

    public static bool IsValid(string? target) => target is not null && Pattern().IsMatch(target);

    // \z thay vì $ để không chấp nhận ký tự xuống dòng ở cuối.
    [GeneratedRegex(@"^[a-z0-9][a-z0-9-]{0,63}\z")]
    private static partial Regex Pattern();
}
