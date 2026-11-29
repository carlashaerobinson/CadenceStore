namespace CadenceStore.Models;

// PLACEHOLDER: owned by Carla-Shae (feat/db-setup). Join entity: composite key set in ApplicationDbContext.
public class LookItem
{
    public int LookId { get; set; }
    public Look Look { get; set; } = null!;

    public int ProductId { get; set; }
    public ClothingItem ClothingItem { get; set; } = null!;
}
