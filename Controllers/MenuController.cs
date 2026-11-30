using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RiwaqCafe.Data;
using RiwaqCafe.ViewModels;

namespace RiwaqCafe.Controllers;

public class MenuController : Controller
{
    private readonly CafeDbContext _db;

    public MenuController(CafeDbContext db)
    {
        _db = db;
    }

    /// <summary>Full menu with category filter (?category=) and name search (?q=) in Arabic or English.</summary>
    public async Task<IActionResult> Index(int? category, string? q)
    {
        q = q?.Trim();
        if (q is { Length: > 60 })
        {
            q = q[..60];
        }

        var categories = await _db.Categories
            .AsNoTracking()
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.CategoryId)
            .ToListAsync();

        var query = _db.Products.AsNoTracking().Include(p => p.Addons).AsQueryable();

        if (category.HasValue)
        {
            query = query.Where(p => p.CategoryId == category.Value);
        }

        if (!string.IsNullOrEmpty(q))
        {
            query = query.Where(p => p.ProductNameAr.Contains(q) || p.ProductNameEn.Contains(q));
        }

        var products = await query.OrderBy(p => p.ProductId).ToListAsync();

        var vm = new MenuViewModel
        {
            Categories = categories,
            SelectedCategoryId = category,
            Query = q,
            Offers = products.Where(p => p.IsSpecialOffer).ToList(),
            Sections = categories
                .Select(c => new MenuSection
                {
                    Category = c,
                    Products = products.Where(p => p.CategoryId == c.CategoryId && !p.IsSpecialOffer).ToList()
                })
                .Where(s => s.Products.Count > 0)
                .ToList()
        };

        return View(vm);
    }
}
