using GroceryStore.Models;

namespace GroceryStore.ViewModels;

public class HomeViewModel
{
    public IReadOnlyList<Category> Categories { get; set; } = [];
    public IReadOnlyList<Product> FeaturedProducts { get; set; } = [];
}

public class CatalogViewModel
{
    public IReadOnlyList<Product> Products { get; set; } = [];
    public IReadOnlyList<Category> Categories { get; set; } = [];
    public int? CategoryId { get; set; }
    public string? Search { get; set; }
}

public class ProductDetailsViewModel
{
    public Product Product { get; set; } = null!;
}
