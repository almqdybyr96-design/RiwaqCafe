# رِواق | Riwaq Café – Online Menu & Order Management System

ASP.NET Core MVC (.NET 8) · C# · Entity Framework Core (Code First) · SQL Server · Razor · Bootstrap 5 (LTR + RTL) · Arabic / English

Customers browse the bilingual menu, choose add-ons, build a cart and place an order for their table.
Employees log in to a live dashboard (AJAX polling every 5 s with a visual and sound alert) and move each order through
**New → Accepted (Pending) → Preparing → Ready → Completed** (or **Cancelled**). Admins manage products, categories,
images, prices, availability, add-ons and orders.

> **Quick look without Visual Studio:** open `Preview/index.html` (double-click) to browse an interactive preview of the
> site – home, menu, cart, checkout and the staff dashboard, in Arabic and English. Orders there are demo-only (kept in the browser).

---

## 1. Requirements

| Tool | Version |
|---|---|
| Visual Studio 2022 (17.8 or newer) with the **ASP.NET and web development** workload | – |
| .NET SDK | 8.0 |
| SQL Server **LocalDB** (installed with Visual Studio) or SQL Server Express / Developer | 2019+ |
| Internet connection on first run | NuGet packages, Bootstrap/fonts CDN |

## 2. Run the project in Visual Studio

1. Open **`RiwaqCafe.sln`**.
2. (Optional) Change the connection string in `RiwaqCafe/appsettings.json` → `ConnectionStrings:RiwaqCafeDb`.
   The default uses LocalDB:
   `Server=(localdb)\MSSQLLocalDB;Database=RiwaqCafeDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True`
   For SQL Server Express use `Server=.\SQLEXPRESS;...`.
3. **Build → Rebuild Solution** (NuGet packages are restored automatically).
4. **Create the database with Code First migrations** – *Tools → NuGet Package Manager → Package Manager Console*:

   ```powershell
   Add-Migration InitialCreate
   Update-Database
   ```

   Same thing with the .NET CLI (from the `RiwaqCafe` project folder):

   ```bash
   dotnet tool install --global dotnet-ef
   dotnet ef migrations add InitialCreate
   dotnet ef database update
   ```

5. Press **F5**. On start-up the app applies any pending migration and **seeds the database once**
   (9 categories, 67 menu items, 5 special-offer combos, product add-ons and 2 staff accounts).
   Seeding checks for existing data first, so nothing is duplicated on later runs.

> If you forget step 4 the app stops with a clear message telling you to run `Add-Migration InitialCreate`.

### Staff accounts (seeded)

| Role | Username | Password | Access |
|---|---|---|---|
| Admin (manager) | `admin` | `Riwaq@2026` | Dashboard, orders, products, categories, add-ons |
| Employee (barista) | `staff` | `Staff@2026` | Dashboard and orders only |

Passwords are stored hashed (`PasswordHasher<T>`). Change them before using the system for real.

---

## 3. Where each academic requirement lives

### A. HTML template → MVC
* Layout page: `Views/Shared/_Layout.cshtml` (customer site) and `Areas/Admin/Views/Shared/_AdminLayout.cshtml` (staff).
* Repeated parts as partial views: `_Navbar`, `_Footer`, `_Head`, `_LanguageSwitcher`, `_Toasts`, `_ProductCard`,
  `_PageHeader`, `_AdminSidebar`, `_StatusBadge`, `_OrderItems`.
* Static assets: `wwwroot/css`, `wwwroot/js`, `wwwroot/images/products`, `wwwroot/images/branding`.

> **Template note:** the design in this project was built for the Riwaq brand directly (no third-party template
> was downloaded). If your course requires a downloaded template, pick any free 3+ page café template
> (for example from ThemeWagon / HTML Codex / Free-CSS), keep its HTML structure inside the existing views
> and partials, copy its CSS/JS into `wwwroot`, and credit it in your report.

### B. Code First database (`Models/`, `Data/CafeDbContext.cs`)

| Table | Key columns |
|---|---|
| Categories | CategoryId (PK), CategoryNameAr, CategoryNameEn, DescriptionAr, DescriptionEn, DisplayOrder, Icon, IsDrinkCategory |
| Products | ProductId (PK), ProductNameAr, ProductNameEn, DescriptionAr, DescriptionEn, Price, ImageUrl, CategoryId (FK), IsAvailable, IsFeatured, IsSpecialOffer |
| Orders | OrderId (PK), OrderNumber (unique), CustomerName, TableNumber, OrderDate, TotalAmount, OrderStatus, Notes |
| OrderDetails | OrderDetailId (PK), OrderId (FK), ProductId (FK), Quantity, UnitPrice, Subtotal |
| ProductAddons | AddonId (PK), AddonNameAr, AddonNameEn, AdditionalPrice, ProductId (FK) |
| OrderDetailAddons | Id (PK), OrderDetailId (FK), AddonId (FK), AdditionalPrice |
| Employees | EmployeeId (PK), UserName (unique), FullName, PasswordHash, Role, IsActive |

Relationships (Fluent API in `CafeDbContext.OnModelCreating`):
Category 1-* Product (restrict) · Product 1-* ProductAddon (cascade) · Order 1-* OrderDetail (cascade) ·
Product 1-* OrderDetail (restrict) · OrderDetail 1-* OrderDetailAddon (cascade) · ProductAddon 1-* OrderDetailAddon (restrict).

`OrderDetail.UnitPrice` = product price + selected add-ons for one unit; `Subtotal` = UnitPrice × Quantity.
Add-on prices are also copied into `OrderDetailAddons.AdditionalPrice`, so later price changes never alter old orders.
Special offers are stored as products with `IsSpecialOffer = true` in the "Special Offers & Combos" category, so they can be
ordered like any item but are displayed in their own section.

### C. MVC scaffolding
The CRUD controllers and views in `Areas/Admin` (**Categories, Products, ProductAddons, Orders**) follow the output of
*Add → New Scaffolded Item → MVC Controller with views, using Entity Framework* and were then customized
(Admin area, authorization, bilingual fields, image upload, delete protection, café styling).

To demonstrate the scaffolder itself (e.g. in a lab), you can generate a fresh copy into a temporary folder:

```bash
dotnet tool install --global dotnet-aspnet-codegenerator
cd RiwaqCafe
dotnet aspnet-codegenerator controller -name CategoriesController -m Category -dc RiwaqCafe.Data.CafeDbContext --relativeFolderPath Scaffolded/Controllers --useDefaultLayout --referenceScriptLibraries
```

(In Visual Studio: right-click a folder → *Add → New Scaffolded Item…* → *MVC Controller with views, using Entity Framework*
→ Model `Category`, Data context `CafeDbContext`.) Delete the temporary copy afterwards so the controller names don't clash.

### D. Server-side validation
* Data Annotations on the models and view models: `[Required]`, `[StringLength]`, `[Range]`, `[RegularExpression]`, `[DataType]`
  plus custom `[AllowedExtensions]` and `[MaxFileSize]` (`Models/Validation`) for product images (.jpg .jpeg .png .webp, ≤ 2 MB).
* Every POST action checks `ModelState.IsValid`; `OrderService` re-validates the cart (product exists and is available,
  add-ons belong to the product, quantity 1–50, total > 0) before saving.
* Errors are shown with `asp-validation-for` / `asp-validation-summary`; all messages come from the `.resx` files,
  so they appear in the selected language. jQuery Validation is only an extra layer.

---

## 4. Bilingual support (Arabic default, English)
* `RequestLocalization` with cultures **ar** (default) and **en**; the language switcher in the navbar stores the choice in
  the `.AspNetCore.Culture` cookie for one year, so it survives navigation and future visits. The cart lives in the Session
  and is unaffected by switching languages.
* Interface text: `Resources/SharedResource.ar.resx` and `SharedResource.en.resx` (≈300 keys) via `IStringLocalizer<SharedResource>`.
  Data Annotation messages and `[Display]` names are localized from the same files.
* Database content: separate Ar/En columns; `Lang.Pick()` returns the right one for the current culture.
* Layout: `<html dir="rtl|ltr">`, Bootstrap RTL stylesheet in Arabic, CSS logical properties, Cairo font for Arabic and
  Poppins / Playfair Display for English. Prices stay in Yemeni Riyals (ر.ي / YER) in both languages.

## 5. Images – real photos
Every menu item (72) and the home/About pages use **real photos from [Pexels](https://www.pexels.com)** (free to use under the
Pexels license). They are linked from Pexels' image CDN, so the PC running the site needs internet to show them.
The full list (item → Pexels photo page) is in **`الصور - PHOTOS.txt`**.

* **Backup:** each item also has its own drawing in `wwwroot/images/products/<item>.svg`. If a photo can't load
  (offline, blocked), the drawing is shown automatically (`data-fb` + `site.js`).
* **Your own photos:** save a photo with the item's key, e.g. `cappuccino.jpg`, in `wwwroot/images/products/` (or `hero.jpg`,
  `interior-1.jpg` … in `wwwroot/images/branding/`) and restart – it replaces the online photo (`Services/SitePhotos.cs`,
  `DbSeeder`). The key is the part after `#` in each product's `ImageUrl`. Photos can also be uploaded from *Admin → Products → Edit*.
* A few photos are close matches rather than exact (marked `(*)` in the list: strawberry matcha, sahlab, milk tea, karak, Lotus
  milkshake, two combos) – replacing those with real café photos is recommended.
* **Logo:** put your real logo in `wwwroot/images/branding/` and set `Cafe:LogoPath` in `appsettings.json` (e.g. `/images/branding/logo.png`).

## 6. Project structure

```
RiwaqCafe/
├─ Areas/Admin/            Dashboard, Orders, Products, Categories, ProductAddons (controllers + views)
├─ Controllers/            Home, Menu, Cart, Checkout, Account
├─ Data/                   CafeDbContext, DbSeeder, SeedData (full menu)
├─ Models/                 Entities + Validation attributes
├─ ViewModels/             Cart, Checkout, Menu, Home, Dashboard, Login, ProductForm
├─ Services/               CartService (Session), OrderService, ImageService, Lang, CafeSettings
├─ Resources/              SharedResource.ar.resx / SharedResource.en.resx
├─ Views/                  Customer pages + shared layout/partials
└─ wwwroot/                css, js, images/products, images/branding
```

## 7. Test checklist
1. Home → *Explore Our Menu*; filter by category; search "لاتيه" or "latte".
2. Add *Cappuccino* → the extras window opens; tick *Extra Espresso Shot*; set quantity 2 → total updates.
3. Cart: +/−, remove, edit extras, totals recalculate; switch language → cart stays intact.
4. Admin → mark a product unavailable → it shows "Unavailable" and cannot be added/checked out.
5. Checkout with an empty name or table 99 → validation messages (both languages, also with JavaScript disabled).
6. Confirm order → order number (e.g. `RW-261129-4821`) is displayed.
7. In another browser, log in as `staff` → the order appears within 5 s with an alert; Accept → Preparing → Ready → Completed.
   The customer's confirmation page updates its status automatically.
8. Admin CRUD: create/edit/delete a category, product (with image upload), add-on and order.

## 8. Troubleshooting
* *"No Entity Framework migrations were found"* → run `Add-Migration InitialCreate` then `Update-Database`.
* *Cannot connect to (localdb)\MSSQLLocalDB* → run `sqllocaldb start MSSQLLocalDB`, or point the connection string to SQL Express.
* *Page shows without styles* → Bootstrap, icons and fonts load from CDNs (jsDelivr, Google Fonts); check the internet connection.
* To reset all data: `Drop-Database` then `Update-Database` and run again (the seeder refills it).
