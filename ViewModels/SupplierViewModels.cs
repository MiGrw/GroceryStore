using System.ComponentModel.DataAnnotations;
using GroceryStore.Models;

namespace GroceryStore.ViewModels;

public class SupplierIndexViewModel
{
    public IReadOnlyList<StockReceipt> Receipts { get; set; } = [];
}

public class SupplierCreateViewModel
{
    [Required(ErrorMessage = "Выберите товар")]
    [Display(Name = "Товар")]
    public int? ProductId { get; set; }

    [Range(1, 100000, ErrorMessage = "Количество должно быть больше нуля")]
    [Display(Name = "Количество")]
    public int Quantity { get; set; } = 1;

    [Range(0.01, 1000000, ErrorMessage = "Некорректная закупочная цена")]
    [Display(Name = "Закупочная цена, ₽")]
    public decimal PurchasePrice { get; set; }

    [StringLength(500)]
    [Display(Name = "Комментарий")]
    public string? Comment { get; set; }
}
