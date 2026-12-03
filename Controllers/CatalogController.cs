using GroceryStore.Data;
using GroceryStore.Models;
using GroceryStore.Services;
using GroceryStore.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Controllers;

public class CatalogController : Controller
{
    private const int PageSize = 12;

    private readonly AppDbContext _db;
    private readonly FavoriteService _favorites;
    private readonly ReviewService _reviews;

    public CatalogController(AppDbContext db, FavoriteService favorites, ReviewService reviews)
    {
        _db = db;
        _favorites = favorites;
        _reviews = reviews;
    }

    public async Task<IActionResult> Index(
        int? categoryId,
        string? search,
        ProductSort sort = ProductSort.Name,
        bool inStock = false,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        int page = 1)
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

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        query = sort switch
        {
            ProductSort.PriceAsc => query.OrderBy(x => x.Price).ThenBy(x => x.Name),
            ProductSort.PriceDesc => query.OrderByDescending(x => x.Price).ThenBy(x => x.Name),
            ProductSort.Newest => query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id),
            _ => query.OrderBy(x => x.Name)
        };

        var products = await query
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        var categories = await _db.Categories
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync();

        await _reviews.FillRatingsAsync(products);

        ViewData["FavoriteIds"] = await GetFavoriteIdsAsync();

        return View(new CatalogViewModel
        {
            Products = products,
            Categories = categories,
            CategoryId = categoryId,
            Search = search,
            Sort = sort,
            InStockOnly = inStock,
            MinPrice = minPrice,
            MaxPrice = maxPrice,
            Page = page,
            PageSize = PageSize,
            TotalCount = totalCount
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

        var reviews = await _db.Reviews
            .AsNoTracking()
            .Include(x => x.User)
            .Where(x => x.ProductId == product.Id && !x.IsHidden)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        var userId = User.GetUserId();
        var isCustomer = User.IsInRole("Customer");
        var hasReviewed = false;
        var canReview = false;

        if (isCustomer && userId.HasValue)
        {
            hasReviewed = await _db.Reviews
                .AnyAsync(x => x.ProductId == product.Id && x.UserId == userId.Value);

            canReview = !hasReviewed && await _db.Orders
                .AnyAsync(x => x.UserId == userId.Value
                    && x.Status == OrderStatus.Delivered
                    && x.Items.Any(i => i.ProductId == product.Id));
        }

        var related = await _db.Products
            .AsNoTracking()
            .Include(x => x.Category)
            .Where(x => x.IsActive && x.CategoryId == product.CategoryId && x.Id != product.Id)
            .OrderBy(x => x.Name)
            .Take(4)
            .ToListAsync();

        var favoriteIds = await GetFavoriteIdsAsync();
        ViewData["FavoriteIds"] = favoriteIds;
        ViewData["IsFavorite"] = favoriteIds.Contains(product.Id);

        await _reviews.FillRatingsAsync(related.Append(product));

        return View(new ProductDetailsViewModel
        {
            Product = product,
            Related = related,
            Reviews = reviews,
            CanReview = canReview,
            HasReviewed = hasReviewed
        });
    }

    private async Task<HashSet<int>> GetFavoriteIdsAsync()
    {
        var userId = User.GetUserId();
        if (userId == null || !User.IsInRole("Customer"))
        {
            return new HashSet<int>();
        }

        return await _favorites.GetProductIdsAsync(userId.Value);
    }
}
