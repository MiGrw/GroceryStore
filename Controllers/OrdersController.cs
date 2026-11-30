using GroceryStore.Data;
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

    public OrdersController(AppDbContext db, OrderService orders)
    {
        _db = db;
        _orders = orders;
    }

    public async Task<IActionResult> Index()
    {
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

        var orders = await query
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return View(new OrdersIndexViewModel
        {
            Orders = orders,
            IsAdmin = isAdmin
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
