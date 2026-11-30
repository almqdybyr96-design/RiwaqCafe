namespace RiwaqCafe.ViewModels;

public class CartViewModel
{
    public List<CartLineViewModel> Lines { get; set; } = new();

    public decimal Total => Lines.Where(l => l.IsAvailable).Sum(l => l.Subtotal);

    public int ItemCount => Lines.Sum(l => l.Quantity);

    public bool IsEmpty => Lines.Count == 0;

    public bool HasUnavailable => Lines.Any(l => !l.IsAvailable);
}

public class CartLineViewModel
{
    public string Key { get; set; } = string.Empty;
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public decimal BasePrice { get; set; }
    public int Quantity { get; set; }
    public bool IsAvailable { get; set; }
    public List<CartAddonViewModel> Addons { get; set; } = new();

    public IEnumerable<CartAddonViewModel> SelectedAddons => Addons.Where(a => a.Selected);
    public decimal AddonsPrice => SelectedAddons.Sum(a => a.Price);
    public decimal UnitPrice => BasePrice + AddonsPrice;
    public decimal Subtotal => UnitPrice * Quantity;
}

public class CartAddonViewModel
{
    public int AddonId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public bool Selected { get; set; }
}
