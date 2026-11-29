using CadenceStore.Data;
using CadenceStore.Helpers;
using CadenceStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CadenceStore.Controllers;

// 'Get the Look' lookbook. Browsing is public; Create/Edit/Delete require login.
public class LooksController(ApplicationDbContext context, IWebHostEnvironment env) : Controller
{
    private const string DefaultCoverImageUrl = "/images/looks/placeholder.jpg";

    // READ (all looks with their linked items)
    public async Task<IActionResult> Index()
    {
        var looks = await context.Looks
            .AsNoTracking()
            .Include(l => l.LookItems).ThenInclude(li => li.ClothingItem)
            .OrderBy(l => l.Title)
            .ToListAsync();
        return View(looks);
    }

    // READ (single look: photo + every featured piece + 'Shop Full Look' total)
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var look = await context.Looks
            .AsNoTracking()
            .Include(l => l.LookItems).ThenInclude(li => li.ClothingItem)
            .FirstOrDefaultAsync(l => l.LookId == id);

        if (look == null) return NotFound();
        return View(look);
    }

    // CREATE (form)
    [Authorize]
    public async Task<IActionResult> Create()
    {
        var vm = new LookFormViewModel();
        await LoadAvailableItemsAsync(vm);
        return View(vm);
    }

    // CREATE (save)
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LookFormViewModel vm, IFormFile? coverFile)
    {
        var validIds = await ValidateLookInputAsync(vm, coverFile);

        if (!ModelState.IsValid)
        {
            await LoadAvailableItemsAsync(vm);
            return View(vm);
        }

        var uploaded = await ImageUploadHelper.SaveAsync(coverFile, env, "looks");

        var look = new Look
        {
            Title = vm.Title,
            StyleTag = vm.StyleTag,
            Description = vm.Description,
            CoverImageUrl = ResolveCoverImageUrl(uploaded, vm.CoverImageUrl)
        };
        foreach (var productId in validIds)
            look.LookItems.Add(new LookItem { ProductId = productId });

        context.Looks.Add(look);
        await context.SaveChangesAsync();

        TempData["Success"] = $"Look '{look.Title}' was created.";
        return RedirectToAction(nameof(Details), new { id = look.LookId });
    }

    // UPDATE (form)
    [Authorize]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var look = await context.Looks
            .AsNoTracking()
            .Include(l => l.LookItems)
            .FirstOrDefaultAsync(l => l.LookId == id);
        if (look == null) return NotFound();

        var vm = new LookFormViewModel
        {
            LookId = look.LookId,
            Title = look.Title,
            StyleTag = look.StyleTag,
            Description = look.Description,
            CoverImageUrl = look.CoverImageUrl,
            SelectedItemIds = look.LookItems.Select(li => li.ProductId).ToList()
        };
        await LoadAvailableItemsAsync(vm);
        return View(vm);
    }

    // UPDATE (save): updates the Look and re-syncs which items are linked
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, LookFormViewModel vm, IFormFile? coverFile)
    {
        if (id != vm.LookId) return NotFound();

        var look = await context.Looks
            .Include(l => l.LookItems)
            .FirstOrDefaultAsync(l => l.LookId == id);
        if (look == null) return NotFound();

        var validIds = await ValidateLookInputAsync(vm, coverFile);

        if (!ModelState.IsValid)
        {
            await LoadAvailableItemsAsync(vm);
            return View(vm);
        }

        var uploaded = await ImageUploadHelper.SaveAsync(coverFile, env, "looks");

        look.Title = vm.Title;
        look.StyleTag = vm.StyleTag;
        look.Description = vm.Description;
        look.CoverImageUrl = ResolveCoverImageUrl(uploaded, vm.CoverImageUrl);

        // Remove links that were unticked, add links that were newly ticked.
        var toRemove = look.LookItems.Where(li => !validIds.Contains(li.ProductId)).ToList();
        context.LookItems.RemoveRange(toRemove);

        var existing = look.LookItems.Select(li => li.ProductId).ToHashSet();
        foreach (var productId in validIds.Where(pid => !existing.Contains(pid)))
            look.LookItems.Add(new LookItem { LookId = look.LookId, ProductId = productId });

        await context.SaveChangesAsync();

        TempData["Success"] = $"Look '{look.Title}' was updated.";
        return RedirectToAction(nameof(Details), new { id = look.LookId });
    }

    // DELETE (confirmation page)
    [Authorize]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var look = await context.Looks
            .AsNoTracking()
            .Include(l => l.LookItems).ThenInclude(li => li.ClothingItem)
            .FirstOrDefaultAsync(l => l.LookId == id);

        if (look == null) return NotFound();
        return View(look);
    }

    // DELETE (execute). The clothing items themselves are kept; only the Look and its links are removed.
    [Authorize]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var look = await context.Looks.FindAsync(id);
        if (look == null) return NotFound();

        context.Looks.Remove(look);
        await context.SaveChangesAsync();

        TempData["Success"] = $"Look '{look.Title}' was deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<List<int>> ValidateLookInputAsync(LookFormViewModel vm, IFormFile? coverFile)
    {
        var coverError = ImageUploadHelper.Validate(coverFile);
        if (coverError != null) ModelState.AddModelError(nameof(vm.CoverImageUrl), coverError);

        var validIds = await GetValidIdsAsync(vm.SelectedItemIds);
        if (validIds.Count == 0)
            ModelState.AddModelError(nameof(vm.SelectedItemIds), "Select at least one clothing item for this look.");

        return validIds;
    }

    private static string ResolveCoverImageUrl(string? uploaded, string? coverImageUrl) =>
        uploaded ?? (!string.IsNullOrWhiteSpace(coverImageUrl) ? coverImageUrl.Trim() : DefaultCoverImageUrl);

    private async Task LoadAvailableItemsAsync(LookFormViewModel vm) =>
        vm.AvailableItems = await context.ClothingItems
            .AsNoTracking()
            .OrderBy(p => p.Category).ThenBy(p => p.Name)
            .ToListAsync();

    // Keeps only ids that really exist in the catalog (guards against tampered form posts).
    private async Task<List<int>> GetValidIdsAsync(List<int> ids)
    {
        var distinct = ids.Distinct().ToList();
        return await context.ClothingItems
            .Where(p => distinct.Contains(p.ProductId))
            .Select(p => p.ProductId)
            .ToListAsync();
    }
}
