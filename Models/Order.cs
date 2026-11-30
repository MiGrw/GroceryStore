using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GroceryStore.Models;

public class Order
{
    public int Id { get; set; }

    [Required, StringLength(30)]
    public string Number { get; set; } = string.Empty;

    public int UserId { get; set; }

    public User? User { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public OrderStatus Status { get; set; } = OrderStatus.Created;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Total { get; set; }

    [Required, StringLength(100), Display(Name = "Город")]
    public string DeliveryCity { get; set; } = string.Empty;

    [Required, StringLength(200), Display(Name = "Улица")]
    public string DeliveryStreet { get; set; } = string.Empty;

    [Required, StringLength(30), Display(Name = "Дом")]
    public string DeliveryHouse { get; set; } = string.Empty;

    [StringLength(30), Display(Name = "Квартира")]
    public string? DeliveryApartment { get; set; }

    [StringLength(20), Display(Name = "Индекс")]
    public string? DeliveryPostalCode { get; set; }

    public PaymentMethod PaymentMethod { get; set; }

    [StringLength(1000), Display(Name = "Комментарий")]
    public string? Comment { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();

    public ICollection<OrderStatusHistory> StatusHistory { get; set; } = new List<OrderStatusHistory>();

    public Payment? Payment { get; set; }

    [NotMapped]
    public string DeliveryAddress =>
        $"{DeliveryCity}, ул. {DeliveryStreet}, д. {DeliveryHouse}" +
        (string.IsNullOrWhiteSpace(DeliveryApartment) ? string.Empty : $", кв. {DeliveryApartment}");
}
