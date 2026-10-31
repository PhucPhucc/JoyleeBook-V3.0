using System.Globalization;
using System.Text.Json;

namespace JoyleeBook.Web.Shared.Localization;

public sealed class JsonTranslationCatalog : IAppLocalizer
{
    private const string DefaultCulture = "vi";
    private const string ResourcePrefix = "JoyleeBook.Web.Shared.Translations.";
    private static readonly Lazy<IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>> Translations = new(Load);

    public string this[string key] => Get(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, key);

    public string Format(string key, params object?[] arguments) =>
        string.Format(CultureInfo.CurrentCulture, this[key], arguments);

    public static string Get(string? culture, string key)
    {
        var cultures = Translations.Value;
        var normalizedCulture = string.Equals(culture, "en", StringComparison.OrdinalIgnoreCase) ? "en" : DefaultCulture;
        if (cultures.TryGetValue(normalizedCulture, out var localized) && localized.TryGetValue(key, out var value))
        {
            return value;
        }

        if (cultures.TryGetValue(DefaultCulture, out var fallback) && fallback.TryGetValue(key, out value))
        {
            return value;
        }

        return key;
    }

    private static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Load()
    {
        // Nhúng trong assembly Shared để hai app dùng chung một bản dịch.
        // Mỗi file Resources/Translations/**/*.json có dạng { "vi": {...}, "en": {...} } và được gộp lại.
        var assembly = typeof(JsonTranslationCatalog).Assembly;
        var resourceNames = assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal)
                && name.EndsWith(".json", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .ToList();
        if (resourceNames.Count == 0)
        {
            throw new InvalidOperationException($"Missing embedded resources '{ResourcePrefix}*.json'.");
        }

        var translations = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var resourceName in resourceNames)
        {
            using var stream = assembly.GetManifestResourceStream(resourceName)!;
            var file = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(stream)
                ?? throw new InvalidOperationException($"Translation file '{resourceName}' is empty.");
            foreach (var (culture, entries) in file)
            {
                if (!translations.TryGetValue(culture, out var target))
                {
                    target = new Dictionary<string, string>();
                    translations[culture] = target;
                }

                foreach (var (key, value) in entries)
                {
                    // Key trùng giữa hai file thường là dấu hiệu merge lỗi; báo ngay thay vì âm thầm ghi đè.
                    if (!target.TryAdd(key, value))
                    {
                        throw new InvalidOperationException(
                            $"Translation key '{culture}:{key}' in '{resourceName}' is already defined in another translation file.");
                    }
                }
            }
        }

        return translations.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyDictionary<string, string>)pair.Value,
            StringComparer.OrdinalIgnoreCase);
    }
}
