using GroceryStore.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        var hasher = new PasswordHasher<User>();

        if (!await db.Users.AnyAsync())
        {
            var admin = NewUser(
                "admin@shop.local", "Admin123!", UserRole.Admin,
                "Иванов", "Иван", "Иванович", "+7 (900) 100-00-01");

            var customer = NewUser(
                "customer@shop.local", "Customer123!", UserRole.Customer,
                "Григорьев", "Михаил", "Александрович", "+7 (900) 200-00-02");

            admin.PasswordHash = hasher.HashPassword(admin, "Admin123!");
            customer.PasswordHash = hasher.HashPassword(customer, "Customer123!");

            db.Users.AddRange(admin, customer);
            await db.SaveChangesAsync();
        }

        if (!await db.Users.AnyAsync(x => x.Role == UserRole.Supplier || x.Email == "supplier@shop.local"))
        {
            var supplier = NewUser(
                "supplier@shop.local", "Supplier123!", UserRole.Supplier,
                "Сидоров", "Павел", "Андреевич", "+7 (900) 300-00-03");

            supplier.PasswordHash = hasher.HashPassword(supplier, "Supplier123!");

            db.Users.Add(supplier);
            await db.SaveChangesAsync();
        }

        var ordersWithoutHistory = await db.Orders
            .Include(x => x.StatusHistory)
            .Where(x => !x.StatusHistory.Any())
            .ToListAsync();

        if (ordersWithoutHistory.Count > 0)
        {
            foreach (var order in ordersWithoutHistory)
            {
                order.StatusHistory.Add(new OrderStatusHistory
                {
                    Status = order.Status,
                    ChangedAt = order.CreatedAt,
                    ChangedByUserId = order.UserId,
                    Comment = "Текущий статус заказа"
                });
            }

            await db.SaveChangesAsync();
        }

        if (await db.Categories.AnyAsync())
        {
            return;
        }

        var dairy = new Category
        {
            Name = "Молочные продукты",
            Description = "Молоко, кефир, творог, сметана и сыр"
        };
        var bakery = new Category
        {
            Name = "Хлеб и выпечка",
            Description = "Свежий хлеб, батоны, лаваш и выпечка"
        };
        var vegetables = new Category
        {
            Name = "Овощи и фрукты",
            Description = "Свежие сезонные овощи, фрукты и зелень"
        };
        var meat = new Category
        {
            Name = "Мясо и птица",
            Description = "Охлаждённое мясо, птица и колбасные изделия"
        };
        var fish = new Category
        {
            Name = "Рыба и морепродукты",
            Description = "Свежая и слабосолёная рыба, морепродукты"
        };
        var grocery = new Category
        {
            Name = "Бакалея",
            Description = "Крупы, макароны, масло, сахар и соль"
        };
        var drinks = new Category
        {
            Name = "Напитки",
            Description = "Вода, соки, чай, кофе и лимонады"
        };
        var sweets = new Category
        {
            Name = "Сладости",
            Description = "Шоколад, печенье, конфеты, мёд и зефир"
        };

        db.Categories.AddRange(dairy, bakery, vegetables, meat, fish, grocery, drinks, sweets);
        await db.SaveChangesAsync();

        var products = new List<Product>
        {
            P("Молоко 3,2%", "Молоко пастеризованное, 1 л", 89.90m, "шт", 48, dairy),
            P("Кефир 2,5%", "Кефир термизированный, 900 мл", 79.50m, "шт", 35, dairy),
            P("Творог 5%", "Творог рассыпчатый, 300 г", 129.00m, "шт", 24, dairy),
            P("Сметана 20%", "Сметана классическая, 400 г", 119.90m, "шт", 30, dairy),
            P("Сыр «Российский»", "Полутвёрдый сыр, 200 г", 219.00m, "шт", 18, dairy),

            P("Хлеб «Бородинский»", "Ржано-пшеничный хлеб, 400 г", 59.90m, "шт", 40, bakery),
            P("Батон нарезной", "Пшеничный батон, 400 г", 49.90m, "шт", 45, bakery),
            P("Круассан с маслом", "Слоёный круассан, 80 г", 69.00m, "шт", 25, bakery),
            P("Пирог с яблоком", "Домашний пирог, 500 г", 249.00m, "шт", 12, bakery),
            P("Лаваш тонкий", "Армянский лаваш, 250 г", 45.00m, "шт", 33, bakery),

            P("Яблоки «Голден»", "Сладкие яблоки, 1 кг", 129.90m, "кг", 60, vegetables),
            P("Бананы", "Спелые бананы, 1 кг", 99.90m, "кг", 55, vegetables),
            P("Помидоры черри", "Сливовидные томаты, 1 кг", 249.90m, "кг", 20, vegetables),
            P("Огурцы гладкие", "Свежие огурцы, 1 кг", 119.90m, "кг", 35, vegetables),
            P("Картофель", "Картофель продовольственный, 1 кг", 49.90m, "кг", 100, vegetables),

            P("Куриная грудка", "Филе куриной грудки, 1 кг", 349.90m, "кг", 25, meat),
            P("Фарш говяжий", "Фарш из говядины, 1 кг", 429.90m, "кг", 18, meat),
            P("Свинина шея", "Охлаждённая свиная шея, 1 кг", 459.90m, "кг", 15, meat),
            P("Сосиски молочные", "Сосиски из свинины и говядины, 400 г", 219.00m, "шт", 28, meat),
            P("Индейка филе", "Филе индейки, 1 кг", 399.90m, "кг", 20, meat),

            P("Лосось охлаждённый", "Стейк лосося, 1 кг", 899.90m, "кг", 10, fish),
            P("Треска филе", "Филе трески без кожи, 1 кг", 549.90m, "кг", 12, fish),
            P("Сельдь слабосолёная", "Филе сельди, 300 г", 189.00m, "шт", 22, fish),
            P("Креветки", "Креветки варёно-мороженые, 300 г", 329.00m, "шт", 16, fish),
            P("Тунец консервированный", "Тунец в собственном соку, 185 г", 129.00m, "шт", 30, fish),

            P("Рис круглозёрный", "Рис шлифованный, 1 кг", 119.00m, "шт", 40, grocery),
            P("Гречка", "Крупа гречневая ядрица, 900 г", 99.00m, "шт", 38, grocery),
            P("Макароны спагетти", "Из твёрдых сортов пшеницы, 500 г", 89.90m, "шт", 50, grocery),
            P("Масло подсолнечное", "Рафинированное, 1 л", 149.90m, "шт", 32, grocery),
            P("Сахар", "Сахар-песок, 1 кг", 79.90m, "шт", 45, grocery),

            P("Вода питьевая", "Негазированная вода, 1,5 л", 39.90m, "шт", 60, drinks),
            P("Сок апельсиновый", "Сок прямого отжима, 1 л", 129.90m, "шт", 30, drinks),
            P("Чай чёрный", "Чай в пакетиках, 25 шт.", 119.00m, "шт", 26, drinks),
            P("Кофе молотый", "Кофе натуральный, 250 г", 349.00m, "шт", 18, drinks),
            P("Лимонад «Дюшес»", "Газированный напиток, 1 л", 89.00m, "шт", 24, drinks),

            P("Шоколад молочный", "Плитка молочного шоколада, 90 г", 99.90m, "шт", 40, sweets),
            P("Печенье овсяное", "Овсяное печенье, 300 г", 89.00m, "шт", 35, sweets),
            P("Конфеты «Ромашка»", "Карамель, 250 г", 149.00m, "шт", 28, sweets),
            P("Мёд цветочный", "Натуральный мёд, 500 г", 349.00m, "шт", 14, sweets),
            P("Зефир ванильный", "Зефир классический, 300 г", 129.00m, "шт", 22, sweets)
        };

        db.Products.AddRange(products);
        await db.SaveChangesAsync();

        var demoCustomer = await db.Users.FirstAsync(x => x.Email == "customer@shop.local");
        var demoAdmin = await db.Users.FirstAsync(x => x.Email == "admin@shop.local");
        if (await db.Orders.AnyAsync())
        {
            return;
        }

        var milk = products.First(x => x.Name.StartsWith("Молоко"));
        var bread = products.First(x => x.Name.StartsWith("Хлеб"));
        var apples = products.First(x => x.Name.StartsWith("Яблоки"));

        var order1Total = milk.Price * 2 + bread.Price;
        var order1 = new Order
        {
            Number = "ORD-000001",
            UserId = demoCustomer.Id,
            CreatedAt = DateTime.Now.AddDays(-3),
            Status = OrderStatus.Delivered,
            PaymentMethod = PaymentMethod.Card,
            Total = order1Total,
            DeliveryCity = "Владимир",
            DeliveryStreet = "Ленина",
            DeliveryHouse = "10",
            DeliveryApartment = "25",
            DeliveryPostalCode = "600000",
            Comment = "Позвонить за 10 минут до доставки",
            Payment = new Payment
            {
                Amount = order1Total,
                Method = PaymentMethod.Card,
                Status = PaymentStatus.Paid,
                PaidAt = DateTime.Now.AddDays(-3).AddMinutes(2),
                TransactionNumber = "SIM-DEMO0001"
            },
            Items =
            {
                new OrderItem { ProductId = milk.Id, ProductName = milk.Name, UnitPrice = milk.Price, Quantity = 2, LineTotal = milk.Price * 2 },
                new OrderItem { ProductId = bread.Id, ProductName = bread.Name, UnitPrice = bread.Price, Quantity = 1, LineTotal = bread.Price }
            },
            StatusHistory =
            {
                new OrderStatusHistory
                {
                    Status = OrderStatus.Created,
                    ChangedAt = DateTime.Now.AddDays(-3),
                    ChangedByUserId = demoCustomer.Id,
                    Comment = "Заказ оформлен"
                },
                new OrderStatusHistory
                {
                    Status = OrderStatus.Paid,
                    ChangedAt = DateTime.Now.AddDays(-3).AddMinutes(2),
                    ChangedByUserId = demoCustomer.Id,
                    Comment = "Оплата картой"
                },
                new OrderStatusHistory
                {
                    Status = OrderStatus.Assembling,
                    ChangedAt = DateTime.Now.AddDays(-3).AddHours(1),
                    ChangedByUserId = demoAdmin.Id,
                    Comment = "Заказ собран"
                },
                new OrderStatusHistory
                {
                    Status = OrderStatus.Delivering,
                    ChangedAt = DateTime.Now.AddDays(-2),
                    ChangedByUserId = demoAdmin.Id,
                    Comment = "Передан в доставку"
                },
                new OrderStatusHistory
                {
                    Status = OrderStatus.Delivered,
                    ChangedAt = DateTime.Now.AddDays(-1),
                    ChangedByUserId = demoAdmin.Id,
                    Comment = "Заказ доставлен"
                }
            }
        };

        var order2 = new Order
        {
            Number = "ORD-000002",
            UserId = demoCustomer.Id,
            CreatedAt = DateTime.Now.AddDays(-1),
            Status = OrderStatus.Created,
            PaymentMethod = PaymentMethod.CashOnDelivery,
            Total = apples.Price,
            DeliveryCity = "Владимир",
            DeliveryStreet = "Мира",
            DeliveryHouse = "7",
            DeliveryApartment = "3",
            DeliveryPostalCode = "600001",
            Payment = new Payment
            {
                Amount = apples.Price,
                Method = PaymentMethod.CashOnDelivery,
                Status = PaymentStatus.Pending
            },
            Items =
            {
                new OrderItem { ProductId = apples.Id, ProductName = apples.Name, UnitPrice = apples.Price, Quantity = 1, LineTotal = apples.Price }
            },
            StatusHistory =
            {
                new OrderStatusHistory
                {
                    Status = OrderStatus.Created,
                    ChangedAt = DateTime.Now.AddDays(-1),
                    ChangedByUserId = demoCustomer.Id,
                    Comment = "Заказ оформлен"
                }
            }
        };

        db.Orders.AddRange(order1, order2);
        await db.SaveChangesAsync();
    }

    private static User NewUser(string email, string password, UserRole role,
        string lastName, string firstName, string? middleName, string phone)
    {
        return new User
        {
            Email = email,
            Role = role,
            LastName = lastName,
            FirstName = firstName,
            MiddleName = middleName,
            Phone = phone,
            CreatedAt = DateTime.Now,
            IsActive = true
        };
    }

    private static Product P(string name, string description, decimal price, string unit, int stock, Category category)
    {
        return new Product
        {
            Name = name,
            Description = description,
            Price = price,
            Unit = unit,
            StockQuantity = stock,
            Category = category,
            IsActive = true,
            CreatedAt = DateTime.Now
        };
    }
}
