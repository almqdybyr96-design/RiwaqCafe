using RiwaqCafe.Models;

namespace RiwaqCafe.ViewModels;

public class HomeViewModel
{
    public List<Product> PopularDrinks { get; set; } = new();
    public List<Product> PopularDesserts { get; set; } = new();
    public List<Product> Offers { get; set; } = new();
}
