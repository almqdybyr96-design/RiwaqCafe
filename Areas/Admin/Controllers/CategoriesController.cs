using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using RiwaqCafe.Data;
using RiwaqCafe.Models;

namespace RiwaqCafe.Areas.Admin.Controllers;

// Generated with MVC scaffolding ("MVC Controller with views, using Entity Framework")
// and then customized: Admin area, authorization, translated messages, delete protection.
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class CategoriesController : Controller
{
    private readonly CafeDbContext _context;
    private readonly IStringLocalizer<SharedResource> _L;

    public CategoriesController(CafeDbContext context, IStringLocalizer<SharedResource> localizer)
    {
        _context = context;
        _L = localizer;
    }

    // GET: Admin/Categories
    public async Task<IActionResult> Index()
    {
        var categories = await _context.Categories
            .Include(c => c.Products)
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.CategoryId)
            .ToListAsync();
        return View(categories);
    }

    // GET: Admin/Categories/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var category = await _context.Categories
            .Include(c => c.Products)
            .FirstOrDefaultAsync(m => m.CategoryId == id);
        if (category == null)
        {
            return NotFound();
        }

        return View(category);
    }

    // GET: Admin/Categories/Create
    public IActionResult Create()
    {
        return View(new Category { DisplayOrder = 10, Icon = "bi-cup-hot" });
    }

    // POST: Admin/Categories/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("CategoryId,CategoryNameAr,CategoryNameEn,DescriptionAr,DescriptionEn,DisplayOrder,Icon,IsDrinkCategory")] Category category)
    {
        if (ModelState.IsValid)
        {
            _context.Add(category);
            await _context.SaveChangesAsync();
            TempData["Success"] = _L["Msg_Created"].Value;
            return RedirectToAction(nameof(Index));
        }
        return View(category);
    }

    // GET: Admin/Categories/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var category = await _context.Categories.FindAsync(id);
        if (category == null)
        {
            return NotFound();
        }
        return View(category);
    }

    // POST: Admin/Categories/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("CategoryId,CategoryNameAr,CategoryNameEn,DescriptionAr,DescriptionEn,DisplayOrder,Icon,IsDrinkCategory")] Category category)
    {
        if (id != category.CategoryId)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(category);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!CategoryExists(category.CategoryId))
                {
                    return NotFound();
                }
                throw;
            }
            TempData["Success"] = _L["Msg_Updated"].Value;
            return RedirectToAction(nameof(Index));
        }
        return View(category);
    }

    // GET: Admin/Categories/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var category = await _context.Categories
            .Include(c => c.Products)
            .FirstOrDefaultAsync(m => m.CategoryId == id);
        if (category == null)
        {
            return NotFound();
        }

        return View(category);
    }

    // POST: Admin/Categories/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var category = await _context.Categories.Include(c => c.Products).FirstOrDefaultAsync(c => c.CategoryId == id);
        if (category != null)
        {
            if (category.Products.Any())
            {
                TempData["Error"] = _L["Msg_CategoryHasProducts"].Value;
                return RedirectToAction(nameof(Delete), new { id });
            }
            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();
            TempData["Success"] = _L["Msg_Deleted"].Value;
        }

        return RedirectToAction(nameof(Index));
    }

    private bool CategoryExists(int id)
    {
        return _context.Categories.Any(e => e.CategoryId == id);
    }
}
