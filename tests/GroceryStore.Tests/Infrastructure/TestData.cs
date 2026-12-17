using GroceryStore.Data;
using GroceryStore.Models;
using GroceryStore.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Tests.Infrastructure;

public static class TestData
{
    public static async Task<User> AddUserAsync(
        AppDbContext db,
        UserRole role = UserRole.Customer,
        string? email = null)
    {
        var user = new User
        {
            Email = email ?? $"{Guid.NewGuid():N}@test.local",
            PasswordHash = "hash",
            Role = role,
            LastName = "Тестов",
            FirstName = "Пользователь",
            IsActive = true
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    public static async Task<Product> AddProductAsync(
        AppDbContext db,
        string name = "Товар",
        decimal price = 100m,
        int stock = 10,
        bool isActive = true)
    {
        var category = new Category
        {
            Name = $"Категория {Guid.NewGuid():N}"
        };

        var product = new Product
        {
            Name = name,
            Price = price,
            StockQuantity = stock,
            Unit = "шт",
            Category = category,
            IsActive = isActive
        };

        db.Categories.Add(category);
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product;
    }

    public static async Task<Cart> AddCartAsync(
        AppDbContext db,
        User user,
        params (Product Product, int Quantity)[] items)
    {
        var cart = new Cart
        {
            UserId = user.Id
        };

        foreach (var (product, quantity) in items)
        {
            cart.Items.Add(new CartItem
            {
                ProductId = product.Id,
                Quantity = quantity
            });
        }

        db.Carts.Add(cart);
        await db.SaveChangesAsync();
        return cart;
    }

    public static async Task<Review> AddReviewAsync(
        AppDbContext db,
        Product product,
        User user,
        int rating,
        string text = "Тестовый отзыв",
        bool isHidden = false)
    {
        var review = new Review
        {
            ProductId = product.Id,
            UserId = user.Id,
            Rating = rating,
            Text = text,
            CreatedAt = DateTime.Now,
            IsHidden = isHidden
        };

        db.Reviews.Add(review);
        await db.SaveChangesAsync();
        return review;
    }

    public static CheckoutViewModel Checkout(PaymentMethod method = PaymentMethod.CashOnDelivery)
    {
        return new CheckoutViewModel
        {
            DeliveryCity = "Владимир",
            DeliveryStreet = "Ленина",
            DeliveryHouse = "1",
            PaymentMethod = method
        };
    }

    public static Task<int> GetStockAsync(AppDbContext db, int productId)
    {
        return db.Products
            .AsNoTracking()
            .Where(x => x.Id == productId)
            .Select(x => x.StockQuantity)
            .SingleAsync();
    }
}
