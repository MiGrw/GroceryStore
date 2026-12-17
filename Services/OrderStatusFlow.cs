using GroceryStore.Models;

namespace GroceryStore.Services;

public static class OrderStatusFlow
{
    public static bool CanTransition(OrderStatus from, OrderStatus to)
    {
        if (from == to)
        {
            return true;
        }

        return from switch
        {
            OrderStatus.Created => to is OrderStatus.Paid or OrderStatus.Assembling or OrderStatus.Cancelled,
            OrderStatus.Paid => to is OrderStatus.Assembling or OrderStatus.Cancelled,
            OrderStatus.Assembling => to is OrderStatus.Delivering or OrderStatus.Cancelled,
            OrderStatus.Delivering => to is OrderStatus.Delivered,
            _ => false
        };
    }

    public static IReadOnlyList<OrderStatus> NextStatuses(OrderStatus from)
    {
        return Enum.GetValues<OrderStatus>()
            .Where(status => status != from && CanTransition(from, status))
            .ToList();
    }

    public static bool CanCancel(OrderStatus from)
    {
        return from != OrderStatus.Cancelled && CanTransition(from, OrderStatus.Cancelled);
    }
}
