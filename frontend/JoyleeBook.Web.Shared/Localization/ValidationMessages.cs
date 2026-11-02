using System.Globalization;

namespace JoyleeBook.Web.Shared.Localization;

public static class ValidationMessages
{
    public static string UsernameRequired => Get("Validation.Username.Required");
    public static string UsernameLength => Get("Validation.Username.Length");
    public static string UsernameCharacters => Get("Validation.Username.Characters");
    public static string PasswordRequired => Get("Validation.Password.Required");
    public static string PasswordLength => Get("Validation.Password.Length");
    public static string PasswordCharacters => Get("Validation.Password.Characters");
    public static string ConfirmPasswordRequired => Get("Validation.ConfirmPassword.Required");
    public static string ConfirmPasswordMatch => Get("Validation.ConfirmPassword.Match");
    public static string RoleRequired => Get("Validation.Role.Required");
    public static string CurrentPasswordRequired => Get("Validation.CurrentPassword.Required");
    public static string NewPasswordDifferent => Get("Validation.NewPassword.Different");
    public static string DisplayNameLength => Get("Validation.Profile.DisplayNameLength");
    public static string BioLength => Get("Validation.Profile.BioLength");
    public static string EmailRequired => Get("Validation.Email.Required");
    public static string EmailLength => Get("Validation.Profile.EmailLength");
    public static string EmailInvalid => Get("Validation.Profile.EmailInvalid");
    public static string GenreNameRequired => Get("Validation.Genre.NameRequired");
    public static string GenreNameLength => Get("Validation.Genre.NameLength");
    public static string GenreDescriptionLength => Get("Validation.Genre.DescriptionLength");
    public static string SeriesAuthorRequired => Get("Validation.Series.AuthorRequired");
    public static string SeriesTitleRequired => Get("Validation.Series.TitleRequired");
    public static string SeriesTitleLength => Get("Validation.Series.TitleLength");
    public static string SeriesDescriptionLength => Get("Validation.Series.DescriptionLength");
    public static string SeriesCoverRequired => Get("Validation.Series.CoverRequired");
    public static string SeriesCoverLength => Get("Validation.Series.CoverLength");
    public static string ChapterSeriesRequired => Get("Validation.Chapter.SeriesRequired");
    public static string ChapterTitleRequired => Get("Validation.Chapter.TitleRequired");
    public static string ChapterTitleLength => Get("Validation.Chapter.TitleLength");
    public static string ChapterContentRequired => Get("Validation.Chapter.ContentRequired");
    public static string DepositAmountRequired => Get("Validation.Deposit.AmountRequired");
    public static string DepositAmountRange => Get("Validation.Deposit.AmountRange");
    public static string DonationMinCoins => Get("Validation.Donation.MinCoins");
    public static string DonationMessageLength => Get("Validation.Donation.MessageLength");

    private static string Get(string key) => JsonTranslationCatalog.Get(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, key);
}
