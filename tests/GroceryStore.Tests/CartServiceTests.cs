using GroceryStore.Models;
using GroceryStore.Services;
using GroceryStore.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Tests;

public class CartServiceTests
{
    private static CartService CreateService(TestDb db)
    {
        return new CartService(db.Context);
    }

    [Fact]
    public async Task GetCart_without_cart_returns_empty()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);

        var cart = await CreateService(db).GetCartAsync(user.Id);

        Assert.True(cart.IsEmpty);
        Assert.Empty(cart.Lines);
        Assert.Equal(0m, cart.Total);
        Assert.Equal(0, cart.ItemsCount);
    }

    [Fact]
    public async Task Add_creates_cart_and_line()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, price: 100m, stock: 10);
        var service = CreateService(db);

        var (ok, error) = await service.AddAsync(user.Id, product.Id, 2);
        var cart = await service.GetCartAsync(user.Id);

        Assert.True(ok);
        Assert.Null(error);

        var line = Assert.Single(cart.Lines);
        Assert.Equal(product.Id, line.ProductId);
        Assert.Equal(2, line.Quantity);
        Assert.Equal(100m, line.Price);
        Assert.Equal(200m, line.LineTotal);
        Assert.Equal(200m, cart.Total);
        Assert.Equal(2, cart.ItemsCount);
        Assert.Equal(2, await service.GetItemsCountAsync(user.Id));
        Assert.Single(await db.Context.Carts.ToListAsync());
    }

    [Fact]
    public async Task Add_same_product_accumulates_quantity()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, price: 100m, stock: 10);
        var service = CreateService(db);

        Assert.True((await service.AddAsync(user.Id, product.Id, 2)).Ok);
        Assert.True((await service.AddAsync(user.Id, product.Id, 3)).Ok);

        var cart = await service.GetCartAsync(user.Id);
        var line = Assert.Single(cart.Lines);
        Assert.Equal(5, line.Quantity);
        Assert.Equal(500m, cart.Total);
        Assert.Equal(1, await db.Context.CartItems.CountAsync());
    }

    [Fact]
    public async Task Add_quantity_less_than_one_is_clamped_to_one()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var service = CreateService(db);

        var (ok, error) = await service.AddAsync(user.Id, product.Id, 0);
        var cart = await service.GetCartAsync(user.Id);

        Assert.True(ok);
        Assert.Null(error);
        Assert.Equal(1, Assert.Single(cart.Lines).Quantity);
    }

    [Fact]
    public async Task Add_missing_product_returns_error_and_does_not_create_cart()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);

        var (ok, error) = await CreateService(db).AddAsync(user.Id, 999, 1);

        Assert.False(ok);
        Assert.Equal("Товар не найден.", error);
        Assert.Empty(await db.Context.Carts.ToListAsync());
    }

    [Fact]
    public async Task Add_inactive_product_returns_error()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, isActive: false);

        var (ok, error) = await CreateService(db).AddAsync(user.Id, product.Id, 1);

        Assert.False(ok);
        Assert.Equal("Товар не найден.", error);
    }

    [Fact]
    public async Task Add_out_of_stock_product_returns_error()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, stock: 0);

        var (ok, error) = await CreateService(db).AddAsync(user.Id, product.Id, 1);

        Assert.False(ok);
        Assert.Equal("Товара нет в наличии.", error);
    }

    [Fact]
    public async Task Add_exceeding_stock_returns_error_and_keeps_quantity()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, stock: 5);
        var service = CreateService(db);

        Assert.True((await service.AddAsync(user.Id, product.Id, 4)).Ok);
        var (ok, error) = await service.AddAsync(user.Id, product.Id, 2);

        Assert.False(ok);
        Assert.Contains("только 5", error);
        Assert.Equal(4, Assert.Single((await service.GetCartAsync(user.Id)).Lines).Quantity);
    }

    [Fact]
    public async Task Update_changes_quantity()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, price: 100m, stock: 10);
        var service = CreateService(db);
        Assert.True((await service.AddAsync(user.Id, product.Id, 2)).Ok);
        var line = Assert.Single((await service.GetCartAsync(user.Id)).Lines);

        var (ok, error) = await service.UpdateAsync(user.Id, line.CartItemId, 4);
        var cart = await service.GetCartAsync(user.Id);

        Assert.True(ok);
        Assert.Null(error);
        Assert.Equal(4, Assert.Single(cart.Lines).Quantity);
        Assert.Equal(400m, cart.Total);
    }

    [Fact]
    public async Task Update_to_zero_removes_line()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var service = CreateService(db);
        Assert.True((await service.AddAsync(user.Id, product.Id, 2)).Ok);
        var line = Assert.Single((await service.GetCartAsync(user.Id)).Lines);

        var (ok, error) = await service.UpdateAsync(user.Id, line.CartItemId, 0);

        Assert.True(ok);
        Assert.Null(error);
        Assert.True((await service.GetCartAsync(user.Id)).IsEmpty);
    }

    [Fact]
    public async Task Update_above_stock_returns_error_and_keeps_quantity()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, stock: 5);
        var service = CreateService(db);
        Assert.True((await service.AddAsync(user.Id, product.Id, 2)).Ok);
        var line = Assert.Single((await service.GetCartAsync(user.Id)).Lines);

        var (ok, error) = await service.UpdateAsync(user.Id, line.CartItemId, 6);
        var cart = await service.GetCartAsync(user.Id);

        Assert.False(ok);
        Assert.Contains("только 5", error);
        Assert.Equal(2, Assert.Single(cart.Lines).Quantity);
    }

    [Fact]
    public async Task Update_foreign_item_returns_error()
    {
        await using var db = new TestDb();
        var owner = await TestData.AddUserAsync(db.Context);
        var stranger = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var service = CreateService(db);
        Assert.True((await service.AddAsync(owner.Id, product.Id, 2)).Ok);
        var line = Assert.Single((await service.GetCartAsync(owner.Id)).Lines);

        var (ok, error) = await service.UpdateAsync(stranger.Id, line.CartItemId, 3);

        Assert.False(ok);
        Assert.Equal("Позиция корзины не найдена.", error);
        Assert.Equal(2, Assert.Single((await service.GetCartAsync(owner.Id)).Lines).Quantity);
    }

    [Fact]
    public async Task Remove_deletes_line()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var service = CreateService(db);
        Assert.True((await service.AddAsync(user.Id, product.Id, 2)).Ok);
        var line = Assert.Single((await service.GetCartAsync(user.Id)).Lines);

        await service.RemoveAsync(user.Id, line.CartItemId);

        Assert.True((await service.GetCartAsync(user.Id)).IsEmpty);
        Assert.Equal(0, await service.GetItemsCountAsync(user.Id));
    }

    [Fact]
    public async Task Remove_foreign_item_does_nothing()
    {
        await using var db = new TestDb();
        var owner = await TestData.AddUserAsync(db.Context);
        var stranger = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var service = CreateService(db);
        Assert.True((await service.AddAsync(owner.Id, product.Id, 2)).Ok);
        var line = Assert.Single((await service.GetCartAsync(owner.Id)).Lines);

        await service.RemoveAsync(stranger.Id, line.CartItemId);

        Assert.Single((await service.GetCartAsync(owner.Id)).Lines);
    }

    [Fact]
    public async Task Clear_removes_all_items()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var first = await TestData.AddProductAsync(db.Context, name: "Первый");
        var second = await TestData.AddProductAsync(db.Context, name: "Второй");
        var service = CreateService(db);
        Assert.True((await service.AddAsync(user.Id, first.Id, 1)).Ok);
        Assert.True((await service.AddAsync(user.Id, second.Id, 2)).Ok);

        await service.ClearAsync(user.Id);

        Assert.True((await service.GetCartAsync(user.Id)).IsEmpty);
        Assert.Equal(0, await service.GetItemsCountAsync(user.Id));
    }

    [Fact]
    public async Task Clear_empty_cart_does_nothing()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);

        await CreateService(db).ClearAsync(user.Id);

        Assert.True((await CreateService(db).GetCartAsync(user.Id)).IsEmpty);
    }

    [Fact]
    public async Task GetOrCreateCart_returns_same_cart()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var service = CreateService(db);

        var first = await service.GetOrCreateCartAsync(user.Id);
        var second = await service.GetOrCreateCartAsync(user.Id);

        Assert.Equal(first.Id, second.Id);
        Assert.Single(await db.Context.Carts.ToListAsync());
    }
}
