namespace RiwaqCafe.Services;

/// <summary>Free photos from Pexels (pexels.com, free to use) for the home page and the About page.
/// A local file with the same name in wwwroot/images/branding (e.g. hero.jpg) always wins.</summary>
public static class OnlinePhotos
{
    public const string Hero = "https://images.pexels.com/photos/324028/pexels-photo-324028.jpeg?auto=compress&cs=tinysrgb&w=1920";

    private static readonly Dictionary<string, string> BrandingPhotos = new()
    {
        ["interior-1"] = "https://images.pexels.com/photos/30948318/pexels-photo-30948318.jpeg?auto=compress&cs=tinysrgb&w=1200",
        ["interior-2"] = "https://images.pexels.com/photos/29833130/pexels-photo-29833130.jpeg?auto=compress&cs=tinysrgb&w=1200",
        ["interior-3"] = "https://images.pexels.com/photos/34006322/pexels-photo-34006322.jpeg?auto=compress&cs=tinysrgb&w=1200"
    };

    /// <summary>Local photo if present, otherwise the online photo, otherwise the drawing.</summary>
    public static string Branding(SitePhotos photos, string name)
    {
        var local = photos.Resolve($"/images/branding/{name}.svg");
        if (!local.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
        {
            return local;
        }
        return BrandingPhotos.TryGetValue(name, out var online) ? online : local;
    }
}
