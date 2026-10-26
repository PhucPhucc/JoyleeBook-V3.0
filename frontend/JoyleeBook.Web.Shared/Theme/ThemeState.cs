namespace JoyleeBook.Web.Shared.Theme;

public sealed class ThemeState
{
    private string Preference { get; set; } = "system";
    public bool IsDark { get; private set; }
    public event Action? Changed;

    public void Set(string preference, bool systemDark)
    {
        Preference = preference is "light" or "dark" ? preference : "system";
        IsDark = Preference == "dark" || (Preference == "system" && systemDark);
        Changed?.Invoke();
    }
}
