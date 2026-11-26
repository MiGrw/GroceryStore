using GroceryStore.Services;
using GroceryStore.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroceryStore.Controllers;

[Authorize(Roles = "Customer")]
public class CheckoutController : Controller
{
    private readonly CartService _cart;
    private readonly OrderService _orders;

    public CheckoutController(CartService cart, OrderService orders)
    {
        _cart = cart;
        _orders = orders;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Challenge();
        }

        var cart = await _cart.GetCartAsync(userId.Value);
        if (cart.IsEmpty)
        {
            TempData["Error"] = "Корзина пуста.";
            return RedirectToAction("Index", "Cart");
        }

        return View(new CheckoutViewModel
        {
            Cart = cart,
            DeliveryCity = "Владимир"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CheckoutViewModel model)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Challenge();
        }

        var cart = await _cart.GetCartAsync(userId.Value);
        model.Cart = cart;

        if (cart.IsEmpty)
        {
            ModelState.AddModelError(string.Empty, "Корзина пуста.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (order, error) = await _orders.CreateAsync(userId.Value, model);
        if (order == null)
        {
            ModelState.AddModelError(string.Empty, error ?? "Не удалось оформить заказ.");
            return View(model);
        }

        TempData["Success"] = $"Заказ {order.Number} успешно оформлен.";
        return RedirectToAction("Details", "Orders", new { id = order.Id });
    }
}
