using System.Globalization;
using System.Text.Json;

namespace JoyleeBook.Public.Localization;

public sealed class JsonTranslationCatalog : IAppLocalizer
{
    private const string DefaultCulture = "vi";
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
        var path = Path.Combine(AppContext.BaseDirectory, "Resources", "translations.json");
        using var stream = File.OpenRead(path);
        var translations = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(stream)
            ?? throw new InvalidOperationException("Translation catalog is empty.");
        return translations.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyDictionary<string, string>)pair.Value,
            StringComparer.OrdinalIgnoreCase);
    }
}
