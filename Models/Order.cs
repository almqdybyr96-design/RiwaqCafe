using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RiwaqCafe.Models;

public class Order
{
    [Key]
    public int OrderId { get; set; }

    [Required(ErrorMessage = "Val_Required")]
    [StringLength(20, ErrorMessage = "Val_StringLengthMax")]
    [Display(Name = "F_OrderNumber")]
    public string OrderNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Val_CustomerNameRequired")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Val_StringLengthRange")]
    [RegularExpression(@"^[^0-9<>{}\[\]\\/@#$%^&*=+|~]+$", ErrorMessage = "Val_NameFormat")]
    [Display(Name = "F_CustomerName")]
    public string CustomerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Val_TableRequired")]
    [Range(1, 50, ErrorMessage = "Val_TableRange")]
    [Display(Name = "F_TableNumber")]
    public int TableNumber { get; set; }

    [DataType(DataType.DateTime)]
    [Display(Name = "F_OrderDate")]
    public DateTime OrderDate { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(typeof(decimal), "0", "10000000", ErrorMessage = "Val_Range")]
    [DataType(DataType.Currency)]
    [Display(Name = "F_TotalAmount")]
    public decimal TotalAmount { get; set; }

    [Display(Name = "F_OrderStatus")]
    public OrderStatus OrderStatus { get; set; } = OrderStatus.New;

    [StringLength(300, ErrorMessage = "Val_StringLengthMax")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "F_Notes")]
    public string? Notes { get; set; }

    public ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
}
