using GroceryStore.Models;
using GroceryStore.Services;
using GroceryStore.Tests.Infrastructure;
using GroceryStore.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Tests;

public class OrderServiceTests
{
    private static OrderService CreateService(TestDb db)
    {
        return new OrderService(db.Context);
    }

    private static async Task<Order> CreateOrderAsync(
        TestDb db,
        User user,
        Product product,
        PaymentMethod method,
        int quantity = 1)
    {
        await TestData.AddCartAsync(db.Context, user, (product, quantity));

        var (order, error) = await CreateService(db).CreateAsync(
            user.Id,
            TestData.Checkout(method));

        Assert.Null(error);
        Assert.NotNull(order);
        return order!;
    }

    private static async Task<Order> LoadOrderAsync(TestDb db, int orderId)
    {
        return await db.Context.Orders
            .AsNoTracking()
            .Include(x => x.Payment)
            .Include(x => x.Items)
            .Include(x => x.StatusHistory)
            .SingleAsync(x => x.Id == orderId);
    }

    [Fact]
    public async Task Create_without_cart_returns_error()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);

        var (order, error) = await CreateService(db).CreateAsync(user.Id, TestData.Checkout());

        Assert.Null(order);
        Assert.Equal("Корзина пуста.", error);
    }

    [Fact]
    public async Task Create_with_inactive_product_returns_error()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, isActive: false);
        await TestData.AddCartAsync(db.Context, user, (product, 1));

        var (order, error) = await CreateService(db).CreateAsync(user.Id, TestData.Checkout());

        Assert.Null(order);
        Assert.Contains("недоступный товар", error);
        Assert.Equal(10, await TestData.GetStockAsync(db.Context, product.Id));
    }

    [Fact]
    public async Task Create_with_insufficient_stock_returns_error()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, stock: 2);
        await TestData.AddCartAsync(db.Context, user, (product, 3));

        var (order, error) = await CreateService(db).CreateAsync(user.Id, TestData.Checkout());

        Assert.Null(order);
        Assert.Contains("осталось только 2", error);
        Assert.Equal(2, await TestData.GetStockAsync(db.Context, product.Id));
    }

    [Fact]
    public async Task Create_card_order_creates_paid_order_and_clears_cart()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, price: 100m, stock: 5);

        var order = await CreateOrderAsync(db, user, product, PaymentMethod.Card, quantity: 2);
        var stored = await LoadOrderAsync(db, order.Id);

        Assert.StartsWith("ORD-", stored.Number);
        Assert.Equal(OrderStatus.Paid, stored.Status);
        Assert.Equal(200m, stored.Total);
        Assert.Equal(3, await TestData.GetStockAsync(db.Context, product.Id));
        Assert.Empty(await db.Context.CartItems.ToListAsync());

        Assert.NotNull(stored.Payment);
        Assert.Equal(PaymentStatus.Paid, stored.Payment!.Status);
        Assert.Equal(PaymentMethod.Card, stored.Payment.Method);
        Assert.StartsWith("SIM-", stored.Payment.TransactionNumber);

        var history = Assert.Single(stored.StatusHistory);
        Assert.Equal(OrderStatus.Paid, history.Status);
        Assert.Equal(user.Id, history.ChangedByUserId);
        Assert.Equal("Оплата картой", history.Comment);
    }

    [Fact]
    public async Task Create_cash_order_creates_created_order_with_pending_payment()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, price: 50m, stock: 5);

        var order = await CreateOrderAsync(db, user, product, PaymentMethod.CashOnDelivery);
        var stored = await LoadOrderAsync(db, order.Id);

        Assert.Equal(OrderStatus.Created, stored.Status);
        Assert.Equal(4, await TestData.GetStockAsync(db.Context, product.Id));
        Assert.NotNull(stored.Payment);
        Assert.Equal(PaymentStatus.Pending, stored.Payment!.Status);
        Assert.Null(stored.Payment.PaidAt);
        Assert.Null(stored.Payment.TransactionNumber);

        var history = Assert.Single(stored.StatusHistory);
        Assert.Equal(OrderStatus.Created, history.Status);
        Assert.Equal("Заказ оформлен", history.Comment);
    }

    [Fact]
    public async Task Create_multiple_items_sums_total_and_decrements_stock()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var first = await TestData.AddProductAsync(db.Context, name: "Первый", price: 100m, stock: 5);
        var second = await TestData.AddProductAsync(db.Context, name: "Второй", price: 50m, stock: 4);
        await TestData.AddCartAsync(db.Context, user, (first, 2), (second, 3));

        var (order, error) = await CreateService(db).CreateAsync(
            user.Id,
            TestData.Checkout(PaymentMethod.CashOnDelivery));

        Assert.Null(error);
        Assert.NotNull(order);
        var stored = await LoadOrderAsync(db, order!.Id);
        Assert.Equal(350m, stored.Total);
        Assert.Equal(2, stored.Items.Count);
        Assert.Equal(3, await TestData.GetStockAsync(db.Context, first.Id));
        Assert.Equal(1, await TestData.GetStockAsync(db.Context, second.Id));
    }

    [Fact]
    public async Task Cancel_created_cash_order_returns_stock_and_marks_payment_failed()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var order = await CreateOrderAsync(db, user, product, PaymentMethod.CashOnDelivery);

        var (ok, error) = await CreateService(db).CancelAsync(order.Id, user.Id, isAdmin: false);
        var stored = await LoadOrderAsync(db, order.Id);

        Assert.True(ok);
        Assert.Null(error);
        Assert.Equal(OrderStatus.Cancelled, stored.Status);
        Assert.Equal(PaymentStatus.Failed, stored.Payment!.Status);
        Assert.Equal(10, await TestData.GetStockAsync(db.Context, product.Id));

        var history = stored.StatusHistory.OrderBy(x => x.Id).Last();
        Assert.Equal(OrderStatus.Cancelled, history.Status);
        Assert.Equal(user.Id, history.ChangedByUserId);
        Assert.Equal("Отменён покупателем", history.Comment);
    }

    [Fact]
    public async Task Cancel_paid_card_order_marks_payment_refunded()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var order = await CreateOrderAsync(db, user, product, PaymentMethod.Card);

        var (ok, error) = await CreateService(db).CancelAsync(order.Id, user.Id, isAdmin: false);
        var stored = await LoadOrderAsync(db, order.Id);

        Assert.True(ok);
        Assert.Null(error);
        Assert.Equal(OrderStatus.Cancelled, stored.Status);
        Assert.Equal(PaymentStatus.Refunded, stored.Payment!.Status);
        Assert.Equal(10, await TestData.GetStockAsync(db.Context, product.Id));
    }

    [Fact]
    public async Task Cancel_foreign_order_is_forbidden()
    {
        await using var db = new TestDb();
        var owner = await TestData.AddUserAsync(db.Context);
        var stranger = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var order = await CreateOrderAsync(db, owner, product, PaymentMethod.CashOnDelivery);

        var (ok, error) = await CreateService(db).CancelAsync(order.Id, stranger.Id, isAdmin: false);
        var stored = await LoadOrderAsync(db, order.Id);

        Assert.False(ok);
        Assert.Equal("Нет доступа к этому заказу.", error);
        Assert.Equal(OrderStatus.Created, stored.Status);
        Assert.Equal(9, await TestData.GetStockAsync(db.Context, product.Id));
    }

    [Fact]
    public async Task Cancel_by_admin_marks_history_and_payment()
    {
        await using var db = new TestDb();
        var customer = await TestData.AddUserAsync(db.Context);
        var admin = await TestData.AddUserAsync(db.Context, UserRole.Admin);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var order = await CreateOrderAsync(db, customer, product, PaymentMethod.CashOnDelivery);

        var (ok, error) = await CreateService(db).CancelAsync(order.Id, admin.Id, isAdmin: true);
        var stored = await LoadOrderAsync(db, order.Id);

        Assert.True(ok);
        Assert.Null(error);
        Assert.Equal(OrderStatus.Cancelled, stored.Status);
        Assert.Equal(PaymentStatus.Failed, stored.Payment!.Status);

        var history = stored.StatusHistory.OrderBy(x => x.Id).Last();
        Assert.Equal(admin.Id, history.ChangedByUserId);
        Assert.Equal("Отменён администратором", history.Comment);
    }

    [Fact]
    public async Task Cancel_delivering_order_is_rejected()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var order = await CreateOrderAsync(db, user, product, PaymentMethod.CashOnDelivery);
        var service = CreateService(db);

        Assert.True((await service.ChangeStatusAsync(order.Id, OrderStatus.Assembling)).Ok);
        Assert.True((await service.ChangeStatusAsync(order.Id, OrderStatus.Delivering)).Ok);

        var (ok, error) = await service.CancelAsync(order.Id, user.Id, isAdmin: false);
        var stored = await LoadOrderAsync(db, order.Id);

        Assert.False(ok);
        Assert.Equal("Этот заказ уже нельзя отменить.", error);
        Assert.Equal(OrderStatus.Delivering, stored.Status);
        Assert.Equal(9, await TestData.GetStockAsync(db.Context, product.Id));
    }

    [Fact]
    public async Task Cancel_cancelled_order_is_rejected_without_double_stock_return()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var order = await CreateOrderAsync(db, user, product, PaymentMethod.CashOnDelivery);
        var service = CreateService(db);

        Assert.True((await service.CancelAsync(order.Id, user.Id, isAdmin: false)).Ok);
        var (ok, error) = await service.CancelAsync(order.Id, user.Id, isAdmin: false);

        Assert.False(ok);
        Assert.Equal("Этот заказ уже нельзя отменить.", error);
        Assert.Equal(10, await TestData.GetStockAsync(db.Context, product.Id));
        Assert.Equal(2, (await LoadOrderAsync(db, order.Id)).StatusHistory.Count);
    }

    [Fact]
    public async Task ChangeStatus_to_assembling_adds_history()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var admin = await TestData.AddUserAsync(db.Context, UserRole.Admin);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var order = await CreateOrderAsync(db, user, product, PaymentMethod.CashOnDelivery);

        var (ok, error) = await CreateService(db).ChangeStatusAsync(order.Id, OrderStatus.Assembling, admin.Id);
        var stored = await LoadOrderAsync(db, order.Id);

        Assert.True(ok);
        Assert.Null(error);
        Assert.Equal(OrderStatus.Assembling, stored.Status);
        var history = stored.StatusHistory.OrderBy(x => x.Id).Last();
        Assert.Equal(OrderStatus.Assembling, history.Status);
        Assert.Equal(admin.Id, history.ChangedByUserId);
        Assert.Equal(9, await TestData.GetStockAsync(db.Context, product.Id));
    }

    [Fact]
    public async Task ChangeStatus_to_paid_marks_payment_paid()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var admin = await TestData.AddUserAsync(db.Context, UserRole.Admin);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var order = await CreateOrderAsync(db, user, product, PaymentMethod.CashOnDelivery);

        var (ok, error) = await CreateService(db).ChangeStatusAsync(order.Id, OrderStatus.Paid, admin.Id);
        var stored = await LoadOrderAsync(db, order.Id);

        Assert.True(ok);
        Assert.Null(error);
        Assert.Equal(OrderStatus.Paid, stored.Status);
        Assert.Equal(PaymentStatus.Paid, stored.Payment!.Status);
        Assert.NotNull(stored.Payment.PaidAt);
        Assert.StartsWith("SIM-", stored.Payment.TransactionNumber);
    }

    [Fact]
    public async Task ChangeStatus_invalid_transition_returns_error()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var admin = await TestData.AddUserAsync(db.Context, UserRole.Admin);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var order = await CreateOrderAsync(db, user, product, PaymentMethod.CashOnDelivery);

        var (ok, error) = await CreateService(db).ChangeStatusAsync(order.Id, OrderStatus.Delivered, admin.Id);
        var stored = await LoadOrderAsync(db, order.Id);

        Assert.False(ok);
        Assert.Contains("Нельзя перевести", error);
        Assert.Equal(OrderStatus.Created, stored.Status);
        Assert.Single(stored.StatusHistory);
    }

    [Fact]
    public async Task ChangeStatus_same_status_is_noop()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var admin = await TestData.AddUserAsync(db.Context, UserRole.Admin);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var order = await CreateOrderAsync(db, user, product, PaymentMethod.CashOnDelivery);

        var (ok, error) = await CreateService(db).ChangeStatusAsync(order.Id, OrderStatus.Created, admin.Id);
        var stored = await LoadOrderAsync(db, order.Id);

        Assert.True(ok);
        Assert.Null(error);
        Assert.Equal(OrderStatus.Created, stored.Status);
        Assert.Single(stored.StatusHistory);
    }

    [Fact]
    public async Task ChangeStatus_to_delivered_marks_cash_payment_paid()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var admin = await TestData.AddUserAsync(db.Context, UserRole.Admin);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var order = await CreateOrderAsync(db, user, product, PaymentMethod.CashOnDelivery);
        var service = CreateService(db);

        Assert.True((await service.ChangeStatusAsync(order.Id, OrderStatus.Assembling, admin.Id)).Ok);
        Assert.True((await service.ChangeStatusAsync(order.Id, OrderStatus.Delivering, admin.Id)).Ok);
        var (ok, error) = await service.ChangeStatusAsync(order.Id, OrderStatus.Delivered, admin.Id);
        var stored = await LoadOrderAsync(db, order.Id);

        Assert.True(ok);
        Assert.Null(error);
        Assert.Equal(OrderStatus.Delivered, stored.Status);
        Assert.Equal(PaymentStatus.Paid, stored.Payment!.Status);
        Assert.NotNull(stored.Payment.PaidAt);
        Assert.StartsWith("SIM-", stored.Payment.TransactionNumber);
        Assert.Equal(OrderStatus.Delivered, stored.StatusHistory.OrderBy(x => x.Id).Last().Status);
    }

    [Fact]
    public async Task ChangeStatus_to_cancelled_returns_stock_and_refunds_payment()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var admin = await TestData.AddUserAsync(db.Context, UserRole.Admin);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var order = await CreateOrderAsync(db, user, product, PaymentMethod.Card);
        var service = CreateService(db);

        Assert.True((await service.ChangeStatusAsync(order.Id, OrderStatus.Assembling, admin.Id)).Ok);
        var (ok, error) = await service.ChangeStatusAsync(order.Id, OrderStatus.Cancelled, admin.Id);
        var stored = await LoadOrderAsync(db, order.Id);

        Assert.True(ok);
        Assert.Null(error);
        Assert.Equal(OrderStatus.Cancelled, stored.Status);
        Assert.Equal(PaymentStatus.Refunded, stored.Payment!.Status);
        Assert.Equal(10, await TestData.GetStockAsync(db.Context, product.Id));

        var history = stored.StatusHistory.OrderBy(x => x.Id).Last();
        Assert.Equal(OrderStatus.Cancelled, history.Status);
        Assert.Equal(admin.Id, history.ChangedByUserId);
        Assert.Equal("Отменён администратором", history.Comment);
    }

    [Fact]
    public async Task Pay_created_order_marks_paid_and_adds_history()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var order = await CreateOrderAsync(db, user, product, PaymentMethod.CashOnDelivery);

        var (ok, error) = await CreateService(db).PayAsync(order.Id, user.Id);
        var stored = await LoadOrderAsync(db, order.Id);

        Assert.True(ok);
        Assert.Null(error);
        Assert.Equal(OrderStatus.Paid, stored.Status);
        Assert.Equal(PaymentStatus.Paid, stored.Payment!.Status);
        Assert.Equal(PaymentMethod.Card, stored.Payment.Method);
        Assert.NotNull(stored.Payment.PaidAt);
        Assert.StartsWith("SIM-", stored.Payment.TransactionNumber);

        var history = stored.StatusHistory.OrderBy(x => x.Id).Last();
        Assert.Equal(OrderStatus.Paid, history.Status);
        Assert.Equal("Оплата картой", history.Comment);
    }

    [Fact]
    public async Task Pay_paid_order_is_rejected()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var order = await CreateOrderAsync(db, user, product, PaymentMethod.Card);

        var (ok, error) = await CreateService(db).PayAsync(order.Id, user.Id);
        var stored = await LoadOrderAsync(db, order.Id);

        Assert.False(ok);
        Assert.Equal("Заказ уже оплачен или не может быть оплачен.", error);
        Assert.Equal(OrderStatus.Paid, stored.Status);
    }

    [Fact]
    public async Task Pay_foreign_order_is_rejected()
    {
        await using var db = new TestDb();
        var owner = await TestData.AddUserAsync(db.Context);
        var stranger = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var order = await CreateOrderAsync(db, owner, product, PaymentMethod.CashOnDelivery);

        var (ok, error) = await CreateService(db).PayAsync(order.Id, stranger.Id);
        var stored = await LoadOrderAsync(db, order.Id);

        Assert.False(ok);
        Assert.Equal("Заказ не найден.", error);
        Assert.Equal(OrderStatus.Created, stored.Status);
    }

    [Fact]
    public async Task MarkPaid_created_order_marks_paid_and_adds_history()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var admin = await TestData.AddUserAsync(db.Context, UserRole.Admin);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var order = await CreateOrderAsync(db, user, product, PaymentMethod.CashOnDelivery);

        var (ok, error) = await CreateService(db).MarkPaidAsync(order.Id, admin.Id);
        var stored = await LoadOrderAsync(db, order.Id);

        Assert.True(ok);
        Assert.Null(error);
        Assert.Equal(OrderStatus.Paid, stored.Status);
        Assert.Equal(PaymentStatus.Paid, stored.Payment!.Status);
        Assert.NotNull(stored.Payment.PaidAt);
        Assert.StartsWith("SIM-", stored.Payment.TransactionNumber);

        var history = stored.StatusHistory.OrderBy(x => x.Id).Last();
        Assert.Equal(OrderStatus.Paid, history.Status);
        Assert.Equal(admin.Id, history.ChangedByUserId);
        Assert.Equal("Оплата подтверждена администратором", history.Comment);
    }

    [Fact]
    public async Task MarkPaid_paid_order_is_rejected()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var product = await TestData.AddProductAsync(db.Context, stock: 10);
        var order = await CreateOrderAsync(db, user, product, PaymentMethod.Card);

        var (ok, error) = await CreateService(db).MarkPaidAsync(order.Id);

        Assert.False(ok);
        Assert.Equal("Заказ уже оплачен.", error);
    }

    [Fact]
    public async Task MarkPaid_order_without_payment_is_rejected()
    {
        await using var db = new TestDb();
        var user = await TestData.AddUserAsync(db.Context);
        var order = new Order
        {
            Number = "ORD-000001",
            UserId = user.Id,
            Status = OrderStatus.Created,
            Total = 0m,
            DeliveryCity = "Владимир",
            DeliveryStreet = "Ленина",
            DeliveryHouse = "1",
            PaymentMethod = PaymentMethod.CashOnDelivery
        };

        db.Context.Orders.Add(order);
        await db.Context.SaveChangesAsync();

        var (ok, error) = await CreateService(db).MarkPaidAsync(order.Id);

        Assert.False(ok);
        Assert.Equal("У заказа нет платежа.", error);
    }
}
