namespace RiwaqCafe.Services;

/// <summary>
/// Menu photos are stored as "https://images.pexels.com/...jpeg?...#cappuccino".
/// The part after '#' is the item's key: it names the built-in drawing used as a backup
/// (/images/products/cappuccino.svg) if the photo cannot load (e.g. no internet),
/// and a local photo with the same name (/images/products/cappuccino.jpg) replaces it on start-up.
/// </summary>
public static class ProductImage
{
    public static string? Key(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            return null;
        }

        var hash = imageUrl.IndexOf('#');
        if (hash >= 0 && hash < imageUrl.Length - 1)
        {
            return imageUrl[(hash + 1)..];
        }

        if (imageUrl.StartsWith("/images/products/", StringComparison.OrdinalIgnoreCase) &&
            imageUrl.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
        {
            return Path.GetFileNameWithoutExtension(imageUrl);
        }

        return null;
    }

    /// <summary>Backup drawing for an image, or an empty string when there is none.</summary>
    public static string Fallback(string? imageUrl)
    {
        var key = Key(imageUrl);
        return key == null ? string.Empty : $"/images/products/{key}.svg";
    }
}
