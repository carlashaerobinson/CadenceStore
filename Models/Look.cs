using System.ComponentModel.DataAnnotations;

namespace CadenceStore.Models;

// PLACEHOLDER: owned by Carla-Shae (feat/db-setup).
public class Look
{
    [Key]
    public int LookId { get; set; }

    [Required, StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(50)]
    [Display(Name = "Style Tag")]
    public string StyleTag { get; set; } = string.Empty;

    [Required, StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [StringLength(300)]
    [Display(Name = "Cover Image URL")]
    public string? CoverImageUrl { get; set; }

    public ICollection<LookItem> LookItems { get; set; } = new List<LookItem>();
}
