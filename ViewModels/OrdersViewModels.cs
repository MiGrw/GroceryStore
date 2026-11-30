using GroceryStore.Models;

namespace GroceryStore.ViewModels;

public class OrdersIndexViewModel
{
    public IReadOnlyList<Order> Orders { get; set; } = [];
    public bool IsAdmin { get; set; }
    public string? Search { get; set; }
    public OrderStatus? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalCount { get; set; }

    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
}
