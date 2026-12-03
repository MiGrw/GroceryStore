using GroceryStore.Data;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Services;

public class FavoriteService
{
    private readonly AppDbContext _db;

    public FavoriteService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<HashSet<int>> GetProductIdsAsync(int userId)
    {
        var ids = await _db.Favorites
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(x => x.ProductId)
            .ToListAsync();

        return ids.ToHashSet();
    }

    public async Task<bool> ToggleAsync(int userId, int productId)
    {
        var favorite = await _db.Favorites
            .FirstOrDefaultAsync(x => x.UserId == userId && x.ProductId == productId);

        if (favorite != null)
        {
            _db.Favorites.Remove(favorite);
            await _db.SaveChangesAsync();
            return false;
        }

        _db.Favorites.Add(new Models.Favorite
        {
            UserId = userId,
            ProductId = productId,
            CreatedAt = DateTime.Now
        });

        await _db.SaveChangesAsync();
        return true;
    }
}
