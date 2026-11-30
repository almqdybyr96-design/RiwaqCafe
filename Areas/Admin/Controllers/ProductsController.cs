using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using RiwaqCafe.Data;
using RiwaqCafe.Models;
using RiwaqCafe.Services;
using RiwaqCafe.ViewModels;

namespace RiwaqCafe.Areas.Admin.Controllers;

// Generated with MVC scaffolding and customized: image upload (ProductFormViewModel),
// bilingual fields, search/filter, availability toggle and delete protection.
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class ProductsController : Controller
{
    private readonly CafeDbContext _context;
    private readonly IImageService _images;
    private readonly IStringLocalizer<SharedResource> _L;

    public ProductsController(CafeDbContext context, IImageService images, IStringLocalizer<SharedResource> localizer)
    {
        _context = context;
        _images = images;
        _L = localizer;
    }

    // GET: Admin/Products
    public async Task<IActionResult> Index(int? categoryId, string? q)
    {
        var query = _context.Products.Include(p => p.Category).Include(p => p.Addons).AsQueryable();
        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(p => p.ProductNameAr.Contains(q) || p.ProductNameEn.Contains(q));
        }

        ViewData["CategoryFilter"] = await CategorySelectList(categoryId);
        ViewData["Query"] = q;

        return View(await query.OrderBy(p => p.Category!.DisplayOrder).ThenBy(p => p.ProductId).ToListAsync());
    }

    // GET: Admin/Products/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var product = await _context.Products
            .Include(p => p.Category)
            .Include(p => p.Addons)
            .FirstOrDefaultAsync(m => m.ProductId == id);
        if (product == null)
        {
            return NotFound();
        }

        return View(product);
    }

    // GET: Admin/Products/Create
    public async Task<IActionResult> Create()
    {
        ViewData["CategoryList"] = await CategorySelectList(null);
        return View(new ProductFormViewModel());
    }

    // POST: Admin/Products/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductFormViewModel model)
    {
        // Every product must have an image.
        if (model.ImageFile == null || model.ImageFile.Length == 0)
        {
            ModelState.AddModelError(nameof(model.ImageFile), _L["Val_ImageRequired"].Value);
        }
        await ValidateCategory(model.CategoryId);

        if (ModelState.IsValid)
        {
            var product = new Product();
            model.ApplyTo(product);
            product.ImageUrl = await _images.SaveProductImageAsync(model.ImageFile!);
            _context.Add(product);
            await _context.SaveChangesAsync();
            TempData["Success"] = _L["Msg_Created"].Value;
            return RedirectToAction(nameof(Index));
        }

        ViewData["CategoryList"] = await CategorySelectList(model.CategoryId);
        return View(model);
    }

    // GET: Admin/Products/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var product = await _context.Products.FindAsync(id);
        if (product == null)
        {
            return NotFound();
        }
        ViewData["CategoryList"] = await CategorySelectList(product.CategoryId);
        return View(ProductFormViewModel.FromEntity(product));
    }

    // POST: Admin/Products/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductFormViewModel model)
    {
        if (id != model.ProductId)
        {
            return NotFound();
        }

        var product = await _context.Products.FindAsync(id);
        if (product == null)
        {
            return NotFound();
        }
        await ValidateCategory(model.CategoryId);

        if (ModelState.IsValid)
        {
            model.ApplyTo(product);
            if (model.ImageFile is { Length: > 0 })
            {
                var oldImage = product.ImageUrl;
                product.ImageUrl = await _images.SaveProductImageAsync(model.ImageFile);
                _images.DeleteUploadedImage(oldImage);
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProductExists(product.ProductId))
                {
                    return NotFound();
                }
                throw;
            }
            TempData["Success"] = _L["Msg_Updated"].Value;
            return RedirectToAction(nameof(Index));
        }

        model.ExistingImageUrl = product.ImageUrl;
        ViewData["CategoryList"] = await CategorySelectList(model.CategoryId);
        return View(model);
    }

    // POST: Admin/Products/ToggleAvailability/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleAvailability(int id, string? returnUrl)
    {
        var product = await _context.Products.FindAsync(id);
        if (product == null)
        {
            return NotFound();
        }

        product.IsAvailable = !product.IsAvailable;
        await _context.SaveChangesAsync();
        TempData["Success"] = _L["Msg_Updated"].Value;
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }
        return RedirectToAction(nameof(Index));
    }

    // GET: Admin/Products/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var product = await _context.Products
            .Include(p => p.Category)
            .Include(p => p.Addons)
            .FirstOrDefaultAsync(m => m.ProductId == id);
        if (product == null)
        {
            return NotFound();
        }

        ViewData["HasOrders"] = await _context.OrderDetails.AnyAsync(d => d.ProductId == id);
        return View(product);
    }

    // POST: Admin/Products/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product != null)
        {
            if (await _context.OrderDetails.AnyAsync(d => d.ProductId == id))
            {
                // Keep order history intact: hide the product instead of deleting it.
                product.IsAvailable = false;
                await _context.SaveChangesAsync();
                TempData["Error"] = _L["Msg_ProductHasOrders"].Value;
                return RedirectToAction(nameof(Index));
            }

            var image = product.ImageUrl;
            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
            _images.DeleteUploadedImage(image);
            TempData["Success"] = _L["Msg_Deleted"].Value;
        }

        return RedirectToAction(nameof(Index));
    }

    private bool ProductExists(int id)
    {
        return _context.Products.Any(e => e.ProductId == id);
    }

    private async Task ValidateCategory(int? categoryId)
    {
        if (categoryId.HasValue && !await _context.Categories.AnyAsync(c => c.CategoryId == categoryId))
        {
            ModelState.AddModelError(nameof(ProductFormViewModel.CategoryId), _L["Val_SelectCategory"].Value);
        }
    }

    private async Task<SelectList> CategorySelectList(int? selected)
    {
        var categories = await _context.Categories.OrderBy(c => c.DisplayOrder).ToListAsync();
        return new SelectList(categories.Select(c => new { c.CategoryId, Name = c.CategoryName }), "CategoryId", "Name", selected);
    }
}
