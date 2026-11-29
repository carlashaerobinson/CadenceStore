using CadenceStore.Data;
using CadenceStore.Helpers;
using CadenceStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CadenceStore.Controllers;

// Clothing catalog CRUD. Browsing (Index/Details) is public; Create/Edit/Delete require login.
public class ProductsController(ApplicationDbContext context, IWebHostEnvironment env) : Controller
{
    // READ (list) with category / size / text filtering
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

    // READ (single item), also shows which Looks feature this piece
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var item = await context.ClothingItems
            .AsNoTracking()
            .Include(p => p.LookItems).ThenInclude(li => li.Look)
            .FirstOrDefaultAsync(p => p.ProductId == id);

        if (item == null) return NotFound();
        return View(item);
    }

    // CREATE (form)
    [Authorize]
    public IActionResult Create()
    {
        PopulateCategories(null);
        return View(new ClothingItem());
    }

    // CREATE (save)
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
        item.ImageUrl = uploaded ?? item.ImageUrl.Trim();

        context.Add(item);
        await context.SaveChangesAsync();

        TempData["Success"] = $"'{item.Name}' was added to the catalog.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE (form)
    [Authorize]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var item = await context.ClothingItems.FindAsync(id);
        if (item == null) return NotFound();

        PopulateCategories(item.Category);
        return View(item);
    }

    // UPDATE (save)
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
        item.ImageUrl = uploaded ?? item.ImageUrl.Trim();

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

        TempData["Success"] = $"'{item.Name}' was updated.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE (confirmation page)
    [Authorize]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var item = await context.ClothingItems
            .AsNoTracking()
            .Include(p => p.LookItems).ThenInclude(li => li.Look)
            .FirstOrDefaultAsync(p => p.ProductId == id);

        if (item == null) return NotFound();
        return View(item);
    }

    // DELETE (execute). Join rows in LookItems are removed by cascade delete.
    [Authorize]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await context.ClothingItems.FindAsync(id);
        if (item == null) return NotFound();

        context.ClothingItems.Remove(item);
        await context.SaveChangesAsync();

        TempData["Success"] = $"'{item.Name}' was deleted.";
        return RedirectToAction(nameof(Index));
    }

    private void PopulateCategories(string? selected) =>
        ViewData["Categories"] = new SelectList(ClothingCategories.All, selected);

    private void ValidateItemInputs(ClothingItem item, IFormFile? imageFile)
    {
        if (!string.IsNullOrEmpty(item.Category) && !ClothingCategories.All.Contains(item.Category))
            ModelState.AddModelError(nameof(item.Category), "Please choose a category from the list.");

        // An uploaded file replaces ImageUrl, so clear any empty-path [Required] error when one is attached.
        if (imageFile != null && imageFile.Length > 0)
            ModelState.Remove(nameof(item.ImageUrl));

        var imageError = ImageUploadHelper.Validate(imageFile);
        if (imageError != null) ModelState.AddModelError(nameof(item.ImageUrl), imageError);
    }
}
