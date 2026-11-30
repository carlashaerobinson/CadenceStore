using CadenceStore.Data;
using CadenceStore.Helpers;
using CadenceStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CadenceStore.Controllers;

public class ProductsController(ApplicationDbContext context, IWebHostEnvironment env) : Controller
{
    public async Task<IActionResult> Index(string? category, string? size, string? search)
    {
        var query = context.ClothingItems.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category == category);
        if (!string.IsNullOrWhiteSpace(size))
            query = query.Where(p => p.Size == size);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search) || p.Color.Contains(search));

        var sizes = await context.ClothingItems.AsNoTracking()
            .Select(p => p.Size).Distinct().OrderBy(s => s).ToListAsync();

        ViewData["Categories"] = new SelectList(ClothingCategories.All, category);
        ViewData["Sizes"] = new SelectList(sizes, size);
        ViewData["Search"] = search;

        var items = await query.OrderBy(p => p.Category).ThenBy(p => p.Name).ToListAsync();
        return View(items);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var item = await context.ClothingItems
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.ProductId == id);

        if (item == null) return NotFound();
        return View(item);
    }

    [Authorize]
    public IActionResult Create()
    {
        PopulateCategories(null);
        return View(new ClothingItem());
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,Description,Category,Size,Color,Price,StockQuantity,ImageUrl")] ClothingItem item,
        IFormFile? imageFile)
    {
        ValidateItemInputs(item, imageFile);

        if (!ModelState.IsValid)
        {
            PopulateCategories(item.Category);
            return View(item);
        }

        var uploaded = await ImageUploadHelper.SaveAsync(imageFile, env, "products");
        item.ImageUrl = uploaded ?? (item.ImageUrl ?? string.Empty).Trim();

        context.Add(item);
        await context.SaveChangesAsync();

        TempData["Success"] = $"Added {item.Name}.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var item = await context.ClothingItems.FindAsync(id);
        if (item == null) return NotFound();

        PopulateCategories(item.Category);
        return View(item);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("ProductId,Name,Description,Category,Size,Color,Price,StockQuantity,ImageUrl")] ClothingItem item,
        IFormFile? imageFile)
    {
        if (id != item.ProductId) return NotFound();

        ValidateItemInputs(item, imageFile);

        if (!ModelState.IsValid)
        {
            PopulateCategories(item.Category);
            return View(item);
        }

        var uploaded = await ImageUploadHelper.SaveAsync(imageFile, env, "products");
        item.ImageUrl = uploaded ?? (item.ImageUrl ?? string.Empty).Trim();

        try
        {
            context.Update(item);
            await context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await context.ClothingItems.AnyAsync(p => p.ProductId == id)) return NotFound();
            throw;
        }

        TempData["Success"] = $"Updated {item.Name}.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var item = await context.ClothingItems
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.ProductId == id);

        if (item == null) return NotFound();
        return View(item);
    }

    [Authorize]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await context.ClothingItems.FindAsync(id);
        if (item == null) return NotFound();

        context.ClothingItems.Remove(item);
        await context.SaveChangesAsync();

        TempData["Success"] = $"Removed {item.Name}.";
        return RedirectToAction(nameof(Index));
    }

    private void PopulateCategories(string? selected) =>
        ViewData["Categories"] = new SelectList(ClothingCategories.All, selected);

    private void ValidateItemInputs(ClothingItem item, IFormFile? imageFile)
    {
        if (!string.IsNullOrEmpty(item.Category) && !ClothingCategories.All.Contains(item.Category))
            ModelState.AddModelError(nameof(item.Category), "Pick a category from the list.");

        var hasUpload = imageFile != null && imageFile.Length > 0;
        if (hasUpload)
        {
            // An uploaded file replaces ImageUrl, so clear any empty-path [Required] error when one is attached.
            ModelState.Remove(nameof(item.ImageUrl));
        }
        else if (!string.IsNullOrWhiteSpace(item.ImageUrl) && !IsValidImageSource(item.ImageUrl.Trim()))
        {
            ModelState.AddModelError(nameof(item.ImageUrl), "Enter an https:// URL or a /images/... path.");
        }

        var imageError = ImageUploadHelper.Validate(imageFile);
        if (imageError != null) ModelState.AddModelError(nameof(item.ImageUrl), imageError);
    }

    private static bool IsValidImageSource(string value)
    {
        if (value.StartsWith("/images/", StringComparison.OrdinalIgnoreCase))
            return true;

        return Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
               (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}
