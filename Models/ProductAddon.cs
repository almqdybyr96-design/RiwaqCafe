using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using RiwaqCafe.Services;

namespace RiwaqCafe.Models;

public class ProductAddon
{
    [Key]
    public int AddonId { get; set; }

    [Required(ErrorMessage = "Val_Required")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Val_StringLengthRange")]
    [Display(Name = "F_AddonNameAr")]
    public string AddonNameAr { get; set; } = string.Empty;

    [Required(ErrorMessage = "Val_Required")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Val_StringLengthRange")]
    [Display(Name = "F_AddonNameEn")]
    public string AddonNameEn { get; set; } = string.Empty;

    [Required(ErrorMessage = "Val_Required")]
    [Column(TypeName = "decimal(18,2)")]
    [Range(typeof(decimal), "0", "100000", ErrorMessage = "Val_AddonPriceRange")]
    [DataType(DataType.Currency)]
    [Display(Name = "F_AdditionalPrice")]
    public decimal AdditionalPrice { get; set; }

    [Required(ErrorMessage = "Val_SelectProduct")]
    [Display(Name = "F_Product")]
    [Range(1, int.MaxValue, ErrorMessage = "Val_SelectProduct")]
    public int ProductId { get; set; }

    [ForeignKey(nameof(ProductId))]
    public Product? Product { get; set; }

    public ICollection<OrderDetailAddon> OrderDetailAddons { get; set; } = new List<OrderDetailAddon>();

    [NotMapped]
    public string AddonName => Lang.Pick(AddonNameAr, AddonNameEn);
}
