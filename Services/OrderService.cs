using GroceryStore.Data;
using GroceryStore.Models;
using GroceryStore.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Services;

public class OrderService
{
    private readonly AppDbContext _db;

    public OrderService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<(Order? Order, string? Error)> CreateAsync(int userId, CheckoutViewModel model)
    {
        var cart = await _db.Carts
            .Include(x => x.Items)
            .ThenInclude(x => x.Product)
            .FirstOrDefaultAsync(x => x.UserId == userId);

        if (cart == null || cart.Items.Count == 0)
        {
            return (null, "Корзина пуста.");
        }

        foreach (var item in cart.Items)
        {
            if (item.Product == null || !item.Product.IsActive)
            {
                return (null, "В корзине есть недоступный товар. Удалите его и попробуйте снова.");
            }

            if (item.Quantity > item.Product.StockQuantity)
            {
                return (null, $"Товара «{item.Product.Name}» осталось только {item.Product.StockQuantity} {item.Product.Unit}.");
            }
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var total = cart.Items.Sum(x => x.Product!.Price * x.Quantity);
        var isCard = model.PaymentMethod == PaymentMethod.Card;

        var order = new Order
        {
            Number = "TMP-" + Guid.NewGuid().ToString("N")[..8],
            UserId = userId,
            CreatedAt = DateTime.Now,
            Status = isCard ? OrderStatus.Paid : OrderStatus.Created,
            Total = total,
            DeliveryCity = model.DeliveryCity.Trim(),
            DeliveryStreet = model.DeliveryStreet.Trim(),
            DeliveryHouse = model.DeliveryHouse.Trim(),
            DeliveryApartment = string.IsNullOrWhiteSpace(model.DeliveryApartment) ? null : model.DeliveryApartment.Trim(),
            DeliveryPostalCode = string.IsNullOrWhiteSpace(model.DeliveryPostalCode) ? null : model.DeliveryPostalCode.Trim(),
            PaymentMethod = model.PaymentMethod,
            Comment = string.IsNullOrWhiteSpace(model.Comment) ? null : model.Comment.Trim(),
            Payment = new Payment
            {
                Amount = total,
                Method = model.PaymentMethod,
                Status = isCard ? PaymentStatus.Paid : PaymentStatus.Pending,
                PaidAt = isCard ? DateTime.Now : null,
                TransactionNumber = isCard ? NewTransactionNumber() : null
            }
        };

        foreach (var item in cart.Items)
        {
            var product = item.Product!;
            order.Items.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPrice = product.Price,
                Quantity = item.Quantity,
                LineTotal = product.Price * item.Quantity
            });

            product.StockQuantity -= item.Quantity;
        }

        order.StatusHistory.Add(NewHistory(order.Status, userId,
            isCard ? "Оплата картой" : "Заказ оформлен"));

        _db.Orders.Add(order);
        _db.CartItems.RemoveRange(cart.Items);

        await _db.SaveChangesAsync();

        order.Number = $"ORD-{order.Id:D6}";
        await _db.SaveChangesAsync();

        await transaction.CommitAsync();
        return (order, null);
    }

    public async Task<(bool Ok, string? Error)> CancelAsync(int orderId, int? userId, bool isAdmin)
    {
        var order = await _db.Orders
            .Include(x => x.Items)
            .Include(x => x.Payment)
            .FirstOrDefaultAsync(x => x.Id == orderId);

        if (order == null)
        {
            return (false, "Заказ не найден.");
        }

        if (!isAdmin && order.UserId != userId)
        {
            return (false, "Нет доступа к этому заказу.");
        }

        if (!OrderStatusFlow.CanCancel(order.Status))
        {
            return (false, "Этот заказ уже нельзя отменить.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        await ReturnStockAsync(order);

        order.Status = OrderStatus.Cancelled;
        if (order.Payment != null)
        {
            order.Payment.Status = order.Payment.Status == PaymentStatus.Paid
                ? PaymentStatus.Refunded
                : PaymentStatus.Failed;
        }

        order.StatusHistory.Add(NewHistory(OrderStatus.Cancelled, userId,
            isAdmin ? "Отменён администратором" : "Отменён покупателем"));

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        return (true, null);
    }

    public async Task<(bool Ok, string? Error)> ChangeStatusAsync(int orderId, OrderStatus nextStatus, int? changedByUserId = null)
    {
        var order = await _db.Orders
            .Include(x => x.Items)
            .Include(x => x.Payment)
            .FirstOrDefaultAsync(x => x.Id == orderId);

        if (order == null)
        {
            return (false, "Заказ не найден.");
        }

        if (!OrderStatusFlow.CanTransition(order.Status, nextStatus))
        {
            return (false, $"Нельзя перевести заказ из статуса «{order.Status.GetDisplayName()}» в «{nextStatus.GetDisplayName()}».");
        }

        if (order.Status == nextStatus)
        {
            return (true, null);
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        if (nextStatus == OrderStatus.Cancelled)
        {
            await ReturnStockAsync(order);
        }

        if (nextStatus == OrderStatus.Cancelled && order.Payment != null)
        {
            order.Payment.Status = order.Payment.Status == PaymentStatus.Paid
                ? PaymentStatus.Refunded
                : PaymentStatus.Failed;
        }
        else if ((nextStatus == OrderStatus.Paid
                || (nextStatus == OrderStatus.Delivered && order.PaymentMethod == PaymentMethod.CashOnDelivery))
            && order.Payment != null
            && order.Payment.Status == PaymentStatus.Pending)
        {
            order.Payment.Status = PaymentStatus.Paid;
            order.Payment.PaidAt = DateTime.Now;
            order.Payment.TransactionNumber = NewTransactionNumber();
        }

        order.Status = nextStatus;

        var comment = nextStatus switch
        {
            OrderStatus.Cancelled => "Отменён администратором",
            OrderStatus.Delivered => "Заказ доставлен",
            _ => null
        };
        order.StatusHistory.Add(NewHistory(nextStatus, changedByUserId, comment));

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        return (true, null);
    }

    public async Task<(bool Ok, string? Error)> PayAsync(int orderId, int userId)
    {
        var order = await _db.Orders
            .Include(x => x.Payment)
            .FirstOrDefaultAsync(x => x.Id == orderId && x.UserId == userId);

        if (order == null)
        {
            return (false, "Заказ не найден.");
        }

        if (order.Status != OrderStatus.Created || order.Payment?.Status == PaymentStatus.Paid)
        {
            return (false, "Заказ уже оплачен или не может быть оплачен.");
        }

        order.Payment ??= new Payment
        {
            OrderId = order.Id,
            Amount = order.Total
        };

        order.Payment.Method = PaymentMethod.Card;
        order.Payment.Status = PaymentStatus.Paid;
        order.Payment.PaidAt = DateTime.Now;
        order.Payment.TransactionNumber = NewTransactionNumber();
        order.Status = OrderStatus.Paid;

        order.StatusHistory.Add(NewHistory(OrderStatus.Paid, userId, "Оплата картой"));

        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Ok, string? Error)> MarkPaidAsync(int orderId, int? changedByUserId = null)
    {
        var order = await _db.Orders
            .Include(x => x.Payment)
            .FirstOrDefaultAsync(x => x.Id == orderId);

        if (order == null)
        {
            return (false, "Заказ не найден.");
        }

        if (order.Payment == null)
        {
            return (false, "У заказа нет платежа.");
        }

        if (order.Payment.Status == PaymentStatus.Paid)
        {
            return (false, "Заказ уже оплачен.");
        }

        order.Payment.Status = PaymentStatus.Paid;
        order.Payment.PaidAt = DateTime.Now;
        order.Payment.TransactionNumber = NewTransactionNumber();

        if (order.Status == OrderStatus.Created)
        {
            order.Status = OrderStatus.Paid;
            order.StatusHistory.Add(NewHistory(OrderStatus.Paid, changedByUserId, "Оплата подтверждена администратором"));
        }

        await _db.SaveChangesAsync();
        return (true, null);
    }

    private async Task ReturnStockAsync(Order order)
    {
        foreach (var item in order.Items)
        {
            var product = await _db.Products.FindAsync(item.ProductId);
            if (product != null)
            {
                product.StockQuantity += item.Quantity;
            }
        }
    }

    private static string NewTransactionNumber()
    {
        return "SIM-" + Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();
    }

    private static OrderStatusHistory NewHistory(OrderStatus status, int? userId, string? comment = null)
    {
        return new OrderStatusHistory
        {
            Status = status,
            ChangedAt = DateTime.Now,
            ChangedByUserId = userId,
            Comment = comment
        };
    }
}
