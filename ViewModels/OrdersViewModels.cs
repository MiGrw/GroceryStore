using GroceryStore.Models;

namespace GroceryStore.ViewModels;

public class OrdersIndexViewModel
{
    public IReadOnlyList<Order> Orders { get; set; } = [];
    public bool IsAdmin { get; set; }
}
