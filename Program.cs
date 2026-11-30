using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using RiwaqCafe;
using RiwaqCafe.Data;
using RiwaqCafe.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- Database (Entity Framework Core – Code First, SQL Server) ----------
builder.Services.AddDbContext<CafeDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("RiwaqCafeDb")));

// ---------- Localization (Arabic default + English) ----------
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

builder.Services
    .AddControllersWithViews(options =>
    {
        // Only explicit [Required] attributes (with translated messages) are used.
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    })
    .AddViewLocalization(LanguageViewLocationExpanderFormat.Suffix)
    .AddDataAnnotationsLocalization(options =>
    {
        // All Data Annotation messages and [Display] names come from SharedResource.*.resx
        options.DataAnnotationLocalizerProvider = (type, factory) => factory.Create(typeof(SharedResource));
    });

// Translate the built-in model binding messages (e.g. "The value 'abc' is not valid").
builder.Services.AddOptions<MvcOptions>().Configure<IStringLocalizerFactory>((options, factory) =>
{
    var L = factory.Create(typeof(SharedResource));
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(field => L["Val_ValueMissing", field]);
    messages.SetMissingBindRequiredValueAccessor(field => L["Val_ValueMissing", field]);
    messages.SetMissingKeyOrValueAccessor(() => L["Val_InvalidGeneric"]);
    messages.SetMissingRequestBodyRequiredValueAccessor(() => L["Val_InvalidGeneric"]);
    messages.SetAttemptedValueIsInvalidAccessor((value, field) => L["Val_InvalidValue", value, field]);
    messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => L["Val_InvalidValueOnly", value]);
    messages.SetUnknownValueIsInvalidAccessor(field => L["Val_InvalidForField", field]);
    messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => L["Val_InvalidGeneric"]);
    messages.SetValueIsInvalidAccessor(value => L["Val_InvalidValueOnly", value]);
    messages.SetValueMustBeANumberAccessor(field => L["Val_MustBeNumber", field]);
    messages.SetNonPropertyValueMustBeANumberAccessor(() => L["Val_InvalidGeneric"]);
});

var supportedCultures = new[] { CreateCulture("ar"), CreateCulture("en") };
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture(supportedCultures[0], supportedCultures[0]);
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
    // The language chosen with the switcher is stored in a cookie for one year.
    // The browser's Accept-Language header is ignored so Arabic stays the default.
    options.RequestCultureProviders = new List<IRequestCultureProvider>
    {
        new QueryStringRequestCultureProvider(),
        new CookieRequestCultureProvider()
    };
});

// ---------- Session (shopping cart) ----------
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(3);
    options.Cookie.Name = ".Riwaq.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddHttpContextAccessor();

// ---------- Employee authentication (cookie) + role-based authorization ----------
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = ".Riwaq.Staff";
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(12);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();

// ---------- Application services ----------
var cafeSettings = builder.Configuration.GetSection("Cafe").Get<CafeSettings>() ?? new CafeSettings();
builder.Services.AddSingleton(cafeSettings);
builder.Services.AddSingleton<SitePhotos>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IImageService, ImageService>();

var app = builder.Build();

// Apply Code First migrations and insert the café menu (only once).
await DbSeeder.SeedAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRequestLocalization();

app.UseRouting();

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

// Arabic/English cultures that keep Western digits and "." as the decimal separator,
// so prices and form values behave the same in both languages.
static CultureInfo CreateCulture(string name)
{
    var culture = new CultureInfo(name);
    culture.NumberFormat = (NumberFormatInfo)CultureInfo.InvariantCulture.NumberFormat.Clone();
    return culture;
}
