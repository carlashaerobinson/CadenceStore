using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CadenceStore.Models;

// PLACEHOLDER: owned by Carla-Shae (feat/db-setup). Matches the field list in the project plan.
// If her version is already merged, keep hers and delete this file.
public static class ClothingCategories
{
    public static readonly string[] All = { "Tops", "Bottoms", "Outerwear", "Footwear", "Accessories" };
}

public class ClothingItem
{
    [Key]
    public int ProductId { get; set; }

    [Required(ErrorMessage = "Please enter a name.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter a description.")]
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please choose a category.")]
    public string Category { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter a size.")]
    [StringLength(20)]
    public string Size { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter a color.")]
    [StringLength(30)]
    public string Color { get; set; } = string.Empty;

    [Range(0.01, 100000, ErrorMessage = "Price must be between 0.01 and 100,000.")]
    [Column(TypeName = "decimal(18,2)")]
    [DataType(DataType.Currency)]
    public decimal Price { get; set; }

    [Range(0, 10000, ErrorMessage = "Stock must be between 0 and 10,000.")]
    [Display(Name = "Stock")]
    public int StockQuantity { get; set; }

    [StringLength(300)]
    [Display(Name = "Image URL")]
    public string? ImageUrl { get; set; }

    public ICollection<LookItem> LookItems { get; set; } = new List<LookItem>();
}
