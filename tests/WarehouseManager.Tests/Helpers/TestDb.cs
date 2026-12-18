using Microsoft.EntityFrameworkCore;
using WarehouseManager.Core.Entities;
using WarehouseManager.Infrastructure.Persistence;

namespace WarehouseManager.Tests.Helpers;

internal static class TestDb
{
    public static WarehouseDbContext Create() =>
        new(new DbContextOptionsBuilder<WarehouseDbContext>()
            .UseInMemoryDatabase($"warehouse-tests-{Guid.NewGuid()}")
            .Options);

    public static async Task<SeedData> SeedAsync(WarehouseDbContext db, int mainCapacity = 100, int northCapacity = 50)
    {
        var main = new Warehouse
        {
            Name = "Главный склад",
            Address = "г. Москва, ул. Складская, д. 1",
            Capacity = mainCapacity,
            CreatedAt = DateTime.UtcNow
        };
        var north = new Warehouse
        {
            Name = "Северный филиал",
            Address = "г. Санкт-Петербург, пр. Логистический, д. 12",
            Capacity = northCapacity,
            CreatedAt = DateTime.UtcNow
        };
        var product = new Product
        {
            Sku = "EL-1001",
            Name = "Ноутбук ProBook 15",
            Category = "Электроника",
            Unit = "шт.",
            Price = 74990m,
            MinStock = 5,
            CreatedAt = DateTime.UtcNow
        };

        db.Warehouses.AddRange(main, north);
        db.Products.Add(product);
        await db.SaveChangesAsync();

        return new SeedData(main, north, product);
    }

    public static async Task<Product> AddProductAsync(
        WarehouseDbContext db,
        string sku,
        string name,
        string category = "Электроника",
        decimal price = 1000m,
        int minStock = 5)
    {
        var product = new Product
        {
            Sku = sku,
            Name = name,
            Category = category,
            Unit = "шт.",
            Price = price,
            MinStock = minStock,
            CreatedAt = DateTime.UtcNow
        };

        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product;
    }
}

internal record SeedData(Warehouse Main, Warehouse North, Product Product);
