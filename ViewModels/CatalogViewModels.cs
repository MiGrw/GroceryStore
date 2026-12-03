using System.ComponentModel.DataAnnotations;
using GroceryStore.Models;

namespace GroceryStore.ViewModels;

public class HomeViewModel
{
    public IReadOnlyList<Category> Categories { get; set; } = [];
    public IReadOnlyList<Product> FeaturedProducts { get; set; } = [];
}

public enum ProductSort
{
    [Display(Name = "По названию")]
    Name = 0,

    [Display(Name = "Сначала дешёвые")]
    PriceAsc = 1,

    [Display(Name = "Сначала дорогие")]
    PriceDesc = 2,

    [Display(Name = "Сначала новые")]
    Newest = 3
}

public class CatalogViewModel
{
    public IReadOnlyList<Product> Products { get; set; } = [];
    public IReadOnlyList<Category> Categories { get; set; } = [];
    public int? CategoryId { get; set; }
    public string? Search { get; set; }
    public ProductSort Sort { get; set; } = ProductSort.Name;
    public bool InStockOnly { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
    public int TotalCount { get; set; }

    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
}

public class ProductDetailsViewModel
{
    public Product Product { get; set; } = null!;
    public IReadOnlyList<Product> Related { get; set; } = [];
    public IReadOnlyList<Review> Reviews { get; set; } = [];
    public bool CanReview { get; set; }
    public bool HasReviewed { get; set; }
}
