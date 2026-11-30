using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using RiwaqCafe.Services;

namespace RiwaqCafe.Models;

public class Category
{
    [Key]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Val_Required")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Val_StringLengthRange")]
    [Display(Name = "F_CategoryNameAr")]
    public string CategoryNameAr { get; set; } = string.Empty;

    [Required(ErrorMessage = "Val_Required")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Val_StringLengthRange")]
    [Display(Name = "F_CategoryNameEn")]
    public string CategoryNameEn { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Val_StringLengthMax")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "F_DescriptionAr")]
    public string? DescriptionAr { get; set; }

    [StringLength(500, ErrorMessage = "Val_StringLengthMax")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "F_DescriptionEn")]
    public string? DescriptionEn { get; set; }

    [Required(ErrorMessage = "Val_Required")]
    [Range(0, 999, ErrorMessage = "Val_Range")]
    [Display(Name = "F_DisplayOrder")]
    public int DisplayOrder { get; set; }

    [StringLength(50, ErrorMessage = "Val_StringLengthMax")]
    [RegularExpression(@"^bi-[a-z0-9-]+$", ErrorMessage = "Val_IconFormat")]
    [Display(Name = "F_Icon")]
    public string? Icon { get; set; }

    [Display(Name = "F_IsDrinkCategory")]
    public bool IsDrinkCategory { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();

    [NotMapped]
    public string CategoryName => Lang.Pick(CategoryNameAr, CategoryNameEn);

    [NotMapped]
    public string Description => Lang.Pick(DescriptionAr, DescriptionEn);
}
