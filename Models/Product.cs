using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GroceryStore.Models;

public class Product
{
    public int Id { get; set; }

    [Required, StringLength(200), Display(Name = "Название")]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000), Display(Name = "Описание")]
    public string? Description { get; set; }

    [Range(0.01, 1000000), Column(TypeName = "decimal(18,2)"), Display(Name = "Цена")]
    public decimal Price { get; set; }

    [Range(0, 100000), Display(Name = "Остаток")]
    public int StockQuantity { get; set; }

    [Required, StringLength(20), Display(Name = "Ед. изм.")]
    public string Unit { get; set; } = "шт";

    [Display(Name = "Категория")]
    public int CategoryId { get; set; }

    public Category? Category { get; set; }

    [Display(Name = "Активен")]
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();

    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public ICollection<StockReceipt> StockReceipts { get; set; } = new List<StockReceipt>();

    public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();

    public ICollection<Review> Reviews { get; set; } = new List<Review>();

    [NotMapped]
    public double AverageRating { get; set; }

    [NotMapped]
    public int ReviewCount { get; set; }
}
