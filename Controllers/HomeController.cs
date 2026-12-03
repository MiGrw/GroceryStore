using System.Diagnostics;
using GroceryStore.Data;
using GroceryStore.Models;
using GroceryStore.Services;
using GroceryStore.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;
    private readonly FavoriteService _favorites;

    public HomeController(AppDbContext db, FavoriteService favorites)
    {
        _db = db;
        _favorites = favorites;
    }

    public async Task<IActionResult> Index()
    {
        var categories = await _db.Categories
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync();

        var featured = await _db.Products
            .AsNoTracking()
            .Include(x => x.Category)
            .Where(x => x.IsActive)
            .OrderByDescending(x => x.Id)
            .Take(8)
            .ToListAsync();

        var favoriteIds = new HashSet<int>();
        var userId = User.GetUserId();
        if (userId.HasValue && User.IsInRole("Customer"))
        {
            favoriteIds = await _favorites.GetProductIdsAsync(userId.Value);
        }
        ViewData["FavoriteIds"] = favoriteIds;

        return View(new HomeViewModel
        {
            Categories = categories,
            FeaturedProducts = featured
        });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
