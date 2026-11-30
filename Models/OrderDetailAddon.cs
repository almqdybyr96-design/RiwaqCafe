using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RiwaqCafe.Models;

public class OrderDetailAddon
{
    [Key]
    public int Id { get; set; }

    public int OrderDetailId { get; set; }

    [ForeignKey(nameof(OrderDetailId))]
    public OrderDetail? OrderDetail { get; set; }

    public int AddonId { get; set; }

    [ForeignKey(nameof(AddonId))]
    public ProductAddon? Addon { get; set; }

    /// <summary>Add-on price captured at order time so later price edits don't change old orders.</summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal AdditionalPrice { get; set; }
}
