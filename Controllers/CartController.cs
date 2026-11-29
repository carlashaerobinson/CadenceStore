using CadenceStore.Data;
using CadenceStore.Helpers;
using CadenceStore.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CadenceStore.Controllers;

public class CartController(ApplicationDbContext context) : Controller
{
    public async Task<IActionResult> Index()
    {
        var entries = CartSessionHelper.GetEntries(HttpContext.Session);
        if (entries.Count == 0) return View(new List<CartItemViewModel>());

        var ids = entries.Select(e => e.ProductId).Distinct().ToList();
        var products = await context.ClothingItems
            .AsNoTracking()
            .Where(p => ids.Contains(p.ProductId))
            .ToDictionaryAsync(p => p.ProductId);

        var items = new List<CartItemViewModel>();
        var cleaned = new List<CartEntry>();

        foreach (var entry in entries)
        {
            if (!products.TryGetValue(entry.ProductId, out var product) || product.StockQuantity <= 0)
                continue;

            var qty = Math.Clamp(entry.Quantity, 1, product.StockQuantity);
            cleaned.Add(new CartEntry(product.ProductId, qty));
            items.Add(new CartItemViewModel
            {
                ProductId = product.ProductId,
                Name = product.Name,
                Category = product.Category,
                Size = product.Size,
                Color = product.Color,
                ImageUrl = product.ImageUrl,
                UnitPrice = product.Price,
                StockQuantity = product.StockQuantity,
                Quantity = qty
            });
        }

        if (cleaned.Count != entries.Count)
            CartSessionHelper.SaveEntries(HttpContext.Session, cleaned);

        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> AddFit(int id)
    {
        var fit = await context.Looks
            .AsNoTracking()
            .Include(l => l.LookItems)
            .ThenInclude(li => li.ClothingItem)
            .FirstOrDefaultAsync(l => l.LookId == id);

        if (fit == null) return NotFound();

        var entries = CartSessionHelper.GetEntries(HttpContext.Session);
        var addedCount = 0;
        var skippedOutOfStock = 0;

        foreach (var item in fit.LookItems.Select(li => li.ClothingItem).Where(c => c != null))
        {
            if (item!.StockQuantity <= 0)
            {
                skippedOutOfStock++;
                continue;
            }

            CartSessionHelper.AddItem(entries, item.ProductId, item.StockQuantity);
            addedCount++;
        }

        CartSessionHelper.SaveEntries(HttpContext.Session, entries);

        if (addedCount > 0)
            TempData["CartSuccess"] = $"Added {fit.Title} ({addedCount} {(addedCount == 1 ? "item" : "items")}) to cart.";
        if (skippedOutOfStock > 0)
            TempData["CartNotice"] = $"{skippedOutOfStock} out-of-stock {(skippedOutOfStock == 1 ? "item was" : "items were")} skipped.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int id, string? returnUrl)
    {
        var item = await context.ClothingItems
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.ProductId == id);

        if (item == null) return NotFound();

        if (item.StockQuantity <= 0)
        {
            TempData["CartNotice"] = $"{item.Name} is out of stock.";
        }
        else
        {
            var entries = CartSessionHelper.GetEntries(HttpContext.Session);
            CartSessionHelper.AddItem(entries, item.ProductId, item.StockQuantity);
            CartSessionHelper.SaveEntries(HttpContext.Session, entries);
            TempData["Success"] = $"Added {item.Name} to cart.";
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Products");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateQuantity(int id, int quantity)
    {
        var entries = CartSessionHelper.GetEntries(HttpContext.Session);
        var idx = entries.FindIndex(e => e.ProductId == id);
        if (idx < 0) return RedirectToAction(nameof(Index));

        if (quantity <= 0)
        {
            entries.RemoveAt(idx);
        }
        else
        {
            var stock = await context.ClothingItems
                .AsNoTracking()
                .Where(p => p.ProductId == id)
                .Select(p => (int?)p.StockQuantity)
                .FirstOrDefaultAsync();

            if (stock is null or <= 0)
                entries.RemoveAt(idx);
            else
                entries[idx] = entries[idx] with { Quantity = Math.Min(quantity, stock.Value) };
        }

        CartSessionHelper.SaveEntries(HttpContext.Session, entries);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Remove(int id)
    {
        var entries = CartSessionHelper.GetEntries(HttpContext.Session);
        entries.RemoveAll(e => e.ProductId == id);
        CartSessionHelper.SaveEntries(HttpContext.Session, entries);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Clear()
    {
        HttpContext.Session.Remove("CadenceCart");
        return RedirectToAction(nameof(Index));
    }
}
