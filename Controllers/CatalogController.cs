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

    public async Task<IActionResult> Index(int? categoryId, string? search)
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

        var products = await query
            .OrderBy(x => x.Name)
            .ToListAsync();

        var categories = await _db.Categories
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync();

        return View(new CatalogViewModel
        {
            Products = products,
            Categories = categories,
            CategoryId = categoryId,
            Search = search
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
