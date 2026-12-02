using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GroceryStore.Models;

public class StockReceipt
{
    public int Id { get; set; }

    public int SupplierId { get; set; }

    public User? Supplier { get; set; }

    public int ProductId { get; set; }

    public Product? Product { get; set; }

    [Range(1, 100000, ErrorMessage = "Количество должно быть больше нуля")]
    [Display(Name = "Количество")]
    public int Quantity { get; set; }

    [Range(0, 1000000, ErrorMessage = "Некорректная закупочная цена")]
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Закупочная цена")]
    public decimal PurchasePrice { get; set; }

    public DateTime ReceivedAt { get; set; } = DateTime.Now;

    [StringLength(500)]
    [Display(Name = "Комментарий")]
    public string? Comment { get; set; }
}
