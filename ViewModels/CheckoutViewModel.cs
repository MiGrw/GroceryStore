using System.ComponentModel.DataAnnotations;
using GroceryStore.Models;

namespace GroceryStore.ViewModels;

public class CheckoutViewModel
{
    [Required(ErrorMessage = "Укажите город")]
    [StringLength(100)]
    [Display(Name = "Город")]
    public string DeliveryCity { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите улицу")]
    [StringLength(200)]
    [Display(Name = "Улица")]
    public string DeliveryStreet { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите дом")]
    [StringLength(30)]
    [Display(Name = "Дом")]
    public string DeliveryHouse { get; set; } = string.Empty;

    [StringLength(30)]
    [Display(Name = "Квартира")]
    public string? DeliveryApartment { get; set; }

    [StringLength(20)]
    [Display(Name = "Индекс")]
    public string? DeliveryPostalCode { get; set; }

    [Display(Name = "Способ оплаты")]
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Card;

    [StringLength(1000)]
    [Display(Name = "Комментарий к заказу")]
    public string? Comment { get; set; }

    public CartViewModel Cart { get; set; } = new();
}
