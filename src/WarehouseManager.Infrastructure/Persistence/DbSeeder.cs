using Microsoft.EntityFrameworkCore;
using WarehouseManager.Core.Entities;

namespace WarehouseManager.Infrastructure.Persistence;

/// <summary>Наполняет пустую базу демонстрационными данными.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(WarehouseDbContext db, CancellationToken ct = default)
    {
        if (await db.Products.AnyAsync(ct) || await db.Warehouses.AnyAsync(ct))
            return;

        var now = DateTime.UtcNow;

        var main = new Warehouse
        {
            Name = "Главный склад",
            Address = "г. Москва, ул. Складская, д. 1",
            Capacity = 1000,
            CreatedAt = now.AddDays(-90)
        };
        var north = new Warehouse
        {
            Name = "Северный филиал",
            Address = "г. Санкт-Петербург, пр. Логистический, д. 12",
            Capacity = 500,
            CreatedAt = now.AddDays(-60)
        };
        db.Warehouses.AddRange(main, north);

        var laptop = new Product { Sku = "EL-1001", Name = "Ноутбук ProBook 15", Category = "Электроника", Unit = "шт.", Price = 74990m, MinStock = 5, CreatedAt = now.AddDays(-80) };
        var monitor = new Product { Sku = "EL-1002", Name = "Монитор UltraView 27\"", Category = "Электроника", Unit = "шт.", Price = 24990m, MinStock = 8, CreatedAt = now.AddDays(-80) };
        var keyboard = new Product { Sku = "EL-1003", Name = "Клавиатура MechType RGB", Category = "Электроника", Unit = "шт.", Price = 4990m, MinStock = 15, CreatedAt = now.AddDays(-80) };
        var chair = new Product { Sku = "OF-2001", Name = "Кресло офисное ErgoComfort", Category = "Мебель", Unit = "шт.", Price = 12900m, MinStock = 4, CreatedAt = now.AddDays(-75) };
        var desk = new Product { Sku = "OF-2002", Name = "Стол письменный «Дуб-120»", Category = "Мебель", Unit = "шт.", Price = 8990m, MinStock = 3, CreatedAt = now.AddDays(-75) };
        var paper = new Product { Sku = "ST-3001", Name = "Бумага офисная А4, 500 листов", Category = "Канцелярия", Unit = "упак.", Price = 349.90m, MinStock = 50, CreatedAt = now.AddDays(-70) };
        var pen = new Product { Sku = "ST-3002", Name = "Ручка шариковая синяя", Category = "Канцелярия", Unit = "шт.", Price = 39.50m, MinStock = 100, CreatedAt = now.AddDays(-70) };
        var coffee = new Product { Sku = "ST-3003", Name = "Кофе в зёрнах Arabica, 1 кг", Category = "Продукты", Unit = "кг", Price = 1290m, MinStock = 15, CreatedAt = now.AddDays(-65) };
        db.Products.AddRange(laptop, monitor, keyboard, chair, desk, paper, pen, coffee);

        await db.SaveChangesAsync(ct);

        db.StockItems.AddRange(
            Stock(laptop, main, 12, now.AddHours(-3)),
            Stock(monitor, main, 6, now.AddHours(-5)),
            Stock(keyboard, main, 40, now.AddHours(-8)),
            Stock(chair, main, 7, now.AddDays(-1)),
            Stock(desk, main, 2, now.AddDays(-1)),
            Stock(paper, main, 120, now.AddHours(-12)),
            Stock(pen, main, 100, now.AddDays(-2)),
            Stock(coffee, main, 8, now.AddDays(-2)),
            Stock(laptop, north, 3, now.AddDays(-1)),
            Stock(keyboard, north, 10, now.AddDays(-4)),
            Stock(paper, north, 30, now.AddDays(-1)),
            Stock(pen, north, 150, now.AddHours(-6)),
            Stock(coffee, north, 4, now.AddDays(-1)));

        db.Movements.AddRange(
            Move(laptop, main, MovementType.Incoming, 20, 20, "Поставка от ООО «ТехноСнаб»"),
            Move(paper, main, MovementType.Incoming, 200, 19, "Поставка от АО «Бумпром»"),
            Move(keyboard, main, MovementType.Incoming, 50, 18, "Поставка от ООО «ТехноСнаб»"),
            Move(pen, main, MovementType.Incoming, 300, 17, "Поставка от ООО «КанцОпт»"),
            Move(laptop, main, MovementType.TransferOut, -5, 16, "Перевод в северный филиал"),
            Move(laptop, north, MovementType.TransferIn, 5, 16, "Перевод из главного склада"),
            Move(monitor, main, MovementType.Incoming, 10, 15, "Поставка от ООО «ТехноСнаб»"),
            Move(coffee, main, MovementType.Incoming, 10, 13, "Поставка от ООО «КофеТрейд»"),
            Move(pen, main, MovementType.TransferOut, -200, 12, "Перевод в северный филиал"),
            Move(pen, north, MovementType.TransferIn, 200, 12, "Перевод из главного склада"),
            Move(desk, main, MovementType.Incoming, 4, 11, "Поставка от фабрики «МебельГрад»"),
            Move(coffee, main, MovementType.TransferOut, -2, 10, "Пополнение северного филиала"),
            Move(coffee, north, MovementType.TransferIn, 2, 10, "Пополнение из главного склада"),
            Move(keyboard, main, MovementType.TransferOut, -10, 9, "Перевод в северный филиал"),
            Move(keyboard, north, MovementType.TransferIn, 10, 9, "Перевод из главного склада"),
            Move(chair, main, MovementType.Incoming, 7, 8, "Поставка от фабрики «МебельГрад»"),
            Move(paper, main, MovementType.TransferOut, -80, 7, "Перевод в северный филиал"),
            Move(paper, north, MovementType.TransferIn, 80, 7, "Перевод из главного склада"),
            Move(monitor, main, MovementType.Outgoing, -4, 6, "Отгрузка по заказу № 1042"),
            Move(pen, north, MovementType.Outgoing, -50, 5, "Отгрузка по заказу № 1045"),
            Move(desk, main, MovementType.Outgoing, -2, 4, "Отгрузка по заказу № 1047"),
            Move(paper, north, MovementType.Outgoing, -50, 3, "Отгрузка по заказу № 1051"),
            Move(coffee, north, MovementType.Incoming, 2, 2, "Поставка от ООО «КофеТрейд»"),
            Move(laptop, main, MovementType.Outgoing, -3, 2, "Отгрузка по заказу № 1053"),
            Move(laptop, north, MovementType.Outgoing, -2, 1, "Отгрузка по заказу № 1058"));

        await db.SaveChangesAsync(ct);

        StockItem Stock(Product product, Warehouse warehouse, int quantity, DateTime updatedAt) => new()
        {
            ProductId = product.Id,
            WarehouseId = warehouse.Id,
            Quantity = quantity,
            UpdatedAt = updatedAt
        };

        StockMovement Move(Product product, Warehouse warehouse, MovementType type, int quantity, int daysAgo, string comment) => new()
        {
            ProductId = product.Id,
            WarehouseId = warehouse.Id,
            Type = type,
            Quantity = quantity,
            Comment = comment,
            CreatedAt = now.AddDays(-daysAgo).AddHours(-2)
        };
    }
}
