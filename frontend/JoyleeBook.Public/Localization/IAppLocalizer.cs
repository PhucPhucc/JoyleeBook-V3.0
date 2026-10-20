namespace JoyleeBook.Public.Localization;

public interface IAppLocalizer
{
    string this[string key] { get; }

    string Format(string key, params object?[] arguments);
}
