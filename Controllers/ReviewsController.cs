using GroceryStore.Data;
using GroceryStore.Models;
using GroceryStore.Services;
using GroceryStore.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Controllers;

[Authorize(Roles = "Customer")]
public class ReviewsController : Controller
{
    private readonly AppDbContext _db;

    public ReviewsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReviewFormViewModel model)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Challenge();
        }

        var productExists = await _db.Products
            .AnyAsync(x => x.Id == model.ProductId && x.IsActive);

        if (!productExists)
        {
            TempData["Error"] = "Товар не найден.";
            return RedirectToAction("Index", "Catalog");
        }

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Проверьте оценку и текст отзыва.";
            return RedirectToAction("Details", "Catalog", new { id = model.ProductId });
        }

        var hasReviewed = await _db.Reviews
            .AnyAsync(x => x.ProductId == model.ProductId && x.UserId == userId.Value);

        if (hasReviewed)
        {
            TempData["Error"] = "Вы уже оставили отзыв об этом товаре.";
            return RedirectToAction("Details", "Catalog", new { id = model.ProductId });
        }

        var canReview = await _db.Orders
            .AnyAsync(x => x.UserId == userId.Value
                && x.Status == OrderStatus.Delivered
                && x.Items.Any(i => i.ProductId == model.ProductId));

        if (!canReview)
        {
            TempData["Error"] = "Оставить отзыв можно после доставки заказа с этим товаром.";
            return RedirectToAction("Details", "Catalog", new { id = model.ProductId });
        }

        _db.Reviews.Add(new Review
        {
            ProductId = model.ProductId,
            UserId = userId.Value,
            Rating = model.Rating,
            Text = model.Text.Trim(),
            CreatedAt = DateTime.Now,
            IsHidden = false
        });

        await _db.SaveChangesAsync();

        TempData["Success"] = "Отзыв добавлен.";
        return RedirectToAction("Details", "Catalog", new { id = model.ProductId });
    }
}
