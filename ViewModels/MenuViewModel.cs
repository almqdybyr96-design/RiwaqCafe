using RiwaqCafe.Models;

namespace RiwaqCafe.ViewModels;

public class MenuViewModel
{
    public List<Category> Categories { get; set; } = new();
    public int? SelectedCategoryId { get; set; }
    public string? Query { get; set; }
    public List<Product> Offers { get; set; } = new();
    public List<MenuSection> Sections { get; set; } = new();
    public int ResultCount => Offers.Count + Sections.Sum(s => s.Products.Count);
}

public class MenuSection
{
    public Category Category { get; set; } = null!;
    public List<Product> Products { get; set; } = new();
}
