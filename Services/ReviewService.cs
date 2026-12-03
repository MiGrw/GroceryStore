using GroceryStore.Data;
using GroceryStore.Models;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Services;

public class ReviewService
{
    private readonly AppDbContext _db;

    public ReviewService(AppDbContext db)
    {
        _db = db;
    }

    public async Task FillRatingsAsync(IEnumerable<Product> products)
    {
        var list = products.ToList();
        if (list.Count == 0)
        {
            return;
        }

        var productIds = list.Select(x => x.Id).ToList();

        var stats = await _db.Reviews
            .AsNoTracking()
            .Where(x => !x.IsHidden && productIds.Contains(x.ProductId))
            .GroupBy(x => x.ProductId)
            .Select(group => new
            {
                ProductId = group.Key,
                Average = group.Average(x => (double)x.Rating),
                Count = group.Count()
            })
            .ToListAsync();

        var byProduct = stats.ToDictionary(x => x.ProductId);

        foreach (var product in list)
        {
            if (byProduct.TryGetValue(product.Id, out var stat))
            {
                product.AverageRating = Math.Round(stat.Average, 1);
                product.ReviewCount = stat.Count;
            }
        }
    }
}
