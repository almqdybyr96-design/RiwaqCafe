using System.Diagnostics;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RiwaqCafe.Data;
using RiwaqCafe.Models;
using RiwaqCafe.ViewModels;

namespace RiwaqCafe.Controllers;

public class HomeController : Controller
{
    private readonly CafeDbContext _db;

    public HomeController(CafeDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var featured = await _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Addons)
            .Where(p => p.IsFeatured && !p.IsSpecialOffer)
            .OrderBy(p => p.Category!.DisplayOrder).ThenBy(p => p.ProductId)
            .ToListAsync();

        var vm = new HomeViewModel
        {
            PopularDrinks = featured.Where(p => p.Category!.IsDrinkCategory).Take(4).ToList(),
            PopularDesserts = featured.Where(p => !p.Category!.IsDrinkCategory).Take(4).ToList(),
            Offers = await _db.Products
                .AsNoTracking()
                .Include(p => p.Addons)
                .Where(p => p.IsSpecialOffer)
                .OrderBy(p => p.ProductId)
                .ToListAsync()
        };

        return View(vm);
    }

    public IActionResult About() => View();

    public IActionResult Contact() => View();

    /// <summary>Language switcher: stores the choice in a cookie for one year and returns to the same page.</summary>
    [HttpGet]
    public IActionResult SetLanguage(string culture, string? returnUrl)
    {
        culture = culture == "en" ? "en" : "ar";
        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Path = "/"
            });

        return LocalRedirect(!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
