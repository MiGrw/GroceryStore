using GroceryStore.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroceryStore.Controllers;

[Authorize(Roles = "Customer")]
public class CartController : Controller
{
    private readonly CartService _cart;

    public CartController(CartService cart)
    {
        _cart = cart;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Challenge();
        }

        return View(await _cart.GetCartAsync(userId.Value));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Challenge();
        }

        var (ok, error) = await _cart.AddAsync(userId.Value, productId, quantity);
        if (ok)
        {
            TempData["Success"] = "Товар добавлен в корзину.";
        }
        else
        {
            TempData["Error"] = error;
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Catalog");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int cartItemId, int quantity)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Challenge();
        }

        var (ok, error) = await _cart.UpdateAsync(userId.Value, cartItemId, quantity);
        if (ok)
        {
            TempData["Success"] = "Количество обновлено.";
        }
        else
        {
            TempData["Error"] = error;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int cartItemId)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Challenge();
        }

        await _cart.RemoveAsync(userId.Value, cartItemId);
        TempData["Success"] = "Товар удалён из корзины.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Clear()
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Challenge();
        }

        await _cart.ClearAsync(userId.Value);
        TempData["Success"] = "Корзина очищена.";
        return RedirectToAction(nameof(Index));
    }
}
