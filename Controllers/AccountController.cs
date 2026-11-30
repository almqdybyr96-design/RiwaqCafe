using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using RiwaqCafe.Data;
using RiwaqCafe.Models;
using RiwaqCafe.ViewModels;

namespace RiwaqCafe.Controllers;

/// <summary>Employee login / logout (cookie authentication).</summary>
public class AccountController : Controller
{
    private readonly CafeDbContext _db;
    private readonly IStringLocalizer<SharedResource> _L;

    public AccountController(CafeDbContext db, IStringLocalizer<SharedResource> localizer)
    {
        _db = db;
        _L = localizer;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.UserName == model.UserName && e.IsActive);
        var verified = employee != null &&
            new PasswordHasher<Employee>().VerifyHashedPassword(employee, employee.PasswordHash, model.Password)
                != PasswordVerificationResult.Failed;

        if (!verified)
        {
            ModelState.AddModelError(string.Empty, _L["Login_Invalid"].Value);
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, employee!.EmployeeId.ToString()),
            new(ClaimTypes.Name, employee.UserName),
            new("FullName", employee.FullName),
            new(ClaimTypes.Role, employee.Role)
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
            new AuthenticationProperties { IsPersistent = model.RememberMe });

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();
}
