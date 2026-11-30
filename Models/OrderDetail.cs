using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RiwaqCafe.Models;

public class OrderDetail
{
    [Key]
    public int OrderDetailId { get; set; }

    public int OrderId { get; set; }

    [ForeignKey(nameof(OrderId))]
    public Order? Order { get; set; }

    public int ProductId { get; set; }

    [ForeignKey(nameof(ProductId))]
    public Product? Product { get; set; }

    [Range(1, 50, ErrorMessage = "Val_QuantityRange")]
    [Display(Name = "F_Quantity")]
    public int Quantity { get; set; }

    /// <summary>Price of ONE unit including its selected add-ons, captured at order time.</summary>
    [Column(TypeName = "decimal(18,2)")]
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Val_Range")]
    [Display(Name = "F_UnitPrice")]
    public decimal UnitPrice { get; set; }

    /// <summary>UnitPrice × Quantity.</summary>
    [Column(TypeName = "decimal(18,2)")]
    [Range(typeof(decimal), "0", "10000000", ErrorMessage = "Val_Range")]
    [Display(Name = "F_Subtotal")]
    public decimal Subtotal { get; set; }

    public ICollection<OrderDetailAddon> OrderDetailAddons { get; set; } = new List<OrderDetailAddon>();
}
