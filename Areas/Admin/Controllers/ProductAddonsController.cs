using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using RiwaqCafe.Data;
using RiwaqCafe.Models;

namespace RiwaqCafe.Areas.Admin.Controllers;

// Generated with MVC scaffolding and customized: product filter, bilingual names, delete protection.
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class ProductAddonsController : Controller
{
    private readonly CafeDbContext _context;
    private readonly IStringLocalizer<SharedResource> _L;

    public ProductAddonsController(CafeDbContext context, IStringLocalizer<SharedResource> localizer)
    {
        _context = context;
        _L = localizer;
    }

    // GET: Admin/ProductAddons
    public async Task<IActionResult> Index(int? productId)
    {
        var query = _context.ProductAddons.Include(p => p.Product).AsQueryable();
        if (productId.HasValue)
        {
            query = query.Where(a => a.ProductId == productId);
        }

        ViewData["ProductFilter"] = await ProductSelectList(productId);
        ViewData["ProductId"] = productId;
        return View(await query.OrderBy(a => a.ProductId).ThenBy(a => a.AddonId).ToListAsync());
    }

    // GET: Admin/ProductAddons/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var productAddon = await _context.ProductAddons
            .Include(p => p.Product)
            .FirstOrDefaultAsync(m => m.AddonId == id);
        if (productAddon == null)
        {
            return NotFound();
        }

        return View(productAddon);
    }

    // GET: Admin/ProductAddons/Create
    public async Task<IActionResult> Create(int? productId)
    {
        ViewData["ProductList"] = await ProductSelectList(productId);
        return View(new ProductAddon { ProductId = productId ?? 0 });
    }

    // POST: Admin/ProductAddons/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("AddonId,AddonNameAr,AddonNameEn,AdditionalPrice,ProductId")] ProductAddon productAddon)
    {
        if (!await _context.Products.AnyAsync(p => p.ProductId == productAddon.ProductId))
        {
            ModelState.AddModelError(nameof(ProductAddon.ProductId), _L["Val_SelectProduct"].Value);
        }

        if (ModelState.IsValid)
        {
            _context.Add(productAddon);
            await _context.SaveChangesAsync();
            TempData["Success"] = _L["Msg_Created"].Value;
            return RedirectToAction(nameof(Index), new { productId = productAddon.ProductId });
        }
        ViewData["ProductList"] = await ProductSelectList(productAddon.ProductId);
        return View(productAddon);
    }

    // GET: Admin/ProductAddons/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var productAddon = await _context.ProductAddons.FindAsync(id);
        if (productAddon == null)
        {
            return NotFound();
        }
        ViewData["ProductList"] = await ProductSelectList(productAddon.ProductId);
        return View(productAddon);
    }

    // POST: Admin/ProductAddons/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("AddonId,AddonNameAr,AddonNameEn,AdditionalPrice,ProductId")] ProductAddon productAddon)
    {
        if (id != productAddon.AddonId)
        {
            return NotFound();
        }

        if (!await _context.Products.AnyAsync(p => p.ProductId == productAddon.ProductId))
        {
            ModelState.AddModelError(nameof(ProductAddon.ProductId), _L["Val_SelectProduct"].Value);
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(productAddon);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProductAddonExists(productAddon.AddonId))
                {
                    return NotFound();
                }
                throw;
            }
            TempData["Success"] = _L["Msg_Updated"].Value;
            return RedirectToAction(nameof(Index), new { productId = productAddon.ProductId });
        }
        ViewData["ProductList"] = await ProductSelectList(productAddon.ProductId);
        return View(productAddon);
    }

    // GET: Admin/ProductAddons/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var productAddon = await _context.ProductAddons
            .Include(p => p.Product)
            .FirstOrDefaultAsync(m => m.AddonId == id);
        if (productAddon == null)
        {
            return NotFound();
        }

        return View(productAddon);
    }

    // POST: Admin/ProductAddons/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var productAddon = await _context.ProductAddons.FindAsync(id);
        if (productAddon != null)
        {
            if (await _context.OrderDetailAddons.AnyAsync(x => x.AddonId == id))
            {
                TempData["Error"] = _L["Msg_AddonHasOrders"].Value;
                return RedirectToAction(nameof(Index), new { productId = productAddon.ProductId });
            }
            _context.ProductAddons.Remove(productAddon);
            await _context.SaveChangesAsync();
            TempData["Success"] = _L["Msg_Deleted"].Value;
        }

        return RedirectToAction(nameof(Index));
    }

    private bool ProductAddonExists(int id)
    {
        return _context.ProductAddons.Any(e => e.AddonId == id);
    }

    private async Task<SelectList> ProductSelectList(int? selected)
    {
        var products = await _context.Products.OrderBy(p => p.CategoryId).ThenBy(p => p.ProductId).ToListAsync();
        return new SelectList(products.Select(p => new { p.ProductId, Name = p.ProductName }), "ProductId", "Name", selected);
    }
}
