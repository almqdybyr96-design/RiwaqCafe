using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RiwaqCafe.Models;
using RiwaqCafe.Services;

namespace RiwaqCafe.Data;

/// <summary>
/// Applies the Code First migrations and inserts the complete Riwaq Café menu,
/// sample add-ons, special offers and the staff accounts.
/// Every block checks first, so nothing is duplicated when the app restarts.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CafeDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        if (!db.Database.GetMigrations().Any())
        {
            throw new InvalidOperationException(
                "No Entity Framework migrations were found. Open Tools > NuGet Package Manager > Package Manager Console " +
                "and run:  Add-Migration InitialCreate   then   Update-Database   (see README.md).");
        }

        await db.Database.MigrateAsync();

        if (!await db.Categories.AnyAsync())
        {
            var categories = new Dictionary<string, Category>();
            foreach (var c in SeedData.Categories)
            {
                var category = new Category
                {
                    CategoryNameAr = c.NameAr,
                    CategoryNameEn = c.NameEn,
                    DescriptionAr = c.DescriptionAr,
                    DescriptionEn = c.DescriptionEn,
                    DisplayOrder = c.DisplayOrder,
                    Icon = c.Icon,
                    IsDrinkCategory = c.IsDrink
                };
                categories[c.Key] = category;
                db.Categories.Add(category);
            }

            foreach (var p in SeedData.Products)
            {
                var product = new Product
                {
                    ProductNameAr = p.NameAr,
                    ProductNameEn = p.NameEn,
                    DescriptionAr = p.DescriptionAr,
                    DescriptionEn = p.DescriptionEn,
                    Price = p.Price,
                    ImageUrl = p.Image,
                    Category = categories[p.CategoryKey],
                    IsAvailable = true,
                    IsFeatured = p.IsFeatured,
                    IsSpecialOffer = p.IsSpecialOffer
                };

                foreach (var key in p.Addons)
                {
                    var addon = SeedData.Addons[key];
                    product.Addons.Add(new ProductAddon
                    {
                        AddonNameAr = addon.NameAr,
                        AddonNameEn = addon.NameEn,
                        AdditionalPrice = addon.Price
                    });
                }

                db.Products.Add(product);
            }

            await db.SaveChangesAsync();
            logger.LogInformation("Seeded {Categories} categories and {Products} menu items.",
                SeedData.Categories.Length, SeedData.Products.Length);
        }

        // A photo saved in wwwroot/images/products with the item's key (e.g. cappuccino.jpg) replaces the online photo.
        var photos = scope.ServiceProvider.GetRequiredService<SitePhotos>();
        var candidates = await db.Products
            .Where(p => p.ImageUrl.EndsWith(".svg") || p.ImageUrl.Contains("#"))
            .ToListAsync();
        var replaced = 0;
        foreach (var product in candidates)
        {
            var key = ProductImage.Key(product.ImageUrl);
            if (key == null)
            {
                continue;
            }

            var photo = photos.Resolve($"/images/products/{key}.svg");
            if (!photo.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
            {
                product.ImageUrl = photo;
                replaced++;
            }
        }
        if (replaced > 0)
        {
            await db.SaveChangesAsync();
            logger.LogInformation("Using {Count} local photos from wwwroot/images/products.", replaced);
        }

        if (!await db.Employees.AnyAsync())
        {
            var hasher = new PasswordHasher<Employee>();
            var admin = new Employee { UserName = "admin", FullName = "Riwaq Manager", Role = Roles.Admin };
            admin.PasswordHash = hasher.HashPassword(admin, "Riwaq@2026");
            var staff = new Employee { UserName = "staff", FullName = "Riwaq Barista", Role = Roles.Employee };
            staff.PasswordHash = hasher.HashPassword(staff, "Staff@2026");
            db.Employees.AddRange(admin, staff);
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded default staff accounts (admin / staff).");
        }
    }
}
