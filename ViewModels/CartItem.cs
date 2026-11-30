using System.Text.Json.Serialization;

namespace RiwaqCafe.ViewModels;

/// <summary>
/// What is stored in the Session for each cart line. Only ids and quantities are kept;
/// names and prices are always re-read from the database so they cannot be tampered with
/// and so they follow the currently selected language.
/// </summary>
public class CartItem
{
    public int ProductId { get; set; }

    public int Quantity { get; set; }

    public List<int> AddonIds { get; set; } = new();

    [JsonIgnore]
    public string Key => BuildKey(ProductId, AddonIds);

    public static string BuildKey(int productId, IEnumerable<int> addonIds) =>
        productId + ":" + string.Join("-", addonIds.Distinct().OrderBy(a => a));
}
