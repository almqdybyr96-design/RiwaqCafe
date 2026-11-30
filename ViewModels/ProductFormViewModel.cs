using System.ComponentModel.DataAnnotations;
using RiwaqCafe.Models;
using RiwaqCafe.Models.Validation;

namespace RiwaqCafe.ViewModels;

/// <summary>
/// Form model for the (scaffolded, then customized) Products Create/Edit pages.
/// Adds the uploaded image file on top of the Product entity fields.
/// </summary>
public class ProductFormViewModel
{
    public const long MaxImageBytes = 2 * 1024 * 1024; // 2 MB
    public const string AllowedImageTypes = ".jpg,.jpeg,.png,.webp";

    public int ProductId { get; set; }

    [Required(ErrorMessage = "Val_ProductNameRequired")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Val_StringLengthRange")]
    [Display(Name = "F_ProductNameAr")]
    public string ProductNameAr { get; set; } = string.Empty;

    [Required(ErrorMessage = "Val_ProductNameRequired")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Val_StringLengthRange")]
    [Display(Name = "F_ProductNameEn")]
    public string ProductNameEn { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Val_StringLengthMax")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "F_DescriptionAr")]
    public string? DescriptionAr { get; set; }

    [StringLength(500, ErrorMessage = "Val_StringLengthMax")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "F_DescriptionEn")]
    public string? DescriptionEn { get; set; }

    [Required(ErrorMessage = "Val_Required")]
    [Range(typeof(decimal), "1", "1000000", ErrorMessage = "Val_PriceRange")]
    [Display(Name = "F_Price")]
    public decimal? Price { get; set; }

    [Required(ErrorMessage = "Val_SelectCategory")]
    [Range(1, int.MaxValue, ErrorMessage = "Val_SelectCategory")]
    [Display(Name = "F_Category")]
    public int? CategoryId { get; set; }

    [Display(Name = "F_IsAvailable")]
    public bool IsAvailable { get; set; } = true;

    [Display(Name = "F_IsFeatured")]
    public bool IsFeatured { get; set; }

    [Display(Name = "F_IsSpecialOffer")]
    public bool IsSpecialOffer { get; set; }

    /// <summary>Current image (kept when no new file is uploaded on Edit).</summary>
    public string? ExistingImageUrl { get; set; }

    [AllowedExtensions(AllowedImageTypes)]
    [MaxFileSize(MaxImageBytes)]
    [Display(Name = "F_ImageFile")]
    public IFormFile? ImageFile { get; set; }

    public static ProductFormViewModel FromEntity(Product p) => new()
    {
        ProductId = p.ProductId,
        ProductNameAr = p.ProductNameAr,
        ProductNameEn = p.ProductNameEn,
        DescriptionAr = p.DescriptionAr,
        DescriptionEn = p.DescriptionEn,
        Price = p.Price,
        CategoryId = p.CategoryId,
        IsAvailable = p.IsAvailable,
        IsFeatured = p.IsFeatured,
        IsSpecialOffer = p.IsSpecialOffer,
        ExistingImageUrl = p.ImageUrl
    };

    public void ApplyTo(Product p)
    {
        p.ProductNameAr = ProductNameAr.Trim();
        p.ProductNameEn = ProductNameEn.Trim();
        p.DescriptionAr = DescriptionAr?.Trim();
        p.DescriptionEn = DescriptionEn?.Trim();
        p.Price = Price ?? 0;
        p.CategoryId = CategoryId ?? 0;
        p.IsAvailable = IsAvailable;
        p.IsFeatured = IsFeatured;
        p.IsSpecialOffer = IsSpecialOffer;
    }
}
