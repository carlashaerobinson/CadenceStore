namespace CadenceStore.Models;

public class HomeIndexViewModel
{
    public List<Look> FeaturedFits { get; set; } = new();
    public List<ClothingItem> FeaturedItems { get; set; } = new();
}
