namespace GroceryStore.ViewModels;

public class CartLineViewModel
{
    public int CartItemId { get; set; }
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Quantity { get; set; }
    public int StockQuantity { get; set; }
    public decimal LineTotal { get; set; }
}

public class CartViewModel
{
    public IReadOnlyList<CartLineViewModel> Lines { get; set; } = [];
    public decimal Total { get; set; }

    public int ItemsCount => Lines.Sum(x => x.Quantity);
    public bool IsEmpty => Lines.Count == 0;
}
