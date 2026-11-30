namespace RiwaqCafe.Services;

/// <summary>
/// Lets real photos replace the built-in illustrations without code changes:
/// put a photo with the same name next to an .svg (e.g. images/products/cappuccino.jpg
/// next to cappuccino.svg) and the photo is used instead.
/// </summary>
public class SitePhotos
{
    private static readonly string[] PhotoExtensions = { ".jpg", ".jpeg", ".webp", ".png" };
    private readonly IWebHostEnvironment _env;

    public SitePhotos(IWebHostEnvironment env)
    {
        _env = env;
    }

    /// <summary>Returns the photo version of an .svg path if one exists in wwwroot, otherwise the path unchanged.</summary>
    public string Resolve(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
        {
            return path;
        }

        var basePath = path[..^4];
        foreach (var ext in PhotoExtensions)
        {
            var relative = (basePath + ext).TrimStart('/', '~').Replace('/', Path.DirectorySeparatorChar);
            if (File.Exists(Path.Combine(_env.WebRootPath, relative)))
            {
                return basePath + ext;
            }
        }

        return path;
    }
}
