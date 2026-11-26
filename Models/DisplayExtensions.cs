using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace GroceryStore.Models;

public static class DisplayExtensions
{
    public static string GetDisplayName(this Enum value)
    {
        var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
        return member?.GetCustomAttribute<DisplayAttribute>()?.Name ?? value.ToString();
    }

    public static string GetBadgeClass(this OrderStatus status) => status switch
    {
        OrderStatus.Created => "bg-secondary",
        OrderStatus.Paid => "bg-primary",
        OrderStatus.Assembling => "bg-warning text-dark",
        OrderStatus.Delivering => "bg-info text-dark",
        OrderStatus.Delivered => "bg-success",
        OrderStatus.Cancelled => "bg-danger",
        _ => "bg-secondary"
    };

    public static string GetBadgeClass(this PaymentStatus status) => status switch
    {
        PaymentStatus.Pending => "bg-warning text-dark",
        PaymentStatus.Paid => "bg-success",
        PaymentStatus.Failed => "bg-danger",
        PaymentStatus.Refunded => "bg-secondary",
        _ => "bg-secondary"
    };
}
