using System.ComponentModel.DataAnnotations;

namespace RiwaqCafe.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Val_Required")]
    [StringLength(30, MinimumLength = 3, ErrorMessage = "Val_StringLengthRange")]
    [RegularExpression(@"^[a-zA-Z0-9_.]+$", ErrorMessage = "Val_UserNameFormat")]
    [Display(Name = "F_UserName")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Val_Required")]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Val_StringLengthRange")]
    [Display(Name = "F_Password")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "F_RememberMe")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}
