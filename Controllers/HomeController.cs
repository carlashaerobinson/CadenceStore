using System.Diagnostics;
using CadenceStore.Data;
using CadenceStore.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CadenceStore.Controllers;

public class HomeController(ApplicationDbContext context) : Controller
{
    public async Task<IActionResult> Index()
    {
        var featuredFits = await context.Looks
            .AsNoTracking()
            .Include(l => l.LookItems)
            .ThenInclude(li => li.ClothingItem)
            .OrderBy(l => l.LookId)
            .ToListAsync();

        var featuredItems = await context.ClothingItems
            .AsNoTracking()
            .OrderBy(p => p.ProductId)
            .Take(4)
            .ToListAsync();

        return View(new HomeIndexViewModel
        {
            FeaturedFits = featuredFits,
            FeaturedItems = featuredItems
        });
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
