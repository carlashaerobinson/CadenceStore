namespace CadenceStore.Models;

public class ProductsIndexViewModel
{
    public List<ClothingItem> Items { get; set; } = new();
    public List<Look> FeaturedFits { get; set; } = new();
    public int CartCount { get; set; }
}
