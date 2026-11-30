using System.ComponentModel.DataAnnotations;

namespace GroceryStore.Models;

public class OrderStatusHistory
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public Order? Order { get; set; }

    public OrderStatus Status { get; set; }

    public DateTime ChangedAt { get; set; } = DateTime.Now;

    public int? ChangedByUserId { get; set; }

    public User? ChangedByUser { get; set; }

    [StringLength(200)]
    public string? Comment { get; set; }
}
