using System.ComponentModel.DataAnnotations;
using GroceryStore.Models;

namespace GroceryStore.ViewModels;

public class AdminDashboardViewModel
{
    public int ProductsCount { get; set; }
    public int CategoriesCount { get; set; }
    public int OrdersCount { get; set; }
    public int UsersCount { get; set; }
}

public class AdminProductsViewModel
{
    public IReadOnlyList<Product> Products { get; set; } = [];
    public string? Search { get; set; }
}

public class AdminOrdersViewModel
{
    public IReadOnlyList<Order> Orders { get; set; } = [];
    public OrderStatus? Status { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalCount { get; set; }

    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
}

public class AdminSuppliesViewModel
{
    public IReadOnlyList<StockReceipt> Receipts { get; set; } = [];
}

public class AdminLowStockViewModel
{
    public int Threshold { get; set; }
    public IReadOnlyList<Product> Products { get; set; } = [];
}

public class AdminReviewsViewModel
{
    public IReadOnlyList<Review> Reviews { get; set; } = [];
}

public class AdminUsersViewModel
{
    public IReadOnlyList<User> Users { get; set; } = [];
    public string? Search { get; set; }
}

public class ProductFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Введите название")]
    [StringLength(200)]
    [Display(Name = "Название")]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000)]
    [Display(Name = "Описание")]
    public string? Description { get; set; }

    [Range(0.01, 1000000, ErrorMessage = "Цена должна быть больше нуля")]
    [Display(Name = "Цена")]
    public decimal Price { get; set; }

    [Range(0, 100000, ErrorMessage = "Некорректный остаток")]
    [Display(Name = "Остаток")]
    public int StockQuantity { get; set; }

    [Required(ErrorMessage = "Укажите единицу измерения")]
    [StringLength(20)]
    [Display(Name = "Ед. изм.")]
    public string Unit { get; set; } = "шт";

    [Range(1, int.MaxValue, ErrorMessage = "Выберите категорию")]
    [Display(Name = "Категория")]
    public int CategoryId { get; set; }

    [Display(Name = "Активен")]
    public bool IsActive { get; set; } = true;
}

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Введите название")]
    [StringLength(100)]
    [Display(Name = "Название")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Описание")]
    public string? Description { get; set; }
}
