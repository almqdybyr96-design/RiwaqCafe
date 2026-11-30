using System.ComponentModel.DataAnnotations;

namespace RiwaqCafe.Models;

/// <summary>Café staff account used for the employee dashboard and the admin section.</summary>
public class Employee
{
    [Key]
    public int EmployeeId { get; set; }

    [Required(ErrorMessage = "Val_Required")]
    [StringLength(30, MinimumLength = 3, ErrorMessage = "Val_StringLengthRange")]
    [RegularExpression(@"^[a-zA-Z0-9_.]+$", ErrorMessage = "Val_UserNameFormat")]
    [Display(Name = "F_UserName")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Val_Required")]
    [StringLength(100, ErrorMessage = "Val_StringLengthMax")]
    [Display(Name = "F_FullName")]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>"Admin" (full management) or "Employee" (orders only).</summary>
    [Required]
    [StringLength(20)]
    public string Role { get; set; } = Roles.Employee;

    public bool IsActive { get; set; } = true;
}

public static class Roles
{
    public const string Admin = "Admin";
    public const string Employee = "Employee";
    public const string Staff = Admin + "," + Employee;
}
