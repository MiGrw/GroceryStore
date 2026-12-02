using GroceryStore.Data;
using GroceryStore.Models;
using GroceryStore.Services;
using GroceryStore.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Controllers;

[Authorize(Roles = "Supplier")]
public class SupplierController : Controller
{
    private readonly AppDbContext _db;

    public SupplierController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Challenge();
        }

        var receipts = await _db.StockReceipts
            .AsNoTracking()
            .Include(x => x.Product)
            .Where(x => x.SupplierId == userId.Value)
            .OrderByDescending(x => x.ReceivedAt)
            .ToListAsync();

        return View(new SupplierIndexViewModel
        {
            Receipts = receipts
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await FillProductsAsync();
        return View(new SupplierCreateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SupplierCreateViewModel model)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Challenge();
        }

        var product = model.ProductId.HasValue
            ? await _db.Products.FirstOrDefaultAsync(x => x.Id == model.ProductId.Value && x.IsActive)
            : null;

        if (model.ProductId.HasValue && product == null)
        {
            ModelState.AddModelError(nameof(model.ProductId), "Товар не найден или скрыт.");
        }

        if (!ModelState.IsValid)
        {
            await FillProductsAsync();
            return View(model);
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        _db.StockReceipts.Add(new StockReceipt
        {
            SupplierId = userId.Value,
            ProductId = product!.Id,
            Quantity = model.Quantity,
            PurchasePrice = model.PurchasePrice,
            ReceivedAt = DateTime.Now,
            Comment = string.IsNullOrWhiteSpace(model.Comment) ? null : model.Comment.Trim()
        });

        product.StockQuantity += model.Quantity;

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Success"] = $"Поставка оформлена: {product.Name} +{model.Quantity} {product.Unit}.";
        return RedirectToAction(nameof(Index));
    }

    private async Task FillProductsAsync()
    {
        var products = await _db.Products
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync();

        ViewBag.Products = new SelectList(products, "Id", "Name");
    }
}
