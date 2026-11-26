using GroceryStore.Data;
using GroceryStore.Models;
using GroceryStore.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Services;

public class CartService
{
    private readonly AppDbContext _db;

    public CartService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Cart> GetOrCreateCartAsync(int userId)
    {
        var cart = await _db.Carts
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.UserId == userId);

        if (cart != null)
        {
            return cart;
        }

        cart = new Cart { UserId = userId };
        _db.Carts.Add(cart);
        await _db.SaveChangesAsync();
        return cart;
    }

    public async Task<CartViewModel> GetCartAsync(int userId)
    {
        var cart = await _db.Carts
            .AsNoTracking()
            .Include(x => x.Items)
            .ThenInclude(x => x.Product)
            .FirstOrDefaultAsync(x => x.UserId == userId);

        if (cart == null)
        {
            return new CartViewModel();
        }

        var lines = cart.Items
            .Where(x => x.Product != null)
            .OrderBy(x => x.Id)
            .Select(x => new CartLineViewModel
            {
                CartItemId = x.Id,
                ProductId = x.ProductId,
                Name = x.Product!.Name,
                Unit = x.Product.Unit,
                Price = x.Product.Price,
                Quantity = x.Quantity,
                StockQuantity = x.Product.StockQuantity,
                LineTotal = x.Product.Price * x.Quantity
            })
            .ToList();

        return new CartViewModel
        {
            Lines = lines,
            Total = lines.Sum(x => x.LineTotal)
        };
    }

    public async Task<int> GetItemsCountAsync(int userId)
    {
        return await _db.CartItems
            .Where(x => x.Cart!.UserId == userId)
            .SumAsync(x => (int?)x.Quantity) ?? 0;
    }

    public async Task<(bool Ok, string? Error)> AddAsync(int userId, int productId, int quantity = 1)
    {
        if (quantity < 1)
        {
            quantity = 1;
        }

        var product = await _db.Products.FirstOrDefaultAsync(x => x.Id == productId && x.IsActive);
        if (product == null)
        {
            return (false, "Товар не найден.");
        }

        if (product.StockQuantity <= 0)
        {
            return (false, "Товара нет в наличии.");
        }

        var cart = await GetOrCreateCartAsync(userId);
        var item = await _db.CartItems.FirstOrDefaultAsync(x => x.CartId == cart.Id && x.ProductId == productId);
        var currentQuantity = item?.Quantity ?? 0;

        if (currentQuantity + quantity > product.StockQuantity)
        {
            return (false, $"На складе только {product.StockQuantity} {product.Unit} товара «{product.Name}».");
        }

        if (item == null)
        {
            _db.CartItems.Add(new CartItem
            {
                CartId = cart.Id,
                ProductId = productId,
                Quantity = quantity
            });
        }
        else
        {
            item.Quantity += quantity;
        }

        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Ok, string? Error)> UpdateAsync(int userId, int cartItemId, int quantity)
    {
        var item = await _db.CartItems
            .Include(x => x.Cart)
            .Include(x => x.Product)
            .FirstOrDefaultAsync(x => x.Id == cartItemId && x.Cart!.UserId == userId);

        if (item == null)
        {
            return (false, "Позиция корзины не найдена.");
        }

        if (quantity <= 0)
        {
            _db.CartItems.Remove(item);
            await _db.SaveChangesAsync();
            return (true, null);
        }

        if (item.Product == null || quantity > item.Product.StockQuantity)
        {
            return (false, $"На складе только {item.Product?.StockQuantity ?? 0} {item.Product?.Unit}.");
        }

        item.Quantity = quantity;
        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task RemoveAsync(int userId, int cartItemId)
    {
        var item = await _db.CartItems
            .Include(x => x.Cart)
            .FirstOrDefaultAsync(x => x.Id == cartItemId && x.Cart!.UserId == userId);

        if (item == null)
        {
            return;
        }

        _db.CartItems.Remove(item);
        await _db.SaveChangesAsync();
    }

    public async Task ClearAsync(int userId)
    {
        var items = await _db.CartItems
            .Include(x => x.Cart)
            .Where(x => x.Cart!.UserId == userId)
            .ToListAsync();

        if (items.Count == 0)
        {
            return;
        }

        _db.CartItems.RemoveRange(items);
        await _db.SaveChangesAsync();
    }
}
