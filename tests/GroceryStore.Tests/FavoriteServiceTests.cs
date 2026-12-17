using GroceryStore.Services;
using GroceryStore.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Tests;

public class FavoriteServiceTests
{
    private static FavoriteService CreateService(TestDb db)
    {
        return new FavoriteService(db.Context);
    }

    [Fact]
    public async Task GetProductIds_without_favorites_returns_empty_set()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);

        var ids = await CreateService(db).GetProductIdsAsync(user.Id);

        Assert.Empty(ids);
    }

    [Fact]
    public async Task Toggle_adds_then_removes_favorite()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context);
        var service = CreateService(db);

        var added = await service.ToggleAsync(user.Id, product.Id);
        var afterAdd = await service.GetProductIdsAsync(user.Id);

        var removed = await service.ToggleAsync(user.Id, product.Id);
        var afterRemove = await service.GetProductIdsAsync(user.Id);

        Assert.True(added);
        Assert.Contains(product.Id, afterAdd);
        Assert.False(removed);
        Assert.Empty(afterRemove);
        Assert.Empty(await db.Context.Favorites.ToListAsync());
    }

    [Fact]
    public async Task Toggle_supports_multiple_products()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var first = await TestData.AddProductAsync(db.Context, name: "Первый");
        var second = await TestData.AddProductAsync(db.Context, name: "Второй");
        var service = CreateService(db);

        Assert.True(await service.ToggleAsync(user.Id, first.Id));
        Assert.True(await service.ToggleAsync(user.Id, second.Id));

        var ids = await service.GetProductIdsAsync(user.Id);
        Assert.Equal(2, ids.Count);
        Assert.Contains(first.Id, ids);
        Assert.Contains(second.Id, ids);
    }

    [Fact]
    public async Task Toggle_is_scoped_by_user()
    {
        await using var db = new TestDb();
        var firstUser = await TestData.AddUserAsync(db.Context);
        var secondUser = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context);
        var service = CreateService(db);

        Assert.True(await service.ToggleAsync(firstUser.Id, product.Id));
        Assert.Empty(await service.GetProductIdsAsync(secondUser.Id));
        Assert.True(await service.ToggleAsync(secondUser.Id, product.Id));

        Assert.Contains(product.Id, await service.GetProductIdsAsync(firstUser.Id));
        Assert.Contains(product.Id, await service.GetProductIdsAsync(secondUser.Id));
        Assert.Equal(2, await db.Context.Favorites.CountAsync());

        Assert.False(await service.ToggleAsync(firstUser.Id, product.Id));
        Assert.False(await service.ToggleAsync(secondUser.Id, product.Id));
        Assert.Empty(await db.Context.Favorites.ToListAsync());
    }
}
