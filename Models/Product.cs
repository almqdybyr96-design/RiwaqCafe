using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using RiwaqCafe.Services;

namespace RiwaqCafe.Models;

public class Product
{
    [Key]
    public int ProductId { get; set; }

    [Required(ErrorMessage = "Val_Required")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Val_StringLengthRange")]
    [Display(Name = "F_ProductNameAr")]
    public string ProductNameAr { get; set; } = string.Empty;

    [Required(ErrorMessage = "Val_Required")]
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
    [Column(TypeName = "decimal(18,2)")]
    [Range(typeof(decimal), "1", "1000000", ErrorMessage = "Val_PriceRange")]
    [DataType(DataType.Currency)]
    [Display(Name = "F_Price")]
    public decimal Price { get; set; }

    [Required(ErrorMessage = "Val_ImageRequired")]
    [StringLength(300, ErrorMessage = "Val_StringLengthMax")]
    [DataType(DataType.ImageUrl)]
    [Display(Name = "F_Image")]
    public string ImageUrl { get; set; } = string.Empty;

    [Required(ErrorMessage = "Val_SelectCategory")]
    [Display(Name = "F_Category")]
    [Range(1, int.MaxValue, ErrorMessage = "Val_SelectCategory")]
    public int CategoryId { get; set; }

    [ForeignKey(nameof(CategoryId))]
    public Category? Category { get; set; }

    [Display(Name = "F_IsAvailable")]
    public bool IsAvailable { get; set; } = true;

    [Display(Name = "F_IsFeatured")]
    public bool IsFeatured { get; set; }

    /// <summary>Combo / special-offer items are stored as products flagged with this value
    /// so they can be ordered like any other item but are displayed in their own section.</summary>
    [Display(Name = "F_IsSpecialOffer")]
    public bool IsSpecialOffer { get; set; }

    public ICollection<ProductAddon> Addons { get; set; } = new List<ProductAddon>();

    public ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();

    [NotMapped]
    public string ProductName => Lang.Pick(ProductNameAr, ProductNameEn);

    [NotMapped]
    public string Description => Lang.Pick(DescriptionAr, DescriptionEn);
}
