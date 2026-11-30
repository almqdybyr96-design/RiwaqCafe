using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace RiwaqCafe.ViewModels;

public class CheckoutViewModel
{
    [Required(ErrorMessage = "Val_CustomerNameRequired")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Val_StringLengthRange")]
    [RegularExpression(@"^[^0-9<>{}\[\]\\/@#$%^&*=+|~]+$", ErrorMessage = "Val_NameFormat")]
    [Display(Name = "F_CustomerName")]
    public string CustomerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Val_TableRequired")]
    [Range(1, 50, ErrorMessage = "Val_TableRange")]
    [Display(Name = "F_TableNumber")]
    public int? TableNumber { get; set; }

    [StringLength(300, ErrorMessage = "Val_StringLengthMax")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "F_Notes")]
    public string? Notes { get; set; }

    [BindNever]
    [ValidateNever]
    public CartViewModel Cart { get; set; } = new();
}
