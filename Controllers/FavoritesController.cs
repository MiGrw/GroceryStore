using GroceryStore.Data;
using GroceryStore.Models;
using GroceryStore.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Controllers;

[Authorize(Roles = "Customer")]
public class FavoritesController : Controller
{
    private readonly AppDbContext _db;
    private readonly FavoriteService _favorites;
    private readonly ReviewService _reviews;

    public FavoritesController(AppDbContext db, FavoriteService favorites, ReviewService reviews)
    {
        _db = db;
        _favorites = favorites;
        _reviews = reviews;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Challenge();
        }

        var products = await _db.Favorites
            .AsNoTracking()
            .Where(x => x.UserId == userId.Value && x.Product != null && x.Product.IsActive)
            .Include(x => x.Product)
            .ThenInclude(x => x!.Category)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => x.Product!)
            .ToListAsync();

        ViewData["FavoriteIds"] = products.Select(x => x.Id).ToHashSet();

        await _reviews.FillRatingsAsync(products);

        return View(products);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int productId, string? returnUrl)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Challenge();
        }

        var productExists = await _db.Products
            .AnyAsync(x => x.Id == productId && x.IsActive);

        if (!productExists)
        {
            TempData["Error"] = "Товар не найден.";
            return RedirectToLocal(returnUrl);
        }

        var added = await _favorites.ToggleAsync(userId.Value, productId);
        TempData["Success"] = added
            ? "Товар добавлен в избранное."
            : "Товар удалён из избранного.";

        return RedirectToLocal(returnUrl);
    }

    private IActionResult RedirectToLocal(string? returnUrl)
    {
        return !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? Redirect(returnUrl)
            : RedirectToAction("Index", "Catalog");
    }
}
