using System.Globalization;

namespace RiwaqCafe.Services;

/// <summary>
/// Small helpers for picking the Arabic or English value of bilingual
/// database fields and for formatting prices/dates the same way everywhere.
/// </summary>
public static class Lang
{
    public static bool IsArabic =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("ar", StringComparison.OrdinalIgnoreCase);

    public static string Code => IsArabic ? "ar" : "en";

    public static string Dir => IsArabic ? "rtl" : "ltr";

    public static string Pick(string? ar, string? en)
    {
        if (IsArabic)
        {
            return !string.IsNullOrWhiteSpace(ar) ? ar! : (en ?? string.Empty);
        }
        return !string.IsNullOrWhiteSpace(en) ? en! : (ar ?? string.Empty);
    }

    /// <summary>Formats an amount in Yemeni Riyals, e.g. "1,500 ر.ي" or "1,500 YER".</summary>
    public static string Price(decimal amount)
    {
        var number = amount.ToString("#,##0.##", CultureInfo.InvariantCulture);
        return IsArabic ? $"{number} ر.ي" : $"{number} YER";
    }

    public static string Date(DateTime value) =>
        value.ToString("yyyy/MM/dd  HH:mm", CultureInfo.InvariantCulture);

    public static string Time(DateTime value) =>
        value.ToString("HH:mm", CultureInfo.InvariantCulture);
}
