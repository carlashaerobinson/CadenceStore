using System.ComponentModel.DataAnnotations;

namespace CadenceStore.Models;

// Used by LooksController Create/Edit so the form can carry the checkbox selection.
public class LookFormViewModel
{
    public int LookId { get; set; }

    [Required(ErrorMessage = "Please enter a title.")]
    [StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter a style tag (e.g. Streetwear).")]
    [StringLength(50)]
    [Display(Name = "Style Tag")]
    public string StyleTag { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter a description.")]
    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [StringLength(300)]
    [Display(Name = "Cover Image URL")]
    public string? CoverImageUrl { get; set; }

    public List<int> SelectedItemIds { get; set; } = new();

    // Filled by the controller for the checkbox list; never posted back.
    public List<ClothingItem> AvailableItems { get; set; } = new();
}
