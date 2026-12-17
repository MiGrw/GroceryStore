using GroceryStore.Services;
using GroceryStore.Tests.Infrastructure;

namespace GroceryStore.Tests;

public class ReviewServiceTests
{
    private static ReviewService CreateService(TestDb db)
    {
        return new ReviewService(db.Context);
    }

    [Fact]
    public async Task FillRatings_without_reviews_leaves_zero_values()
    {
        await using var db = new TestDb();
        var product = await TestData.AddProductAsync(db.Context);

        await CreateService(db).FillRatingsAsync(new[] { product });

        Assert.Equal(0, product.ReviewCount);
        Assert.Equal(0d, product.AverageRating);
    }

    [Fact]
    public async Task FillRatings_calculates_average_and_count()
    {
        await using var db = new TestDb();
        var product = await TestData.AddProductAsync(db.Context);
        var first = await TestData.AddUserAsync(db.Context);
        var second = await TestData.AddUserAsync(db.Context);
        var third = await TestData.AddUserAsync(db.Context);
        await TestData.AddReviewAsync(db.Context, product, first, 5);
        await TestData.AddReviewAsync(db.Context, product, second, 4);
        await TestData.AddReviewAsync(db.Context, product, third, 4);

        await CreateService(db).FillRatingsAsync(new[] { product });

        Assert.Equal(3, product.ReviewCount);
        Assert.Equal(4.3, product.AverageRating);
    }

    [Fact]
    public async Task FillRatings_ignores_hidden_reviews()
    {
        await using var db = new TestDb();
        var product = await TestData.AddProductAsync(db.Context);
        var first = await TestData.AddUserAsync(db.Context);
        var second = await TestData.AddUserAsync(db.Context);
        await TestData.AddReviewAsync(db.Context, product, first, 5);
        await TestData.AddReviewAsync(db.Context, product, second, 1, isHidden: true);

        await CreateService(db).FillRatingsAsync(new[] { product });

        Assert.Equal(1, product.ReviewCount);
        Assert.Equal(5d, product.AverageRating);
    }

    [Fact]
    public async Task FillRatings_with_only_hidden_reviews_leaves_zero_values()
    {
        await using var db = new TestDb();
        var product = await TestData.AddProductAsync(db.Context);
        var user = await TestData.AddUserAsync(db.Context);
        await TestData.AddReviewAsync(db.Context, product, user, 2, isHidden: true);

        await CreateService(db).FillRatingsAsync(new[] { product });

        Assert.Equal(0, product.ReviewCount);
        Assert.Equal(0d, product.AverageRating);
    }

    [Fact]
    public async Task FillRatings_handles_several_products()
    {
        await using var db = new TestDb();
        var firstProduct = await TestData.AddProductAsync(db.Context, name: "Первый");
        var secondProduct = await TestData.AddProductAsync(db.Context, name: "Второй");
        var thirdProduct = await TestData.AddProductAsync(db.Context, name: "Третий");
        var firstUser = await TestData.AddUserAsync(db.Context);
        var secondUser = await TestData.AddUserAsync(db.Context);
        var thirdUser = await TestData.AddUserAsync(db.Context);
        await TestData.AddReviewAsync(db.Context, firstProduct, firstUser, 5);
        await TestData.AddReviewAsync(db.Context, firstProduct, secondUser, 3);
        await TestData.AddReviewAsync(db.Context, secondProduct, thirdUser, 2);

        await CreateService(db).FillRatingsAsync(new[] { firstProduct, secondProduct, thirdProduct });

        Assert.Equal(2, firstProduct.ReviewCount);
        Assert.Equal(4d, firstProduct.AverageRating);
        Assert.Equal(1, secondProduct.ReviewCount);
        Assert.Equal(2d, secondProduct.AverageRating);
        Assert.Equal(0, thirdProduct.ReviewCount);
        Assert.Equal(0d, thirdProduct.AverageRating);
    }

    [Fact]
    public async Task FillRatings_with_empty_list_does_nothing()
    {
        await using var db = new TestDb();

        await CreateService(db).FillRatingsAsync(Array.Empty<GroceryStore.Models.Product>());
    }
}
