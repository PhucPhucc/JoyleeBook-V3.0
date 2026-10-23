using MudBlazor;

namespace JoyleeBook.Web.Shared.Theme;

public static class JoyleeTheme
{
    public static MudTheme Create() => new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#773B8E", PrimaryDarken = "#5F2E72", PrimaryContrastText = "#FFFFFF",
            Secondary = "#D58522", SecondaryContrastText = "#1D1917",
            Background = "#FFFCF7", Surface = "#FFFFFF", BackgroundGray = "#FBF5EC",
            TextPrimary = "#1D1917", TextSecondary = "#574A43", TextDisabled = "#8A7A70",
            ActionDefault = "#574A43", LinesDefault = "#E2D9D2", LinesInputs = "#C9BDB3",
            AppbarBackground = "#FFFCF7", AppbarText = "#1D1917", DrawerBackground = "#FFFFFF",
            DrawerText = "#1D1917", Success = "#2D7B57", Warning = "#8F4E13",
            Error = "#B74B43", Info = "#3976B8"
        },
        PaletteDark = new PaletteDark
        {
            Primary = "#914FA7", PrimaryDarken = "#773B8E", PrimaryContrastText = "#FFFFFF",
            Secondary = "#F0BD5A", SecondaryContrastText = "#1D1917",
            Background = "#1D1917", Surface = "#2A2421", BackgroundGray = "#3A312D",
            TextPrimary = "#FFFCF7", TextSecondary = "#C9BDB3", TextDisabled = "#8A7A70",
            ActionDefault = "#C9BDB3", LinesDefault = "#574A43", LinesInputs = "#6D5E56",
            AppbarBackground = "#1D1917", AppbarText = "#FFFCF7", DrawerBackground = "#2A2421",
            DrawerText = "#FFFCF7", Success = "#82C9A6", Warning = "#F8D88F",
            Error = "#F0A49D", Info = "#94BFEF",
            SuccessContrastText = "#1D1917", WarningContrastText = "#1D1917", ErrorContrastText = "#1D1917", InfoContrastText = "#1D1917"
        },
        LayoutProperties = new LayoutProperties { DefaultBorderRadius = "10px" },
        Typography = new Typography
        {
            Default = new DefaultTypography { FontFamily = new[] { "Inter", "sans-serif" }, FontSize = "1rem", LineHeight = "1.5" },
            H1 = new H1Typography { FontFamily = new[] { "Inter", "sans-serif" }, FontSize = "2.25rem", FontWeight = "700", LineHeight = "1.22" },
            H2 = new H2Typography { FontFamily = new[] { "Inter", "sans-serif" }, FontSize = "1.75rem", FontWeight = "600", LineHeight = "1.29" },
            H3 = new H3Typography { FontFamily = new[] { "Inter", "sans-serif" }, FontSize = "1.375rem", FontWeight = "600", LineHeight = "1.36" },
            Body1 = new Body1Typography { FontFamily = new[] { "Inter", "sans-serif" }, FontSize = "1rem", LineHeight = "1.5" },
            Body2 = new Body2Typography { FontFamily = new[] { "Inter", "sans-serif" }, FontSize = ".875rem", LineHeight = "1.43" },
            H4 = new H4Typography { FontFamily = new[] { "Inter", "sans-serif" } },
            H5 = new H5Typography { FontFamily = new[] { "Inter", "sans-serif" } },
            H6 = new H6Typography { FontFamily = new[] { "Inter", "sans-serif" } },
            Subtitle1 = new Subtitle1Typography { FontFamily = new[] { "Inter", "sans-serif" } },
            Subtitle2 = new Subtitle2Typography { FontFamily = new[] { "Inter", "sans-serif" } },
            Caption = new CaptionTypography { FontFamily = new[] { "Inter", "sans-serif" }, FontSize = ".75rem", LineHeight = "1.33" },
            Overline = new OverlineTypography { FontFamily = new[] { "Inter", "sans-serif" } },
            Button = new ButtonTypography { FontFamily = new[] { "Inter", "sans-serif" }, FontSize = ".875rem", FontWeight = "600", TextTransform = "none" }
        }
    };

    // The same palette supplies first paint (before the Blazor circuit connects) and MudThemeProvider.
    public static string InitialPaletteCss
    {
        get
        {
            var theme = Create();
            return PaletteCss("light", theme.PaletteLight) + PaletteCss("dark", theme.PaletteDark);
        }
    }

    private static string PaletteCss(string mode, Palette p) =>
        $"html[data-theme='{mode}']{{" +
        $"--mud-palette-background:{p.Background};--mud-palette-surface:{p.Surface};" +
        $"--mud-palette-background-gray:{p.BackgroundGray};--mud-palette-primary:{p.Primary};" +
        $"--mud-palette-primary-darken:{p.PrimaryDarken};--mud-palette-primary-text:{p.PrimaryContrastText};" +
        $"--mud-palette-secondary:{p.Secondary};--mud-palette-secondary-text:{p.SecondaryContrastText};" +
        $"--mud-palette-text-primary:{p.TextPrimary};--mud-palette-text-secondary:{p.TextSecondary};" +
        $"--mud-palette-text-disabled:{p.TextDisabled};--mud-palette-action-default:{p.ActionDefault};" +
        $"--mud-palette-lines-default:{p.LinesDefault};--mud-palette-lines-inputs:{p.LinesInputs};" +
        $"--mud-palette-success:{p.Success};--mud-palette-warning:{p.Warning};--mud-palette-error:{p.Error};" +
        $"--mud-palette-info:{p.Info};}}";
}
