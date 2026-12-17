using System.Globalization;
using System.Text;
using GroceryStore.Data;
using GroceryStore.Models;
using GroceryStore.Services;
using GroceryStore.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly OrderService _orders;

    public AdminController(AppDbContext db, OrderService orders)
    {
        _db = db;
        _orders = orders;
    }

    public async Task<IActionResult> Index()
    {
        var model = new AdminDashboardViewModel
        {
            ProductsCount = await _db.Products.CountAsync(),
            CategoriesCount = await _db.Categories.CountAsync(),
            OrdersCount = await _db.Orders.CountAsync(),
            UsersCount = await _db.Users.CountAsync()
        };

        return View(model);
    }

    public async Task<IActionResult> Categories()
    {
        var categories = await _db.Categories
            .AsNoTracking()
            .Include(x => x.Products)
            .OrderBy(x => x.Name)
            .ToListAsync();

        return View(categories);
    }

    [HttpGet]
    public IActionResult CategoryCreate()
    {
        return View(new CategoryFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CategoryCreate(CategoryFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _db.Categories.Add(new Category
        {
            Name = model.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim()
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = "Категория добавлена.";
        return RedirectToAction(nameof(Categories));
    }

    [HttpGet]
    public async Task<IActionResult> CategoryEdit(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category == null)
        {
            return NotFound();
        }

        return View(new CategoryFormViewModel
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CategoryEdit(CategoryFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var category = await _db.Categories.FindAsync(model.Id);
        if (category == null)
        {
            return NotFound();
        }

        category.Name = model.Name.Trim();
        category.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();

        await _db.SaveChangesAsync();
        TempData["Success"] = "Категория обновлена.";
        return RedirectToAction(nameof(Categories));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CategoryDelete(int id)
    {
        var category = await _db.Categories
            .Include(x => x.Products)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (category == null)
        {
            return NotFound();
        }

        if (category.Products.Count > 0)
        {
            TempData["Error"] = "Нельзя удалить категорию, в которой есть товары.";
            return RedirectToAction(nameof(Categories));
        }

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Категория удалена.";
        return RedirectToAction(nameof(Categories));
    }

    public async Task<IActionResult> Products(string? search)
    {
        var query = _db.Products
            .AsNoTracking()
            .Include(x => x.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Name.Contains(term));
        }

        var products = await query
            .OrderBy(x => x.Name)
            .ToListAsync();

        return View(new AdminProductsViewModel
        {
            Products = products,
            Search = search
        });
    }

    [HttpGet]
    public async Task<IActionResult> ProductCreate()
    {
        await FillCategoriesAsync();
        return View(new ProductFormViewModel
        {
            Unit = "шт",
            IsActive = true
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProductCreate(ProductFormViewModel model)
    {
        var category = await _db.Categories.FindAsync(model.CategoryId);
        if (category == null)
        {
            ModelState.AddModelError(nameof(model.CategoryId), "Категория не найдена.");
        }

        if (!ModelState.IsValid)
        {
            await FillCategoriesAsync();
            return View(model);
        }

        _db.Products.Add(new Product
        {
            Name = model.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            Price = model.Price,
            StockQuantity = model.StockQuantity,
            Unit = model.Unit.Trim(),
            CategoryId = model.CategoryId,
            IsActive = model.IsActive,
            CreatedAt = DateTime.Now
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = "Товар добавлен в каталог.";
        return RedirectToAction(nameof(Products));
    }

    [HttpGet]
    public async Task<IActionResult> ProductEdit(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product == null)
        {
            return NotFound();
        }

        await FillCategoriesAsync();
        return View(new ProductFormViewModel
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            StockQuantity = product.StockQuantity,
            Unit = product.Unit,
            CategoryId = product.CategoryId,
            IsActive = product.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProductEdit(ProductFormViewModel model)
    {
        var product = await _db.Products.FindAsync(model.Id);
        if (product == null)
        {
            return NotFound();
        }

        var category = await _db.Categories.FindAsync(model.CategoryId);
        if (category == null)
        {
            ModelState.AddModelError(nameof(model.CategoryId), "Категория не найдена.");
        }

        if (!ModelState.IsValid)
        {
            await FillCategoriesAsync();
            return View(model);
        }

        product.Name = model.Name.Trim();
        product.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        product.Price = model.Price;
        product.StockQuantity = model.StockQuantity;
        product.Unit = model.Unit.Trim();
        product.CategoryId = model.CategoryId;
        product.IsActive = model.IsActive;

        await _db.SaveChangesAsync();
        TempData["Success"] = "Товар обновлён.";
        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProductToggle(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product == null)
        {
            return NotFound();
        }

        product.IsActive = !product.IsActive;
        await _db.SaveChangesAsync();
        TempData["Success"] = product.IsActive ? "Товар снова в каталоге." : "Товар скрыт из каталога.";
        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProductDelete(int id)
    {
        var product = await _db.Products
            .Include(x => x.OrderItems)
            .Include(x => x.CartItems)
            .Include(x => x.StockReceipts)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (product == null)
        {
            return NotFound();
        }

        if (product.OrderItems.Count > 0 || product.CartItems.Count > 0 || product.StockReceipts.Count > 0)
        {
            TempData["Error"] = "Товар уже используется в заказах, корзинах или поставках. Его можно только скрыть.";
            return RedirectToAction(nameof(Products));
        }

        _db.Products.Remove(product);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Товар удалён.";
        return RedirectToAction(nameof(Products));
    }

    public async Task<IActionResult> Orders(string? search, OrderStatus? status, int page = 1)
    {
        const int pageSize = 10;

        var query = BuildOrdersQuery(search, status);

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var orders = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return View(new AdminOrdersViewModel
        {
            Orders = orders,
            Status = status,
            Search = search,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    public async Task<IActionResult> ExportOrders(string? search, OrderStatus? status)
    {
        var orders = await BuildOrdersQuery(search, status)
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .ToListAsync();

        var csv = new StringBuilder();
        csv.AppendLine("Номер;Дата;Покупатель;Email;Статус;Оплата;Сумма;Город;Адрес");

        foreach (var order in orders)
        {
            csv.AppendLine(string.Join(";",
                Csv(order.Number),
                Csv(order.CreatedAt.ToString("dd.MM.yyyy HH:mm")),
                Csv(order.User?.FullName),
                Csv(order.User?.Email),
                Csv(order.Status.GetDisplayName()),
                Csv(order.Payment?.Status.GetDisplayName()),
                Csv(order.Total.ToString("0.00", CultureInfo.GetCultureInfo("ru-RU"))),
                Csv(order.DeliveryCity),
                Csv(order.DeliveryAddress)));
        }

        var encoding = new UTF8Encoding(true);
        var bytes = encoding.GetPreamble()
            .Concat(encoding.GetBytes(csv.ToString()))
            .ToArray();
        var fileName = $"orders-{DateTime.Now:yyyyMMdd-HHmm}.csv";
        return File(bytes, "text/csv; charset=utf-8", fileName);
    }

    public async Task<IActionResult> Supplies()
    {
        var receipts = await _db.StockReceipts
            .AsNoTracking()
            .Include(x => x.Supplier)
            .Include(x => x.Product)
            .OrderByDescending(x => x.ReceivedAt)
            .ToListAsync();

        return View(new AdminSuppliesViewModel { Receipts = receipts });
    }

    public async Task<IActionResult> LowStock(int threshold = 10)
    {
        threshold = Math.Clamp(threshold, 0, 1000);

        var products = await _db.Products
            .AsNoTracking()
            .Include(x => x.Category)
            .Where(x => x.IsActive && x.StockQuantity <= threshold)
            .OrderBy(x => x.StockQuantity)
            .ThenBy(x => x.Name)
            .ToListAsync();

        return View(new AdminLowStockViewModel
        {
            Threshold = threshold,
            Products = products
        });
    }

    public async Task<IActionResult> Reviews()
    {
        var reviews = await _db.Reviews
            .AsNoTracking()
            .Include(x => x.Product)
            .Include(x => x.User)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return View(new AdminReviewsViewModel { Reviews = reviews });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleReview(int id)
    {
        var review = await _db.Reviews.FindAsync(id);
        if (review == null)
        {
            return NotFound();
        }

        review.IsHidden = !review.IsHidden;
        await _db.SaveChangesAsync();

        TempData["Success"] = review.IsHidden ? "Отзыв скрыт." : "Отзыв снова опубликован.";
        return RedirectToAction(nameof(Reviews));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReview(int id)
    {
        var review = await _db.Reviews.FindAsync(id);
        if (review == null)
        {
            return NotFound();
        }

        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Отзыв удалён.";
        return RedirectToAction(nameof(Reviews));
    }

    public async Task<IActionResult> OrderDetails(int id)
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

        ViewBag.NextStatuses = OrderStatusFlow.NextStatuses(order.Status);
        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeOrderStatus(int id, OrderStatus status)
    {
        var (ok, error) = await _orders.ChangeStatusAsync(id, status, User.GetUserId());
        TempData[ok ? "Success" : "Error"] = ok
            ? $"Статус изменён на «{status.GetDisplayName()}»."
            : error;

        return RedirectToAction(nameof(OrderDetails), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkPaid(int id)
    {
        var (ok, error) = await _orders.MarkPaidAsync(id, User.GetUserId());
        TempData[ok ? "Success" : "Error"] = ok ? "Заказ отмечен оплаченным." : error;
        return RedirectToAction(nameof(OrderDetails), new { id });
    }

    public async Task<IActionResult> Users(string? search)
    {
        var query = _db.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Email.Contains(term)
                || x.LastName.Contains(term)
                || x.FirstName.Contains(term));
        }

        var users = await query
            .OrderBy(x => x.Role)
            .ThenBy(x => x.LastName)
            .ToListAsync();

        return View(new AdminUsersViewModel
        {
            Users = users,
            Search = search
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUser(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        if (user.Id == User.GetUserId())
        {
            TempData["Error"] = "Нельзя заблокировать самого себя.";
            return RedirectToAction(nameof(Users));
        }

        user.IsActive = !user.IsActive;
        await _db.SaveChangesAsync();
        TempData["Success"] = user.IsActive ? "Пользователь разблокирован." : "Пользователь заблокирован.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeRole(int id, UserRole role)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        if (user.Id == User.GetUserId())
        {
            TempData["Error"] = "Нельзя изменить роль самому себе.";
            return RedirectToAction(nameof(Users));
        }

        user.Role = role;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Роль пользователя изменена.";
        return RedirectToAction(nameof(Users));
    }

    private IQueryable<Order> BuildOrdersQuery(string? search, OrderStatus? status)
    {
        var query = _db.Orders
            .AsNoTracking()
            .Include(x => x.User)
            .Include(x => x.Payment)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Number.Contains(term)
                || (x.User != null && (x.User.LastName.Contains(term) || x.User.FirstName.Contains(term))));
        }

        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        return query;
    }

    private static string Csv(string? value)
    {
        value ??= string.Empty;
        return $"\"{value.Replace("\"", "\"\"")}\"";
    }

    private async Task FillCategoriesAsync()
    {
        var categories = await _db.Categories.OrderBy(x => x.Name).ToListAsync();
        ViewBag.Categories = new SelectList(categories, "Id", "Name");
    }
}
