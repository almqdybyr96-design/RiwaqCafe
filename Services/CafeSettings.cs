namespace RiwaqCafe.Services;

/// <summary>Values from the "Cafe" section of appsettings.json.</summary>
public class CafeSettings
{
    public string NameAr { get; set; } = "رِواق";
    public string NameEn { get; set; } = "Riwaq Café";
    public string Phone { get; set; } = "+967 771 583 426";
    public string PhoneDial { get; set; } = "+967771583426";
    public string LogoPath { get; set; } = "/images/branding/logo.svg";
    public string MapUrl { get; set; } = "https://www.google.com/maps/search/?api=1&query=Al+Mukalla+Hadhramaut+Yemen";
    public string TimeZoneId { get; set; } = "Asia/Aden";

    public string WhatsAppUrl => "https://wa.me/" + PhoneDial.TrimStart('+');

    /// <summary>Current time in the café's time zone (Yemen, UTC+3).</summary>
    public DateTime Now()
    {
        try
        {
            var zone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone);
        }
        catch (Exception)
        {
            // Windows without ICU uses different time-zone ids; Yemen is UTC+3 all year.
            return DateTime.UtcNow.AddHours(3);
        }
    }
}
