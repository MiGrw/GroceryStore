using GroceryStore.Data;
using GroceryStore.Models;
using GroceryStore.Services;
using GroceryStore.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Controllers;

[Authorize(Roles = "Customer,Admin")]
public class OrdersController : Controller
{
    private readonly AppDbContext _db;
    private readonly OrderService _orders;
    private readonly CartService _cart;

    public OrdersController(AppDbContext db, OrderService orders, CartService cart)
    {
        _db = db;
        _orders = orders;
        _cart = cart;
    }

    public async Task<IActionResult> Index(string? search, OrderStatus? status, int page = 1)
    {
        const int pageSize = 10;
        var isAdmin = User.IsInRole("Admin");
        var query = _db.Orders
            .AsNoTracking()
            .Include(x => x.User)
            .Include(x => x.Payment)
            .AsQueryable();

        if (!isAdmin)
        {
            var userId = User.GetUserId();
            if (userId == null)
            {
                return Challenge();
            }

            query = query.Where(x => x.UserId == userId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Number.Contains(term));
        }

        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var orders = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return View(new OrdersIndexViewModel
        {
            Orders = orders,
            IsAdmin = isAdmin,
            Search = search,
            Status = status,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await _db.Orders
            .AsNoTracking()
            .Include(x => x.User)
            .Include(x => x.Payment)
            .Include(x => x.Items)
            .Include(x => x.StatusHistory)
            .ThenInclude(x => x.ChangedByUser)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (order == null)
        {
            return NotFound();
        }

        if (!User.IsInRole("Admin") && order.UserId != User.GetUserId())
        {
            return Forbid();
        }

        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Repeat(int id)
    {
        if (!User.IsInRole("Customer"))
        {
            return Forbid();
        }

        var userId = User.GetUserId();
        if (userId == null)
        {
            return Challenge();
        }

        var order = await _db.Orders
            .AsNoTracking()
            .Include(x => x.Items)
            .ThenInclude(x => x.Product)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId.Value);

        if (order == null)
        {
            return NotFound();
        }

        var added = 0;
        var skipped = new List<string>();

        foreach (var item in order.Items)
        {
            var product = item.Product;
            if (product == null || !product.IsActive || product.StockQuantity <= 0)
            {
                skipped.Add(item.ProductName);
                continue;
            }

            var (ok, _) = await _cart.AddAsync(userId.Value, item.ProductId, item.Quantity);
            if (ok)
            {
                added++;
            }
            else
            {
                skipped.Add(item.ProductName);
            }
        }

        if (added > 0)
        {
            TempData["Success"] = $"В корзину добавлено позиций: {added}.";
        }

        if (skipped.Count > 0)
        {
            var names = string.Join(", ", skipped.Take(5));
            if (skipped.Count > 5)
            {
                names += $" и ещё {skipped.Count - 5}";
            }

            TempData["Error"] = $"Не удалось добавить: {names}.";
        }
        else if (added == 0)
        {
            TempData["Error"] = "Не удалось повторить заказ: товары недоступны.";
        }

        return RedirectToAction("Index", "Cart");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var (ok, error) = await _orders.CancelAsync(id, User.GetUserId(), User.IsInRole("Admin"));
        TempData[ok ? "Success" : "Error"] = ok ? "Заказ отменён." : error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Pay(int id)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Challenge();
        }

        var (ok, error) = await _orders.PayAsync(id, userId.Value);
        TempData[ok ? "Success" : "Error"] = ok ? "Заказ оплачен." : error;
        return RedirectToAction(nameof(Details), new { id });
    }
}
