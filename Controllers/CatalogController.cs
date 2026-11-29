using GroceryStore.Data;
using GroceryStore.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Controllers;

public class CatalogController : Controller
{
    private readonly AppDbContext _db;

    public CatalogController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(
        int? categoryId,
        string? search,
        ProductSort sort = ProductSort.Name,
        bool inStock = false,
        decimal? minPrice = null,
        decimal? maxPrice = null)
    {
        var query = _db.Products
            .AsNoTracking()
            .Include(x => x.Category)
            .Where(x => x.IsActive);

        if (categoryId.HasValue)
        {
            query = query.Where(x => x.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Name.Contains(term)
                || (x.Description != null && x.Description.Contains(term)));
        }

        if (minPrice is < 0)
        {
            minPrice = null;
        }

        if (maxPrice is < 0)
        {
            maxPrice = null;
        }

        if (minPrice.HasValue && maxPrice.HasValue && minPrice > maxPrice)
        {
            (minPrice, maxPrice) = (maxPrice, minPrice);
        }

        if (minPrice.HasValue)
        {
            query = query.Where(x => x.Price >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            query = query.Where(x => x.Price <= maxPrice.Value);
        }

        if (inStock)
        {
            query = query.Where(x => x.StockQuantity > 0);
        }

        query = sort switch
        {
            ProductSort.PriceAsc => query.OrderBy(x => x.Price).ThenBy(x => x.Name),
            ProductSort.PriceDesc => query.OrderByDescending(x => x.Price).ThenBy(x => x.Name),
            ProductSort.Newest => query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id),
            _ => query.OrderBy(x => x.Name)
        };

        var products = await query.ToListAsync();

        var categories = await _db.Categories
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync();

        return View(new CatalogViewModel
        {
            Products = products,
            Categories = categories,
            CategoryId = categoryId,
            Search = search,
            Sort = sort,
            InStockOnly = inStock,
            MinPrice = minPrice,
            MaxPrice = maxPrice
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await _db.Products
            .AsNoTracking()
            .Include(x => x.Category)
            .FirstOrDefaultAsync(x => x.Id == id && x.IsActive);

        if (product == null)
        {
            return NotFound();
        }

        return View(new ProductDetailsViewModel
        {
            Product = product
        });
    }
}
