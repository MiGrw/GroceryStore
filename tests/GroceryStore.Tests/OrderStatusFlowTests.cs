using GroceryStore.Models;
using GroceryStore.Services;

namespace GroceryStore.Tests;

public class OrderStatusFlowTests
{
    [Theory]
    [InlineData(OrderStatus.Created, OrderStatus.Paid)]
    [InlineData(OrderStatus.Created, OrderStatus.Assembling)]
    [InlineData(OrderStatus.Created, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Paid, OrderStatus.Assembling)]
    [InlineData(OrderStatus.Paid, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Assembling, OrderStatus.Delivering)]
    [InlineData(OrderStatus.Assembling, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Delivering, OrderStatus.Delivered)]
    public void CanTransition_allows_valid_transitions(OrderStatus from, OrderStatus to)
    {
        Assert.True(OrderStatusFlow.CanTransition(from, to));
    }

    [Theory]
    [InlineData(OrderStatus.Created, OrderStatus.Delivering)]
    [InlineData(OrderStatus.Created, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Paid, OrderStatus.Delivering)]
    [InlineData(OrderStatus.Paid, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Assembling, OrderStatus.Paid)]
    [InlineData(OrderStatus.Assembling, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Delivering, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Delivering, OrderStatus.Assembling)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Created)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Created)]
    public void CanTransition_rejects_invalid_transitions(OrderStatus from, OrderStatus to)
    {
        Assert.False(OrderStatusFlow.CanTransition(from, to));
    }

    [Theory]
    [InlineData(OrderStatus.Created)]
    [InlineData(OrderStatus.Paid)]
    [InlineData(OrderStatus.Assembling)]
    [InlineData(OrderStatus.Delivering)]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    public void CanTransition_same_status_is_noop(OrderStatus status)
    {
        Assert.True(OrderStatusFlow.CanTransition(status, status));
    }

    [Theory]
    [InlineData(OrderStatus.Created, true)]
    [InlineData(OrderStatus.Paid, true)]
    [InlineData(OrderStatus.Assembling, true)]
    [InlineData(OrderStatus.Delivering, false)]
    [InlineData(OrderStatus.Delivered, false)]
    [InlineData(OrderStatus.Cancelled, false)]
    public void CanCancel_only_before_delivery(OrderStatus status, bool expected)
    {
        Assert.Equal(expected, OrderStatusFlow.CanCancel(status));
    }

    [Fact]
    public void NextStatuses_for_created()
    {
        Assert.Equal(
            new[] { OrderStatus.Paid, OrderStatus.Assembling, OrderStatus.Cancelled },
            OrderStatusFlow.NextStatuses(OrderStatus.Created));
    }

    [Fact]
    public void NextStatuses_for_paid()
    {
        Assert.Equal(
            new[] { OrderStatus.Assembling, OrderStatus.Cancelled },
            OrderStatusFlow.NextStatuses(OrderStatus.Paid));
    }

    [Fact]
    public void NextStatuses_for_assembling()
    {
        Assert.Equal(
            new[] { OrderStatus.Delivering, OrderStatus.Cancelled },
            OrderStatusFlow.NextStatuses(OrderStatus.Assembling));
    }

    [Fact]
    public void NextStatuses_for_delivering_contains_only_delivered()
    {
        Assert.Equal(new[] { OrderStatus.Delivered }, OrderStatusFlow.NextStatuses(OrderStatus.Delivering));
    }

    [Theory]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    public void NextStatuses_for_final_statuses_is_empty(OrderStatus status)
    {
        Assert.Empty(OrderStatusFlow.NextStatuses(status));
    }
}
