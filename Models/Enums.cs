using System.ComponentModel.DataAnnotations;

namespace GroceryStore.Models;

public enum UserRole
{
    [Display(Name = "Покупатель")]
    Customer = 1,

    [Display(Name = "Администратор")]
    Admin = 2,

    [Display(Name = "Поставщик")]
    Supplier = 3
}

public enum OrderStatus
{
    [Display(Name = "Создан")]
    Created = 1,

    [Display(Name = "Оплачен")]
    Paid = 2,

    [Display(Name = "Собирается")]
    Assembling = 3,

    [Display(Name = "В доставке")]
    Delivering = 4,

    [Display(Name = "Доставлен")]
    Delivered = 5,

    [Display(Name = "Отменён")]
    Cancelled = 6
}

public enum PaymentMethod
{
    [Display(Name = "Картой онлайн")]
    Card = 1,

    [Display(Name = "При получении")]
    CashOnDelivery = 2
}

public enum PaymentStatus
{
    [Display(Name = "Ожидает оплаты")]
    Pending = 1,

    [Display(Name = "Оплачен")]
    Paid = 2,

    [Display(Name = "Ошибка")]
    Failed = 3,

    [Display(Name = "Возврат")]
    Refunded = 4
}
