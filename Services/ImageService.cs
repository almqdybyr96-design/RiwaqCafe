namespace RiwaqCafe.Services;

public interface IImageService
{
    Task<string> SaveProductImageAsync(IFormFile file);
    void DeleteUploadedImage(string? imageUrl);
}

/// <summary>Stores uploaded product images under wwwroot/images/products.</summary>
public class ImageService : IImageService
{
    private const string UploadPrefix = "up_";
    private readonly IWebHostEnvironment _env;

    public ImageService(IWebHostEnvironment env)
    {
        _env = env;
    }

    public async Task<string> SaveProductImageAsync(IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{UploadPrefix}{Guid.NewGuid():N}{extension}";
        var folder = Path.Combine(_env.WebRootPath, "images", "products");
        Directory.CreateDirectory(folder);

        var fullPath = Path.Combine(folder, fileName);
        await using (var stream = new FileStream(fullPath, FileMode.CreateNew))
        {
            await file.CopyToAsync(stream);
        }

        return "/images/products/" + fileName;
    }

    /// <summary>Deletes an image previously uploaded through the admin page (seeded images are never deleted).</summary>
    public void DeleteUploadedImage(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl) || !imageUrl.StartsWith("/images/products/" + UploadPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var fileName = Path.GetFileName(imageUrl);
        var fullPath = Path.Combine(_env.WebRootPath, "images", "products", fileName);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }
}
